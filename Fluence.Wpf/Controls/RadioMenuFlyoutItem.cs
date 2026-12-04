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
using System.Windows;
using System.Windows.Controls;

namespace Fluence.Wpf.Controls
{
    /// <summary>
    /// Represents an exclusive, checkable choice among menu items with the same group name.
    /// </summary>
    /// <remarks>
    /// The group is scoped to the immediate menu or submenu. Invoking the selected item keeps
    /// it selected and still executes its command. An application may clear a selection explicitly.
    /// </remarks>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0053", Justification = "Consumers can derive custom WPF controls from this control.")]
    public class RadioMenuFlyoutItem : MenuItem
    {
        /// <summary>
        /// Identifies the <see cref="GroupName"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty GroupNameProperty = DependencyProperty.Register(
            nameof(GroupName), typeof(string), typeof(RadioMenuFlyoutItem),
            new FrameworkPropertyMetadata(string.Empty, OnGroupNameChanged));

        static RadioMenuFlyoutItem()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(RadioMenuFlyoutItem), new FrameworkPropertyMetadata(typeof(RadioMenuFlyoutItem)));
            IsCheckableProperty.OverrideMetadata(typeof(RadioMenuFlyoutItem), new FrameworkPropertyMetadata(defaultValue: true));
            IsCheckedProperty.OverrideMetadata(
                typeof(RadioMenuFlyoutItem),
                new FrameworkPropertyMetadata(defaultValue: false, propertyChangedCallback: null, CoerceIsChecked));
        }

        /// <summary>
        /// Initializes a checkable menu item.
        /// </summary>
        public RadioMenuFlyoutItem()
        {
            Loaded += OnLoaded;
        }

        /// <summary>
        /// Gets or sets the case-sensitive group name within the immediate owner.
        /// The empty name groups otherwise unnamed choices in that owner.
        /// </summary>
        public string GroupName
        {
            get => (string?)GetValue(GroupNameProperty) ?? string.Empty;
            set => SetValue(GroupNameProperty, value);
        }

        /// <inheritdoc />
        protected override void OnChecked(RoutedEventArgs e)
        {
            ClearOtherChoices();
            base.OnChecked(e);
        }

        /// <inheritdoc />
        protected override void OnClick()
        {
            // WPF's MenuItem invokes and dismisses its owner itself, but normally toggles
            // an already checked item off before doing so. Keep its native invocation path.
            _keepCheckedDuringInvocation = IsCheckable;
            try
            {
                base.OnClick();
            }
            finally
            {
                _keepCheckedDuringInvocation = false;
            }

            if (IsCheckable)
            {
                SetCurrentValue(IsCheckedProperty, value: true);
            }
        }

        private static object CoerceIsChecked(DependencyObject element, object value)
        {
            return ((RadioMenuFlyoutItem)element)._keepCheckedDuringInvocation || (bool)value;
        }

        private static void OnGroupNameChanged(DependencyObject element, DependencyPropertyChangedEventArgs args)
        {
            ((RadioMenuFlyoutItem)element).ClearOtherChoices();
        }

        private void OnLoaded(object sender, RoutedEventArgs args)
        {
            ClearOtherChoices();
        }

        private void ClearOtherChoices()
        {
            if (!IsChecked || FindOwner(this) is not ItemsControl owner)
            {
                return;
            }

            List<RadioMenuFlyoutItem> peers = [];
            for (int index = 0; index < owner.Items.Count; index++)
            {
                if ((owner.ItemContainerGenerator.ContainerFromIndex(index) ?? owner.Items[index]) is RadioMenuFlyoutItem peer
                    && !ReferenceEquals(peer, this) && peer.IsChecked && string.Equals(peer.GroupName, GroupName, StringComparison.Ordinal))
                {
                    peers.Add(peer);
                }
            }

            foreach (RadioMenuFlyoutItem peer in peers)
            {
                if (!IsChecked || !ReferenceEquals(FindOwner(this), owner))
                {
                    return;
                }

                if (ReferenceEquals(FindOwner(peer), owner)
                    && string.Equals(peer.GroupName, GroupName, StringComparison.Ordinal))
                {
                    peer.SetCurrentValue(IsCheckedProperty, value: false);
                }
            }
        }

        private static ItemsControl? FindOwner(RadioMenuFlyoutItem item)
        {
            return ItemsControlFromItemContainer(item) ?? item.Parent as ItemsControl;
        }

        private bool _keepCheckedDuringInvocation;
    }
}
