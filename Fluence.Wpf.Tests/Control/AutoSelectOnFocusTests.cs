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

using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests text selection on keyboard and pointer focus.
    /// </summary>
    public sealed class AutoSelectOnFocusTests
    {
        /// <summary>
        /// Selects text on keyboard entry only when automatic selection is enabled.
        /// </summary>
        [Fact]
        public Task KeyboardEntrySelectsOnlyWhenEnabledAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                System.Windows.Controls.TextBox editor = new() { Text = "Draft text" };
                Controls.TextBoxExtensions.SetAutoSelectOnFocus(editor, value: true);

                RaiseKeyboardEntry(editor);
                Assert.Equal(editor.Text, editor.SelectedText);

                editor.Select(2, 0);
                Controls.TextBoxExtensions.SetAutoSelectOnFocus(editor, value: false);
                RaiseKeyboardEntry(editor);
                Assert.Equal(2, editor.CaretIndex);
                Assert.Equal(0, editor.SelectionLength);

                Controls.TextBoxExtensions.SetAutoSelectOnFocus(editor, value: true);
                editor.RaiseEvent(new RoutedEventArgs(FrameworkElement.UnloadedEvent));
                RaiseKeyboardEntry(editor);
                Assert.Equal(editor.Text, editor.SelectedText);
            });
        }

        private static void RaiseKeyboardEntry(System.Windows.Controls.TextBox editor)
        {
            KeyboardFocusChangedEventArgs args = new(Keyboard.PrimaryDevice, 0, new System.Windows.Controls.TextBox(), editor)
            {
                RoutedEvent = Keyboard.GotKeyboardFocusEvent,
            };
            editor.RaiseEvent(args);
        }
    }
}
