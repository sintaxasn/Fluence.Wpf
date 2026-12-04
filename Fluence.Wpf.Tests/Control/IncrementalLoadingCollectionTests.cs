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
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using Fluence.Wpf.Collections;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests page retrieval and state changes during incremental loading.
    /// </summary>
    public sealed class IncrementalLoadingCollectionTests
    {
        /// <summary>
        /// Loads one page at a time and stops requesting pages after the final continuation.
        /// </summary>
        [Fact]
        public Task LoadMoreAsync_SerializesPagesAndStopsAtEndAsync()
        {
            return WpfTestSta.RunOnStaAsync(static async () =>
            {
                bool released = false;
                List<object?> seen = [];
                IncrementalLoadingCollection<int> collection = new(new PageSource(async (continuation, _) =>
                {
                    seen.Add(continuation);
                    if (seen.Count is 1)
                    {
                        Assert.True(await DispatcherWaits.WaitUntilAsync(Dispatcher.CurrentDispatcher, milliseconds: 3000, () => released).ConfigureAwait(true));
                        return new IncrementalPage<int>([1], "after first", hasMoreItems: true);
                    }

                    return new IncrementalPage<int>([2], continuation: null, hasMoreItems: false);
                }));

                Dispatcher dispatcher = Dispatcher.CurrentDispatcher;
                collection.CollectionChanged += (_, _) => Assert.True(dispatcher.CheckAccess());
                Task<int> first = collection.LoadMoreAsync(TestContext.Current.CancellationToken);
                Assert.True(await DispatcherWaits.WaitUntilAsync(Dispatcher.CurrentDispatcher, milliseconds: 3000, () => seen.Count > 0).ConfigureAwait(true));
                Task<int> second = collection.LoadMoreAsync(TestContext.Current.CancellationToken);
                _ = Assert.Single(seen);
                released = true;

                Assert.Equal(1, await first.ConfigureAwait(true));
                Assert.Equal(1, await second.ConfigureAwait(true));
                Assert.Equal(0, await collection.LoadMoreAsync(TestContext.Current.CancellationToken).ConfigureAwait(true));
                Assert.Equal<object?>([null, "after first"], seen);
                Assert.Equal([1, 2], collection);
                Assert.False(collection.HasMoreItems);
            });
        }

        /// <summary>
        /// Discards both active and queued pages when the collection is reset.
        /// </summary>
        [Fact]
        public Task Reset_DiscardsInFlightAndQueuedPagesAsync()
        {
            return WpfTestSta.RunOnStaAsync(static async () =>
            {
                bool released = false;
                int calls = 0;
                IncrementalLoadingCollection<int> collection = new(new PageSource(async (continuation, _) =>
                {
                    Assert.Null(continuation);
                    if (++calls is 1)
                    {
                        Assert.True(await DispatcherWaits.WaitUntilAsync(Dispatcher.CurrentDispatcher, milliseconds: 3000, () => released).ConfigureAwait(true));
                        return new IncrementalPage<int>([1], "obsolete", hasMoreItems: false);
                    }

                    return new IncrementalPage<int>([3], continuation: null, hasMoreItems: false);
                }));

                Task<int> first = collection.LoadMoreAsync(TestContext.Current.CancellationToken);
                Assert.True(await DispatcherWaits.WaitUntilAsync(Dispatcher.CurrentDispatcher, milliseconds: 3000, () => calls > 0).ConfigureAwait(true));
                Task<int> queued = collection.LoadMoreAsync(TestContext.Current.CancellationToken);
                collection.Reset();
                Task<int> fresh = collection.LoadMoreAsync(TestContext.Current.CancellationToken);
                released = true;

                Assert.Equal(0, await first.ConfigureAwait(true));
                Assert.Equal(0, await queued.ConfigureAwait(true));
                Assert.Equal(1, await fresh.ConfigureAwait(true));
                Assert.Equal(2, calls);
                Assert.Equal(3, Assert.Single(collection));
            });
        }

        /// <summary>
        /// Preserves the continuation after a page load fails or is canceled.
        /// </summary>
        [Fact]
        public Task LoadMoreAsync_FailureAndCancellationKeepTheContinuationAsync()
        {
            return WpfTestSta.RunOnStaAsync(static async () =>
            {
                const string next = "next";
                using CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
                int calls = 0;
                IncrementalLoadingCollection<int> collection = new(new PageSource(async (continuation, _) =>
                {
                    calls++;
                    if (calls is 1)
                    {
                        Assert.Null(continuation);
                        return new IncrementalPage<int>([1], next, hasMoreItems: true);
                    }

                    Assert.Equal(next, continuation);
                    if (calls is 2)
                    {
                        throw new InvalidOperationException("Page unavailable");
                    }

                    if (calls is 3)
                    {
                        await CancelAsync(cancellation).ConfigureAwait(true);
                        return new IncrementalPage<int>([3], "obsolete", hasMoreItems: false);
                    }

                    return new IncrementalPage<int>([4], continuation: null, hasMoreItems: false);
                }));

                Assert.Equal(1, await collection.LoadMoreAsync(TestContext.Current.CancellationToken).ConfigureAwait(true));
                _ = await Assert.ThrowsAsync<InvalidOperationException>(() => collection.LoadMoreAsync(TestContext.Current.CancellationToken)).ConfigureAwait(true);

                _ = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => collection.LoadMoreAsync(cancellation.Token)).ConfigureAwait(true);

                Assert.True(collection.HasMoreItems);
                Assert.Equal(1, Assert.Single(collection));
                Assert.Equal(1, await collection.LoadMoreAsync(TestContext.Current.CancellationToken).ConfigureAwait(true));
                Assert.Equal([1, 4], collection);
            });
        }

        /// <summary>
        /// Discards a canceled queued load while keeping remaining requests serialized.
        /// </summary>
        [Fact]
        public Task LoadMoreAsync_CancelledQueuedRequestDoesNotBlockOrBreakSerializationAsync()
        {
            return WpfTestSta.RunOnStaAsync(static async () =>
            {
                bool released = false;
                int calls = 0;
                using CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
                IncrementalLoadingCollection<int> collection = new(new PageSource(async (continuation, _) =>
                {
                    if (++calls is 1)
                    {
                        Assert.Null(continuation);
                        Assert.True(await DispatcherWaits.WaitUntilAsync(Dispatcher.CurrentDispatcher, milliseconds: 5000, () => released).ConfigureAwait(true));
                        return new IncrementalPage<int>([1], "next", hasMoreItems: true);
                    }

                    Assert.Equal("next", continuation);
                    return new IncrementalPage<int>([2], continuation: null, hasMoreItems: false);
                }));

                Task<int> first = collection.LoadMoreAsync(TestContext.Current.CancellationToken);
                Assert.True(await DispatcherWaits.WaitUntilAsync(Dispatcher.CurrentDispatcher, milliseconds: 3000, () => calls > 0).ConfigureAwait(true));
                Task<int> queued = collection.LoadMoreAsync(cancellation.Token);
                Task<int> third = collection.LoadMoreAsync(TestContext.Current.CancellationToken);
                try
                {
                    await CancelAsync(cancellation).ConfigureAwait(true);
                    Assert.True(await DispatcherWaits.WaitUntilAsync(Dispatcher.CurrentDispatcher, milliseconds: 2000, () => queued.IsCompleted).ConfigureAwait(true));
                    Assert.True(queued.IsCanceled);
                    Assert.False(first.IsCompleted);
                    Assert.False(third.IsCompleted);
                    Assert.Equal(1, calls);
                }
                finally
                {
                    released = true;
                }

                Assert.Equal(1, await first.ConfigureAwait(true));
                Assert.Equal(1, await third.ConfigureAwait(true));
                Assert.Equal(2, calls);
                Assert.Equal([1, 2], collection);
            });
        }

        /// <summary>
        /// Resumes incremental loading after a collection observer throws.
        /// </summary>
        /// <param name="countAtFailure">The collection count at which the observer throws during an addition.</param>
        /// <param name="retryAppended">The number of items expected to be added on retry.</param>
        [Theory]
        [InlineData(1, 2)]
        [InlineData(3, 1)]
        public Task LoadMoreAsync_ResumesAfterAnObserverThrowsAsync(int countAtFailure, int retryAppended)
        {
            return WpfTestSta.RunOnStaAsync(async () =>
            {
                List<object?> continuations = [];
                IncrementalLoadingCollection<int> collection = new(new PageSource((continuation, _) =>
                {
                    continuations.Add(continuation);
                    IncrementalPage<int> page = continuation is null
                        ? new IncrementalPage<int>([1, 2, 3], "next", hasMoreItems: true)
                        : new IncrementalPage<int>([4], continuation: null, hasMoreItems: false);
                    return Task.FromResult(page);
                }));

                void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs args)
                {
                    if (args.Action is NotifyCollectionChangedAction.Add && collection.Count == countAtFailure)
                    {
                        throw new InvalidOperationException("Observer failed");
                    }
                }

                collection.CollectionChanged += OnCollectionChanged;

                CancellationToken cancellation = TestContext.Current.CancellationToken;
                _ = await Assert.ThrowsAsync<InvalidOperationException>(() => collection.LoadMoreAsync(cancellation)).ConfigureAwait(true);
                Assert.Equal(countAtFailure, collection.Count);
                Assert.Null(Assert.Single(continuations));
                collection.CollectionChanged -= OnCollectionChanged;

                Assert.Equal(retryAppended, await collection.LoadMoreAsync(cancellation).ConfigureAwait(true));
                if (countAtFailure is 1)
                {
                    Assert.Null(Assert.Single(continuations));
                    Assert.Equal(1, await collection.LoadMoreAsync(cancellation).ConfigureAwait(true));
                }

                Assert.Equal<object?>([null, "next"], continuations);
                Assert.Equal([1, 2, 3, 4], collection);
                Assert.False(collection.HasMoreItems);
            });
        }

        /// <summary>
        /// Discards a pending page if an observer resets the collection during publication.
        /// </summary>
        [Fact]
        public Task LoadMoreAsync_ObserverResetDiscardsThePendingPageAsync()
        {
            return WpfTestSta.RunOnStaAsync(static async () =>
            {
                int requests = 0;
                IncrementalLoadingCollection<int> collection = new(new PageSource((continuation, _) =>
                {
                    Assert.Null(continuation);
                    return Task.FromResult(++requests is 1
                        ? new IncrementalPage<int>([1, 2], "obsolete", hasMoreItems: true)
                        : new IncrementalPage<int>([3], continuation: null, hasMoreItems: false));
                }));

                void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs args)
                {
                    if (args.Action is NotifyCollectionChangedAction.Add)
                    {
                        collection.Reset();
                        throw new InvalidOperationException("Observer reset the collection");
                    }
                }

                collection.CollectionChanged += OnCollectionChanged;
                CancellationToken cancellation = TestContext.Current.CancellationToken;
                _ = await Assert.ThrowsAsync<InvalidOperationException>(() => collection.LoadMoreAsync(cancellation)).ConfigureAwait(true);
                Assert.Empty(collection);
                collection.CollectionChanged -= OnCollectionChanged;

                Assert.Equal(1, await collection.LoadMoreAsync(cancellation).ConfigureAwait(true));
                Assert.Equal(3, Assert.Single(collection));
                Assert.Equal(2, requests);
            });
        }

        private static Task CancelAsync(CancellationTokenSource cancellation)
        {
#if NETFRAMEWORK
            cancellation.Cancel();
            return Task.CompletedTask;
#else
            return cancellation.CancelAsync();
#endif
        }

        private sealed class PageSource(Func<object?, CancellationToken, Task<IncrementalPage<int>>> load) : IIncrementalPageSource<int>
        {
            public Task<IncrementalPage<int>> LoadPageAsync(object? continuation, CancellationToken cancellationToken)
            {
                return load(continuation, cancellationToken);
            }
        }
    }
}
