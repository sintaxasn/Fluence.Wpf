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

using System.Windows;
using System.Windows.Input;
using Fluence.Wpf.Helpers;

namespace Fluence.Wpf.Controls
{
    /// <summary>
    /// Adds opt-in editing behavior to WPF text boxes.
    /// </summary>
    public static class TextBoxExtensions
    {
        /// <summary>
        /// Identifies the attached property that selects text when an editor first receives focus.
        /// </summary>
        public static readonly DependencyProperty AutoSelectOnFocusProperty = DependencyProperty.RegisterAttached(
            "AutoSelectOnFocus",
            typeof(bool),
            typeof(TextBoxExtensions),
            new PropertyMetadata(defaultValue: false, OnAutoSelectOnFocusChanged));

        private static readonly DependencyProperty PointerOriginProperty = DependencyProperty.RegisterAttached(
            "PointerOrigin", typeof(Point?), typeof(TextBoxExtensions), new PropertyMetadata(defaultValue: null));

        private static readonly MouseButtonEventHandler PointerReleased = OnMouseLeftButtonUp;

        /// <summary>
        /// Gets whether the editor selects all text on entry.
        /// </summary>
        /// <param name="element">The text box.</param>
        /// <returns>Whether automatic selection is enabled.</returns>
        public static bool GetAutoSelectOnFocus(this DependencyObject element)
        {
            return (bool)element.GetValue(AutoSelectOnFocusProperty);
        }

        /// <summary>
        /// Sets whether the editor selects all text on entry.
        /// </summary>
        /// <param name="element">The text box.</param>
        /// <param name="value">Whether automatic selection is enabled.</param>
        public static void SetAutoSelectOnFocus(this DependencyObject element, bool value)
        {
            element.SetValue(AutoSelectOnFocusProperty, value);
        }

        private static void OnAutoSelectOnFocusChanged(DependencyObject element, DependencyPropertyChangedEventArgs args)
        {
            if (element is not System.Windows.Controls.TextBox textBox)
            {
                return;
            }

            if (args.NewValue is true)
            {
                textBox.GotKeyboardFocus += OnGotKeyboardFocus;
                textBox.LostKeyboardFocus += OnLostKeyboardFocus;
                textBox.PreviewMouseLeftButtonDown += OnPreviewMouseLeftButtonDown;
                textBox.PreviewMouseMove += OnPreviewMouseMove;
                textBox.AddHandler(UIElement.MouseLeftButtonUpEvent, PointerReleased, handledEventsToo: true);
                textBox.Unloaded += OnUnloaded;
            }
            else
            {
                textBox.GotKeyboardFocus -= OnGotKeyboardFocus;
                textBox.LostKeyboardFocus -= OnLostKeyboardFocus;
                textBox.PreviewMouseLeftButtonDown -= OnPreviewMouseLeftButtonDown;
                textBox.PreviewMouseMove -= OnPreviewMouseMove;
                textBox.RemoveHandler(UIElement.MouseLeftButtonUpEvent, PointerReleased);
                textBox.Unloaded -= OnUnloaded;
                textBox.ClearValue(PointerOriginProperty);
            }
        }

        private static void OnGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs args)
        {
            System.Windows.Controls.TextBox textBox = (System.Windows.Controls.TextBox)sender;
            if (ReferenceEquals(args.NewFocus, textBox) && (textBox.GetValue(PointerOriginProperty) is null || Mouse.LeftButton is MouseButtonState.Released))
            {
                textBox.SelectAll();
            }
        }

        private static void OnLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs args)
        {
            ((System.Windows.Controls.TextBox)sender).ClearValue(PointerOriginProperty);
        }

        private static void OnPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs args)
        {
            System.Windows.Controls.TextBox textBox = (System.Windows.Controls.TextBox)sender;
            textBox.ClearValue(PointerOriginProperty);
            if (!textBox.IsKeyboardFocusWithin &&
                args.ClickCount is 1 &&
                InputAncestry.IsOrdinaryDescendant(args.OriginalSource, textBox))
            {
                textBox.SetValue(PointerOriginProperty, args.GetPosition(textBox));
            }
        }

        private static void OnPreviewMouseMove(object sender, MouseEventArgs args)
        {
            System.Windows.Controls.TextBox textBox = (System.Windows.Controls.TextBox)sender;
            if (textBox.GetValue(PointerOriginProperty) is Point origin &&
                (args.LeftButton is MouseButtonState.Released || InputAncestry.ReachedDragThreshold(origin, args.GetPosition(textBox))))
            {
                textBox.ClearValue(PointerOriginProperty);
            }
        }

        private static void OnMouseLeftButtonUp(object sender, MouseButtonEventArgs args)
        {
            System.Windows.Controls.TextBox textBox = (System.Windows.Controls.TextBox)sender;
            Point? origin = (Point?)textBox.GetValue(PointerOriginProperty);
            textBox.ClearValue(PointerOriginProperty);
            Point current = args.GetPosition(textBox);
            if (origin is Point start &&
                textBox.IsKeyboardFocused &&
                textBox.SelectionLength is 0 &&
                new Rect(textBox.RenderSize).Contains(current) &&
                !InputAncestry.ReachedDragThreshold(start, current))
            {
                textBox.SelectAll();
            }
        }

        private static void OnUnloaded(object sender, RoutedEventArgs args)
        {
            ((System.Windows.Controls.TextBox)sender).ClearValue(PointerOriginProperty);
        }
    }
}
