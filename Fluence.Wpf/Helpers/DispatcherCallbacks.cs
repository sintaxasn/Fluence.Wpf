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
using System.Diagnostics.CodeAnalysis;
using System.Windows.Threading;

namespace Fluence.Wpf.Helpers
{
    internal static class DispatcherCallbacks
    {
        /// <summary>
        /// Queues a WPF notification on its owner's dispatcher with the requested event priority.
        /// </summary>
        /// <param name="dispatcher">The dispatcher that owns the affected WPF object.</param>
        /// <param name="callback">The notification to deliver.</param>
        /// <param name="priority">The priority at which WPF processes the notification.</param>
        [SuppressMessage("Usage", "VSTHRD001", Justification = "WPF input, binding, and layout notifications must retain their priority on the owning dispatcher.")]
        [SuppressMessage("Usage", "MA0134", Justification = "A posted notification has no result. BeginInvoke routes callback exceptions through the WPF dispatcher.")]
        internal static void Post(Dispatcher dispatcher, Action callback, DispatcherPriority priority = DispatcherPriority.Normal)
        {
            _ = dispatcher.BeginInvoke(priority, callback);
        }
    }
}
