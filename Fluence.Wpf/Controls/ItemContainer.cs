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
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using Fluence.Wpf.Automation;

namespace Fluence.Wpf.Controls
{
    /// <summary>
    /// Presents an item with opt-in selection state and a distinct invocation action.
    /// </summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0053", Justification = "Consumers can derive custom WPF controls from this control.")]
    public class ItemContainer : ContentControl
    {
        private static readonly DependencyPropertyKey IsPressedPropertyKey =
            DependencyProperty.RegisterReadOnly(nameof(IsPressed), typeof(bool), typeof(ItemContainer), new PropertyMetadata(defaultValue: false));

        /// <summary>
        /// Identifies the <see cref="IsSelected"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty IsSelectedProperty = Selector.IsSelectedProperty.AddOwner(
            typeof(ItemContainer),
            new FrameworkPropertyMetadata(defaultValue: false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsSelectedChanged));

        /// <summary>
        /// Identifies the read-only <see cref="IsPressed"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty IsPressedProperty = IsPressedPropertyKey.DependencyProperty;

        static ItemContainer()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(ItemContainer), new FrameworkPropertyMetadata(typeof(ItemContainer)));
        }

        /// <summary>
        /// Creates an item container.
        /// </summary>
        public ItemContainer()
        {
            DataContextChanged += OnDataContextChanged;
            Unloaded += OnUnloaded;
        }

        /// <summary>
        /// Occurs when the container is invoked by its own input or automation.
        /// </summary>
        public event EventHandler? Invoked;

        /// <summary>
        /// Gets or sets the item selection state. Invocation leaves this value to the owner.
        /// </summary>
        public bool IsSelected
        {
            get => (bool)GetValue(IsSelectedProperty);
            set => SetValue(IsSelectedProperty, value);
        }

        /// <summary>
        /// Gets a value indicating whether a pointer press is active.
        /// </summary>
        public bool IsPressed => (bool)GetValue(IsPressedProperty);

        /// <inheritdoc />
        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new ItemContainerAutomationPeer(this);
        }

        /// <inheritdoc />
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            if (e.Handled || !IsEnabled || IsInteractiveDescendant(e.OriginalSource) || !CaptureMouse())
            {
                return;
            }

            SetValue(IsPressedPropertyKey, value: true);
            _ = Focus();
            e.Handled = true;
        }

        /// <inheritdoc />
        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            if (!IsPressed)
            {
                return;
            }

            Point position = e.GetPosition(this);
            bool inside = new Rect(RenderSize).Contains(position);
            CancelPointerPress();
            if (inside && IsEnabled)
            {
                Invoke();
            }

            e.Handled = true;
        }

        /// <inheritdoc />
        protected override void OnLostMouseCapture(MouseEventArgs e)
        {
            base.OnLostMouseCapture(e);
            if (ReferenceEquals(e.OriginalSource, this))
            {
                SetValue(IsPressedPropertyKey, value: false);
            }
        }

        /// <inheritdoc />
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!e.Handled && IsEnabled && ReferenceEquals(e.OriginalSource, this) && e.Key is Key.Enter or Key.Space)
            {
                e.Handled = true;
                if (!e.IsRepeat)
                {
                    Invoke();
                }
            }
        }

        internal void Invoke()
        {
            Invoked?.Invoke(this, EventArgs.Empty);
        }

        private static void OnIsSelectedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ItemContainer control = (ItemContainer)d;
            if (ItemsControl.ItemsControlFromItemContainer(control) is Selector)
            {
                control.RaiseEvent(new RoutedEventArgs((bool)e.NewValue ? Selector.SelectedEvent : Selector.UnselectedEvent, control));
            }
        }

        private bool IsInteractiveDescendant(object source)
        {
            DependencyObject? current = source as DependencyObject;
            while (current is not null && !ReferenceEquals(current, this))
            {
                if (current is IInputElement { Focusable: true })
                {
                    return true;
                }

                current = current switch
                {
                    Visual or Visual3D => VisualTreeHelper.GetParent(current),
                    FrameworkContentElement element => element.Parent ?? ContentOperations.GetParent(element),
                    ContentElement element => ContentOperations.GetParent(element),
                    _ => LogicalTreeHelper.GetParent(current),
                };
            }

            return false;
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            CancelPointerPress();
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            CancelPointerPress();
        }

        private void CancelPointerPress()
        {
            SetValue(IsPressedPropertyKey, value: false);
            if (IsMouseCaptured)
            {
                ReleaseMouseCapture();
            }
        }
    }
}
