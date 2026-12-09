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
using Fluence.Wpf.Controls;

namespace Fluence.Wpf
{
    /// <summary>
    /// Describes an application-owned transfer between tab views.
    /// </summary>
    public sealed class TabViewTabTransferRequestedEventArgs : EventArgs
    {
        internal TabViewTabTransferRequestedEventArgs(TabView source, TabView? destination, object item, int oldIndex, int newIndex)
        {
            Source = source;
            Destination = destination;
            Item = item;
            OldIndex = oldIndex;
            NewIndex = newIndex;
        }

        /// <summary>
        /// Gets the source view.
        /// </summary>
        public TabView Source { get; }

        /// <summary>
        /// Gets the destination view, or <see langword="null"/> for a tear-out request.
        /// </summary>
        public TabView? Destination { get; }

        /// <summary>
        /// Gets the data item.
        /// </summary>
        public object Item { get; }

        /// <summary>
        /// Gets the original index.
        /// </summary>
        public int OldIndex { get; }

        /// <summary>
        /// Gets the requested insertion index, or -1 for a tear-out request.
        /// </summary>
        public int NewIndex { get; }

        /// <summary>
        /// Gets or sets whether the destination rejects the transfer.
        /// </summary>
        public bool Cancel { get; set; }
    }
}
