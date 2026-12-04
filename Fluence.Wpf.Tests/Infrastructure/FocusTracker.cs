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
using System.Windows;
using System.Windows.Automation;
using System.Windows.Input;

namespace Fluence.Wpf.Tests.Infrastructure
{
    /// <summary>
    /// Records a bounded focus history for test roots.
    /// </summary>
    internal sealed class FocusTracker : IDisposable
    {
        private const int HistoryLimit = 8;
        private readonly Dictionary<FrameworkElement, string> _roots = [];
        private readonly ObservableCollection<string> _entries = [];
        private bool _disposed;

        internal FocusTracker()
        {
            Entries = new ReadOnlyObservableCollection<string>(_entries);
        }

        internal ReadOnlyObservableCollection<string> Entries { get; }

        internal void Track(FrameworkElement root, string label)
        {
            if (_disposed || _roots.ContainsKey(root))
            {
                return;
            }

            _roots.Add(root, label);
            root.AddHandler(Keyboard.GotKeyboardFocusEvent, new KeyboardFocusChangedEventHandler(RecordFocus), handledEventsToo: true);
            if (root is Window window)
            {
                window.Closed += OnWindowClosed;
            }
        }

        internal void Untrack(FrameworkElement root)
        {
            if (!_roots.Remove(root))
            {
                return;
            }

            root.RemoveHandler(Keyboard.GotKeyboardFocusEvent, new KeyboardFocusChangedEventHandler(RecordFocus));
            if (root is Window window)
            {
                window.Closed -= OnWindowClosed;
            }
        }

        public void Dispose()
        {
            foreach (FrameworkElement root in new List<FrameworkElement>(_roots.Keys))
            {
                Untrack(root);
            }

            _disposed = true;
        }

        private void OnWindowClosed(object? sender, EventArgs e)
        {
            if (sender is Window window)
            {
                Untrack(window);
            }
        }

        private void RecordFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            if (sender is not FrameworkElement root || !_roots.TryGetValue(root, out string? label) ||
                e.NewFocus is not DependencyObject focused)
            {
                return;
            }

            string name = AutomationProperties.GetName(focused);
            if (string.IsNullOrWhiteSpace(name))
            {
                name = focused is FrameworkElement { Name.Length: > 0 } element
                    ? element.Name
                    : focused.GetType().Name;
            }

            if (_entries.Count >= HistoryLimit)
            {
                _entries.RemoveAt(_entries.Count - 1);
            }

            _entries.Insert(0, label + ": " + name);
        }
    }
}
