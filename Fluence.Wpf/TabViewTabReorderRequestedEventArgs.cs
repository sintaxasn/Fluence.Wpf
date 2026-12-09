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
using System.Windows;
using Fluence.Wpf.Controls;

namespace Fluence.Wpf
{
    /// <summary>
    /// Describes a requested move within one <see cref="TabView"/>.
    /// </summary>
    /// <param name="source">The tab view receiving the request.</param>
    /// <param name="item">The item being moved.</param>
    /// <param name="oldIndex">The item's index before the move.</param>
    /// <param name="newIndex">The item's index after the move.</param>
    public sealed class TabViewTabReorderRequestedEventArgs(TabView source, object? item, int oldIndex, int newIndex)
        : RoutedEventArgs(TabView.TabReorderRequestedEvent, source)
    {
        /// <summary>
        /// Gets the item to move.
        /// </summary>
        public object? Item { get; } = item;

        /// <summary>
        /// Gets the original item index.
        /// </summary>
        public int OldIndex { get; } = oldIndex;

        /// <summary>
        /// Gets the destination index in the resulting order.
        /// </summary>
        public int NewIndex { get; } = newIndex;

        /// <summary>
        /// Gets or sets whether the request should be canceled.
        /// </summary>
        public bool Cancel { get; set; }

        /// <inheritdoc />
        protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
        {
            ((EventHandler<TabViewTabReorderRequestedEventArgs>)genericHandler)(genericTarget, this);
        }
    }
}
