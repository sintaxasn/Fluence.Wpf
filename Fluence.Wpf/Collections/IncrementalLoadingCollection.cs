/*
 * Copyright 2026 Dan Cunningham
 *
 * Redistribution and use in source and binary forms, with or without
 * modification, are permitted provided that the following conditions are met:
 *
 * 1. Redistributions of source code must retain the above copyright notice,
 *    this list of conditions and the following disclaimer.
 * 2. Redistributions in binary form must reproduce the above copyright notice,
 *    this list of conditions and the following disclaimer in the documentation
 *    and/or other materials provided with the distribution.
 * 3. Neither the name of the copyright holder nor the names of its contributors
 *    may be used to endorse or promote products derived from this software
 *    without specific prior written permission.
 *
 * THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS "AS IS"
 * AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE
 * IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE
 * ARE DISCLAIMED. IN NO EVENT SHALL THE COPYRIGHT HOLDER OR CONTRIBUTORS BE
 * LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR
 * CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF
 * SUBSTITUTE GOODS OR SERVICES; LOSS OF USE, DATA, OR PROFITS; OR BUSINESS
 * INTERRUPTION) HOWEVER CAUSED AND ON ANY THEORY OF LIABILITY, WHETHER IN
 * CONTRACT, STRICT LIABILITY, OR TORT (INCLUDING NEGLIGENCE OR OTHERWISE)
 * ARISING IN ANY WAY OUT OF THE USE OF THIS SOFTWARE, EVEN IF ADVISED OF
 * THE POSSIBILITY OF SUCH DAMAGE.
 */

using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace Fluence.Wpf.Collections
{
    /// <summary>
    /// An observable collection that appends pages on its owning WPF dispatcher.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <remarks>
    /// Construct and mutate the collection on the dispatcher that owns the binding.
    /// Requests run in order. Clearing the collection invalidates the active page and
    /// the queued requests from the previous generation.
    /// </remarks>
    public sealed class IncrementalLoadingCollection<T> : ObservableCollection<T>
    {
        private readonly Dispatcher _dispatcher;
        private readonly IIncrementalPageSource<T> _source;
        private Task _lastRequest = Task.CompletedTask;
        private object? _continuation;
        private long _generation;
        private IncrementalPage<T>? _pendingPage;
        private int _nextPageItem;

        /// <summary>
        /// Creates a collection using the current dispatcher and the supplied page source.
        /// </summary>
        /// <param name="source">The source of item pages.</param>
        public IncrementalLoadingCollection(IIncrementalPageSource<T> source)
        {
            ArgumentNullException.ThrowIfNull(source);
            _source = source;
            _dispatcher = Dispatcher.CurrentDispatcher;
        }

        /// <summary>
        /// Gets a value indicating whether there might be another page.
        /// </summary>
        public bool HasMoreItems { get; private set; } = true;

        /// <summary>
        /// Requests and appends the next page. If a collection observer interrupted the previous append,
        /// the request resumes at the first item that has not been inserted.
        /// </summary>
        /// <param name="cancellationToken">Cancels the request or discards its result.</param>
        /// <returns>The number of items appended, or zero if no page was needed or the request was invalidated.</returns>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "VSTHRD001", Justification = "The collection awaits work on its owning dispatcher with the caller's cancellation token.")]
        public async Task<int> LoadMoreAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            (long generation, Task previous, TaskCompletionSource<bool> turn) = _dispatcher.CheckAccess()
                ? EnqueueRequest()
                : await _dispatcher.InvokeAsync(
                    EnqueueRequest,
                    DispatcherPriority.Normal,
                    cancellationToken).Task.ConfigureAwait(false);

            try
            {
#if NETFRAMEWORK
                if (cancellationToken.CanBeCanceled && !previous.IsCompleted)
                {
                    TaskCompletionSource<bool> cancelled = new(TaskCreationOptions.RunContinuationsAsynchronously);
                    using CancellationTokenRegistration registration = cancellationToken.Register(
                        static state => ((TaskCompletionSource<bool>?)state)?.TrySetResult(result: true),
                        cancelled);
                    _ = await Task.WhenAny(previous, cancelled.Task).ConfigureAwait(false);
                }
                else
                {
                    await previous.ConfigureAwait(false);
                }
#else
                await previous.WaitAsync(cancellationToken).ConfigureAwait(false);
#endif
                cancellationToken.ThrowIfCancellationRequested();
                Task<IncrementalPage<T>?> request = await _dispatcher.InvokeAsync(
                    () => FetchPageAsync(generation, cancellationToken),
                    DispatcherPriority.Normal,
                    cancellationToken).Task.ConfigureAwait(false);
                IncrementalPage<T>? page = await request.ConfigureAwait(false);
                return page is null
                    ? 0
                    : await _dispatcher.InvokeAsync(
                        () => AppendPage(page, generation),
                        DispatcherPriority.Normal,
                        cancellationToken).Task.ConfigureAwait(false);
            }
            finally
            {
                turn.SetResult(result: true);
            }
        }

        /// <summary>
        /// Clears the items and makes the next request start at the beginning.
        /// </summary>
        public void Reset()
        {
            Clear();
        }

        /// <inheritdoc />
        protected override void ClearItems()
        {
            _dispatcher.VerifyAccess();
            CheckReentrancy();
            _generation++;
            _pendingPage = null;
            _nextPageItem = 0;
            _continuation = null;
            bool changed = !HasMoreItems;
            HasMoreItems = true;
            base.ClearItems();
            if (changed)
            {
                OnPropertyChanged(new PropertyChangedEventArgs(nameof(HasMoreItems)));
            }
        }

        private (long Generation, Task Previous, TaskCompletionSource<bool> Turn) EnqueueRequest()
        {
            Task previous = _lastRequest;
            TaskCompletionSource<bool> turn = new(TaskCreationOptions.RunContinuationsAsynchronously);
            // A cancelled caller can release its own slot immediately. The queue still
            // waits for the preceding request, including a provider that ignores cancellation.
            _lastRequest = Task.WhenAll(previous, turn.Task);
            return (_generation, previous, turn);
        }

        private async Task<IncrementalPage<T>?> FetchPageAsync(long generation, CancellationToken cancellationToken)
        {
            if (generation != _generation || !HasMoreItems)
            {
                return null;
            }

            if (_pendingPage is IncrementalPage<T> pendingPage)
            {
                if (_nextPageItem < pendingPage.Items.Count)
                {
                    return pendingPage;
                }

                // The previous observer failed after the last item had already been inserted.
                CompletePage(pendingPage);
                if (generation != _generation || !HasMoreItems)
                {
                    return null;
                }
            }

            return await _source.LoadPageAsync(_continuation, cancellationToken).ConfigureAwait(false);
        }

        private int AppendPage(IncrementalPage<T> page, long generation)
        {
            if (generation != _generation)
            {
                return 0;
            }

            _pendingPage = page;
            int firstItem = _nextPageItem;
            while (_nextPageItem < page.Items.Count)
            {
                // Reject reentrancy before advancing. ObservableCollection inserts before it
                // calls observers, so a throwing observer must not make us insert the item again.
                CheckReentrancy();
                T item = page.Items[_nextPageItem];
                _nextPageItem++;
                Add(item);
                if (generation != _generation)
                {
                    return 0;
                }
            }

            int appended = _nextPageItem - firstItem;
            CompletePage(page);
            return generation == _generation ? appended : 0;
        }

        private void CompletePage(IncrementalPage<T> page)
        {
            _pendingPage = null;
            _nextPageItem = 0;
            _continuation = page.Continuation;
            if (HasMoreItems != page.HasMoreItems)
            {
                HasMoreItems = page.HasMoreItems;
                OnPropertyChanged(new PropertyChangedEventArgs(nameof(HasMoreItems)));
            }
        }
    }
}
