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
using System.Collections;

namespace Fluence.Wpf.Controls
{
    /// <summary>
    /// Supplies the complete synchronous data hierarchy and persistent check state for
    /// virtualized multiple selection. The caller binds each generated item's
    /// <see cref="TreeViewItem.IsSelectionChecked"/> to the same state.
    /// </summary>
    public interface ITreeViewSelectionAdapter
    {
        /// <summary>
        /// Raised after a child collection or checked state changes outside the tree.
        /// </summary>
        event EventHandler<EventArgs>? StateChanged;

        /// <summary>
        /// Returns every child shown by the item's hierarchical template, in display order.
        /// </summary>
        /// <param name="item">The data item.</param>
        IEnumerable GetChildren(object item);

        /// <summary>
        /// Gets the persistent checked state of an item.
        /// </summary>
        /// <param name="item">The data item.</param>
        bool? GetChecked(object item);

        /// <summary>
        /// Persists the checked state of an item and notifies its template binding.
        /// </summary>
        /// <param name="item">The data item.</param>
        /// <param name="value">The checked state.</param>
        void SetChecked(object item, bool? value);
    }
}
