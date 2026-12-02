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
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace Fluence.Wpf.Controls
{
    /// <summary>
    /// A compact color swatch button that edits a bindable color in a light-dismiss flyout.
    /// </summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0053", Justification = "Consumers can derive custom WPF controls from this control.")]
    public class ColorPickerButton : Button
    {
        /// <summary>
        /// Identifies the <see cref="Color"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty ColorProperty =
            DependencyProperty.Register(
                nameof(Color),
                typeof(Color),
                typeof(ColorPickerButton),
                new FrameworkPropertyMetadata(Colors.Red, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        /// <summary>
        /// Identifies the <see cref="IsAlphaEnabled"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty IsAlphaEnabledProperty =
            DependencyProperty.Register(nameof(IsAlphaEnabled), typeof(bool), typeof(ColorPickerButton), new FrameworkPropertyMetadata(defaultValue: false));

        static ColorPickerButton()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(ColorPickerButton), new FrameworkPropertyMetadata(typeof(ColorPickerButton)));
        }

        /// <summary>
        /// Creates a color picker button.
        /// </summary>
        public ColorPickerButton()
        {
            Unloaded += OnUnloaded;
            IsEnabledChanged += OnIsEnabledChanged;
        }

        /// <summary>
        /// Gets or sets the color shown in the swatch and edited by the picker.
        /// </summary>
        public Color Color
        {
            get => (Color)GetValue(ColorProperty);
            set => SetValue(ColorProperty, value);
        }

        /// <summary>
        /// Gets or sets whether the picker offers opacity editing.
        /// </summary>
        public bool IsAlphaEnabled
        {
            get => (bool)GetValue(IsAlphaEnabledProperty);
            set => SetValue(IsAlphaEnabledProperty, value);
        }

        internal Flyout? PickerFlyout { get; private set; }

        /// <inheritdoc />
        protected override void OnClick()
        {
            base.OnClick();
            if (PickerFlyout?.IsOpen is true)
            {
                PickerFlyout.Hide();
                _ = Focus();
            }
            else
            {
                OpenPicker();
            }
        }

        /// <inheritdoc />
        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new ColorPickerButtonPeer(this);
        }

        private void OpenPicker()
        {
            if (!IsLoaded || !IsEnabled)
            {
                return;
            }

            Flyout flyout = PickerFlyout ??= CreatePickerFlyout();
            bool needsKeyboardHandler = flyout.Presenter is null;
            flyout.ShowAt(this);
            if (needsKeyboardHandler && flyout.Presenter is FrameworkElement presenter)
            {
                // FlyoutBase handles Escape first. Observe it after dismissal so focus can return
                // to the swatch without moving focus on an outside pointer dismissal.
                presenter.AddHandler(Keyboard.PreviewKeyDownEvent, new KeyEventHandler(OnPickerPreviewKeyDown), handledEventsToo: true);
            }
        }

        private Flyout CreatePickerFlyout()
        {
            ColorPicker picker = new();
            _ = picker.SetBinding(ColorPicker.ColorProperty, new Binding(nameof(Color)) { Source = this, Mode = BindingMode.TwoWay });
            _ = picker.SetBinding(ColorPicker.IsAlphaEnabledProperty, new Binding(nameof(IsAlphaEnabled)) { Source = this });

            Flyout flyout = new() { Content = picker, Placement = FlyoutPlacementMode.Bottom };
            flyout.Opened += OnPickerOpened;
            flyout.Closed += OnPickerClosed;
            return flyout;
        }

        private void OnPickerPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key is Key.Escape && PickerFlyout?.IsOpen is false && IsLoaded && IsEnabled)
            {
                _ = Focus();
            }
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            PickerFlyout?.Hide();
        }

        private void OnIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (e.NewValue is false)
            {
                PickerFlyout?.Hide();
            }
        }

        private void OnPickerOpened(object? sender, EventArgs e)
        {
            RaiseExpandedChanged(expanded: true);
        }

        private void OnPickerClosed(object? sender, EventArgs e)
        {
            RaiseExpandedChanged(expanded: false);
        }

        private void RaiseExpandedChanged(bool expanded)
        {
            if (UIElementAutomationPeer.FromElement(this) is AutomationPeer peer)
            {
                peer.RaisePropertyChangedEvent(
                    ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty,
                    expanded ? ExpandCollapseState.Collapsed : ExpandCollapseState.Expanded,
                    expanded ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed);
            }
        }

        private sealed class ColorPickerButtonPeer(ColorPickerButton owner) : ButtonAutomationPeer(owner), IExpandCollapseProvider
        {
            public ExpandCollapseState ExpandCollapseState => owner.PickerFlyout?.IsOpen is true
                ? ExpandCollapseState.Expanded
                : ExpandCollapseState.Collapsed;

            public override object GetPattern(PatternInterface patternInterface)
            {
                return patternInterface is PatternInterface.ExpandCollapse ? this : base.GetPattern(patternInterface);
            }

            public void Expand()
            {
                ThrowIfDisabled();
                owner.OpenPicker();
            }

            public void Collapse()
            {
                ThrowIfDisabled();
                owner.PickerFlyout?.Hide();
            }

            protected override string GetClassNameCore()
            {
                return nameof(ColorPickerButton);
            }

            protected override string GetNameCore()
            {
                string name = base.GetNameCore();
                return string.IsNullOrWhiteSpace(name) ? "Choose color" : name;
            }

            private void ThrowIfDisabled()
            {
                if (!IsEnabled())
                {
                    throw new ElementNotEnabledException();
                }
            }
        }
    }
}
