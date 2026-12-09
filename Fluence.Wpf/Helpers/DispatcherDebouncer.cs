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
using System.Windows.Threading;

namespace Fluence.Wpf.Helpers
{
    /// <summary>
    /// Runs only the most recent pending callback after a quiet interval on the owning dispatcher.
    /// </summary>
    internal sealed class DispatcherDebouncer : IDisposable
    {
        private readonly DispatcherTimer _timer;
        private Action? _pending;
        private bool _disposed;

        internal DispatcherDebouncer(Dispatcher dispatcher, TimeSpan delay)
        {
            _timer = new DispatcherTimer(DispatcherPriority.Background, dispatcher) { Interval = delay };
            _timer.Tick += OnTick;
        }

        internal void Schedule(Action callback)
        {
            _timer.Dispatcher.VerifyAccess();
            if (_disposed || _timer.Dispatcher.HasShutdownStarted)
            {
                return;
            }

            _pending = callback;
            _timer.Stop();
            _timer.Start();
        }

        internal void Cancel()
        {
            _timer.Dispatcher.VerifyAccess();
            _timer.Stop();
            _pending = null;
        }

        public void Dispose()
        {
            _timer.Dispatcher.VerifyAccess();
            Cancel();
            _timer.Tick -= OnTick;
            _disposed = true;
        }

        private void OnTick(object? sender, EventArgs e)
        {
            _timer.Dispatcher.VerifyAccess();
            Action? callback = _pending;
            Cancel();
            if (!_timer.Dispatcher.HasShutdownStarted)
            {
                callback?.Invoke();
            }
        }
    }
}
