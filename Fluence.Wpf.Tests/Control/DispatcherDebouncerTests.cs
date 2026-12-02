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
using System.Threading.Tasks;
using System.Windows.Threading;
using Fluence.Wpf.Helpers;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests scheduling, coalescing, and cancelling dispatcher callbacks.
    /// </summary>
    public sealed class DispatcherDebouncerTests
    {
        /// <summary>
        /// Executes the latest request once and allows that callback to schedule another request.
        /// </summary>
        [Fact]
        public Task LatestRequestRunsOnceAndCanScheduleTheNextAsync()
        {
            return WpfTestSta.RunOnStaAsync(static async () =>
            {
                List<int> calls = [];
                using DispatcherDebouncer debouncer = new(Dispatcher.CurrentDispatcher, TimeSpan.FromMilliseconds(10));
                debouncer.Schedule(() => calls.Add(1));
                debouncer.Schedule(() =>
                {
                    calls.Add(2);
                    debouncer.Schedule(() => calls.Add(3));
                });

                bool finished = await DispatcherWaits.WaitUntilAsync(Dispatcher.CurrentDispatcher, 2000, () => calls.Count >= 2).ConfigureAwait(true);
                Assert.True(finished);
                Assert.Equal([2, 3], calls);
            });
        }

        /// <summary>
        /// Drops pending dispatcher callbacks when the debouncer is canceled or disposed.
        /// </summary>
        [Fact]
        public Task CancelAndDisposeDropPendingCallbacksAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                List<int> calls = [];
                using DispatcherDebouncer debouncer = new(Dispatcher.CurrentDispatcher, TimeSpan.Zero);
                debouncer.Schedule(() => calls.Add(1));
                debouncer.Cancel();
                debouncer.Schedule(() => calls.Add(2));
                debouncer.Dispose();
                debouncer.Schedule(() => calls.Add(3));
                WpfTestSta.DrainDispatcher(Dispatcher.CurrentDispatcher);
                Assert.Empty(calls);
            });
        }
    }
}
