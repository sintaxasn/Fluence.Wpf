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
using System.Windows.Controls;
using System.Windows.Input;
using Fluence.Wpf.Helpers;

namespace Fluence.Wpf.Controls
{
    /// <summary>
    /// Adds opt-in behaviors to WPF list views.
    /// </summary>
    public static class ListViewExtensions
    {
        /// <summary>
        /// Identifies the command invoked with an item after a primary click or when Enter is pressed on its row.
        /// </summary>
        public static readonly DependencyProperty ItemInvokedCommandProperty = DependencyProperty.RegisterAttached(
            "ItemInvokedCommand",
            typeof(ICommand),
            typeof(ListViewExtensions),
            new PropertyMetadata(defaultValue: null, OnItemInvokedCommandChanged));

        private static readonly DependencyProperty PressProperty = DependencyProperty.RegisterAttached(
            "Press", typeof(Press), typeof(ListViewExtensions), new PropertyMetadata(defaultValue: null));

        /// <summary>
        /// Gets the list view's item invocation command.
        /// </summary>
        /// <param name="element">The list view.</param>
        /// <returns>The command, or null when invocation is disabled.</returns>
        public static ICommand? GetItemInvokedCommand(this DependencyObject element)
        {
            return (ICommand?)element.GetValue(ItemInvokedCommandProperty);
        }

        /// <summary>
        /// Sets the list view's item invocation command.
        /// </summary>
        /// <param name="element">The list view.</param>
        /// <param name="value">The command, or null to disable invocation.</param>
        public static void SetItemInvokedCommand(this DependencyObject element, ICommand? value)
        {
            element.SetValue(ItemInvokedCommandProperty, value);
        }

        private static void OnItemInvokedCommandChanged(DependencyObject element, DependencyPropertyChangedEventArgs args)
        {
            if (element is not System.Windows.Controls.ListView list)
            {
                return;
            }

            list.ClearValue(PressProperty);
            if (args.OldValue is null)
            {
                list.PreviewMouseLeftButtonDown += OnPreviewMouseLeftButtonDown;
                list.PreviewMouseLeftButtonUp += OnPreviewMouseLeftButtonUp;
                list.PreviewMouseMove += OnPreviewMouseMove;
                list.PreviewKeyDown += OnPreviewKeyDown;
                list.Unloaded += OnUnloaded;
            }
            else if (args.NewValue is null)
            {
                list.PreviewMouseLeftButtonDown -= OnPreviewMouseLeftButtonDown;
                list.PreviewMouseLeftButtonUp -= OnPreviewMouseLeftButtonUp;
                list.PreviewMouseMove -= OnPreviewMouseMove;
                list.PreviewKeyDown -= OnPreviewKeyDown;
                list.Unloaded -= OnUnloaded;
            }
        }

        private static void OnPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs args)
        {
            System.Windows.Controls.ListView list = (System.Windows.Controls.ListView)sender;
            list.ClearValue(PressProperty);
            if (args.ClickCount is 1 &&
                Keyboard.Modifiers is ModifierKeys.None &&
                FindOwnedItem(list, args.OriginalSource) is ListViewItem container)
            {
                object? item = list.ItemContainerGenerator.ItemFromContainer(container);
                if (!ReferenceEquals(item, DependencyProperty.UnsetValue))
                {
                    list.SetValue(PressProperty, new Press(container, item, args.GetPosition(list)));
                }
            }
        }

        private static void OnPreviewMouseMove(object sender, MouseEventArgs args)
        {
            System.Windows.Controls.ListView list = (System.Windows.Controls.ListView)sender;
            if (list.GetValue(PressProperty) is Press press &&
                (args.LeftButton is MouseButtonState.Released || InputAncestry.ReachedDragThreshold(press.Position, args.GetPosition(list))))
            {
                list.ClearValue(PressProperty);
            }
        }

        private static void OnPreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs args)
        {
            System.Windows.Controls.ListView list = (System.Windows.Controls.ListView)sender;
            Press? press = (Press?)list.GetValue(PressProperty);
            list.ClearValue(PressProperty);
            if (press is not null &&
                Keyboard.Modifiers is ModifierKeys.None &&
                ReferenceEquals(press.Container, FindOwnedItem(list, args.OriginalSource)) &&
                ReferenceEquals(press.Item, list.ItemContainerGenerator.ItemFromContainer(press.Container)) &&
                !InputAncestry.ReachedDragThreshold(press.Position, args.GetPosition(list)))
            {
                _ = TryInvoke(list, press.Container);
            }
        }

        private static void OnPreviewKeyDown(object sender, KeyEventArgs args)
        {
            System.Windows.Controls.ListView list = (System.Windows.Controls.ListView)sender;
            if (args.Key is Key.Enter &&
                !args.IsRepeat &&
                Keyboard.Modifiers is ModifierKeys.None &&
                FindOwnedItem(list, args.OriginalSource) is ListViewItem container)
            {
                args.Handled = TryInvoke(list, container);
            }
        }

        private static void OnUnloaded(object sender, RoutedEventArgs args)
        {
            ((System.Windows.Controls.ListView)sender).ClearValue(PressProperty);
        }

        private static ListViewItem? FindOwnedItem(System.Windows.Controls.ListView list, object source)
        {
            ListViewItem? container = InputAncestry.FindNonInteractiveAncestor<ListViewItem>(source, list);
            return container is { IsEnabled: true } && ReferenceEquals(ItemsControl.ItemsControlFromItemContainer(container), list)
                ? container
                : null;
        }

        private static bool TryInvoke(System.Windows.Controls.ListView list, ListViewItem container)
        {
            object? item = list.ItemContainerGenerator.ItemFromContainer(container);
            if (ReferenceEquals(item, DependencyProperty.UnsetValue))
            {
                return false;
            }

            ICommand? command = GetItemInvokedCommand(list);
            if (command is RoutedCommand routed)
            {
                if (!routed.CanExecute(item, container))
                {
                    return false;
                }

                routed.Execute(item, container);
                return true;
            }

            if (command?.CanExecute(item) is not true)
            {
                return false;
            }

            command.Execute(item);
            return true;
        }

        private sealed class Press(ListViewItem container, object? item, Point position)
        {
            internal ListViewItem Container { get; } = container;

            internal object? Item { get; } = item;

            internal Point Position { get; } = position;
        }
    }
}
