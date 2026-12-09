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
    /// Provides data for the <see cref="AutoSuggestBox.TextChanged"/> event.
    /// </summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0053", Justification = "The published API permits consumers to derive from this type.")]
    public class AutoSuggestBoxTextChangedEventArgs : EventArgs
    {
        /// <summary>
        /// Gets or sets the reason the text changed.
        /// </summary>
        public AutoSuggestionBoxTextChangeReason Reason { get; set; }

        /// <summary>
        /// Returns whether the text of the <see cref="AutoSuggestBox"/> that raised this event
        /// is unchanged since the event was raised. Use this WinUI parity helper to discard
        /// stale asynchronous filtering results. Returns <see langword="true"/> for instances
        /// not raised by an <see cref="AutoSuggestBox"/>.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> when no later text change has occurred and, for a lookup,
        /// the owning box has not cancelled the request; otherwise <see langword="false"/>.
        /// </returns>
        public bool CheckCurrent()
        {
            return _owner is null || (_textVersion == _owner.TextChangeVersion
                && (_lookupVersion is null || _lookupVersion == _owner.LookupVersion));
        }

        /// <summary>
        /// Captures the owning box's versions at raise time so <see cref="CheckCurrent"/>
        /// can detect later changes.
        /// </summary>
        /// <param name="owner">The box raising the event.</param>
        /// <param name="isLookup">Whether changes to the lookup lifecycle invalidate this request.</param>
        internal void Capture(AutoSuggestBox owner, bool isLookup = false)
        {
            _owner = owner;
            _textVersion = owner.TextChangeVersion;
            _lookupVersion = isLookup ? owner.LookupVersion : null;
        }

        /// <summary>
        /// The box that raised this event, when raised by a control.
        /// </summary>
        private AutoSuggestBox? _owner;

        /// <summary>
        /// The text revision of the owning box at the moment the event was raised.
        /// </summary>
        private long _textVersion;
        private long? _lookupVersion;
    }
}
