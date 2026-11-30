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
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Fluence.Wpf.Controls
{
    // Template-only state. Does not capture the pointer or handle routed input.
    internal static class ItemPressState
    {
        internal static readonly DependencyProperty IsPressedProperty =
            DependencyProperty.RegisterAttached("IsPressed", typeof(bool), typeof(ItemPressState),
                new FrameworkPropertyMetadata(defaultValue: false));

        public static bool GetIsPressed(DependencyObject element)
        {
            return (bool)element.GetValue(IsPressedProperty);
        }

        private static void SetIsPressed(DependencyObject element, bool value)
        {
            element.SetValue(IsPressedProperty, value);
        }

        internal static void Register<T>() where T : FrameworkElement
        {
            EventManager.RegisterClassHandler(typeof(T), UIElement.PreviewMouseLeftButtonDownEvent,
                new MouseButtonEventHandler(OnDown));
            EventManager.RegisterClassHandler(typeof(T), UIElement.PreviewMouseLeftButtonUpEvent,
                new MouseButtonEventHandler(OnUp), handledEventsToo: true);
            EventManager.RegisterClassHandler(typeof(T), UIElement.MouseLeaveEvent,
                new MouseEventHandler(OnLeave), handledEventsToo: true);
            EventManager.RegisterClassHandler(typeof(T), UIElement.LostMouseCaptureEvent,
                new MouseEventHandler(OnLeave), handledEventsToo: true);
        }

        private static void OnDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is not FrameworkElement item || !item.IsEnabled || e.ChangedButton is not MouseButton.Left)
            {
                return;
            }

            // Buttons inside a header or row own their own press feedback.
            for (DependencyObject? current = e.OriginalSource as DependencyObject;
                 current is not null && !ReferenceEquals(current, item);
                 current = current is Visual ? VisualTreeHelper.GetParent(current) : LogicalTreeHelper.GetParent(current))
            {
                if (current is ButtonBase or TreeViewItem or System.Windows.Controls.ListBoxItem or TabViewItem)
                {
                    return;
                }
            }

            if (!GetIsPressed(item))
            {
                SetIsPressed(item, value: true);
                item.IsEnabledChanged += OnIsEnabledChanged;
                item.DataContextChanged += OnDataContextChanged;
                item.Unloaded += OnUnloaded;
            }
        }

        private static void OnUp(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement item)
            {
                ClearPress(item);
            }
        }

        private static void OnLeave(object sender, MouseEventArgs e)
        {
            if (sender is FrameworkElement item)
            {
                ClearPress(item);
            }
        }

        private static void OnUnloaded(object sender, RoutedEventArgs e)
        {
            if (ReferenceEquals(sender, e.OriginalSource) && sender is FrameworkElement item)
            {
                ClearPress(item);
            }
        }

        private static void ClearPress(FrameworkElement item)
        {
            if (GetIsPressed(item))
            {
                SetIsPressed(item, value: false);
                item.IsEnabledChanged -= OnIsEnabledChanged;
                item.DataContextChanged -= OnDataContextChanged;
                item.Unloaded -= OnUnloaded;
            }
        }

        private static void OnIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (e.NewValue is false && sender is FrameworkElement item)
            {
                ClearPress(item);
            }
        }

        private static void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (sender is FrameworkElement item)
            {
                ClearPress(item);
            }
        }
    }
}
