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
using System.Collections.ObjectModel;
using System.Linq;

namespace Fluence.Wpf.Collections
{
    /// <summary>
    /// A materialized page of items and its continuation state.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    public sealed class IncrementalPage<T>
    {
        /// <summary>
        /// Copies the supplied items so the page can cross from the provider to the UI dispatcher.
        /// </summary>
        /// <param name="items">The page's items, in display order.</param>
        /// <param name="continuation">An opaque token to pass back to the source.</param>
        /// <param name="hasMoreItems">Whether the source can provide another page.</param>
        public IncrementalPage(IEnumerable<T> items, object? continuation, bool hasMoreItems)
        {
            ArgumentNullException.ThrowIfNull(items);
            Items = Array.AsReadOnly(items.ToArray());
            Continuation = continuation;
            HasMoreItems = hasMoreItems;
        }

        /// <summary>
        /// Gets the items in this page.
        /// </summary>
        public ReadOnlyCollection<T> Items { get; }

        /// <summary>
        /// Gets the opaque token for the next request.
        /// </summary>
        public object? Continuation { get; }

        /// <summary>
        /// Gets a value indicating whether the source can provide another page.
        /// </summary>
        public bool HasMoreItems { get; }
    }
}
