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
using System.Globalization;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Fluence.Wpf.Automation;
using Fluence.Wpf.Helpers;

// IMPORTANT: every reference to RepeatButton / TextBox in this file MUST be
// fully qualified (System.Windows.Controls.Primitives.RepeatButton,
// System.Windows.Controls.TextBox). The Fluence.Wpf.Controls namespace
// defines its own RepeatButton and TextBox subclasses, and because this file
// sits inside that namespace, any unqualified reference resolves to the
// Fluence subclass. The default NumberBox template instantiates the stock
// WPF primitives, so `as RepeatButton` against the Fluence subclass silently
// returns null and the spin-button Click handlers never get attached.
// Using aliases do not work here either - C# enforces CS0576 when an alias
// collides with a namespace member, so fully-qualified names are the only
// option.
namespace Fluence.Wpf.Controls
{
    /// <summary>
    /// A numeric input control with optional spin buttons and min/max clamping.
    /// </summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0053", Justification = "Consumers can derive custom WPF controls from this control.")]
    [TemplatePart(Name = PART_TextBox, Type = typeof(System.Windows.Controls.TextBox))]
    [TemplatePart(Name = PART_UpButton, Type = typeof(System.Windows.Controls.Primitives.RepeatButton))]
    [TemplatePart(Name = PART_DownButton, Type = typeof(System.Windows.Controls.Primitives.RepeatButton))]
    [TemplatePart(Name = PART_CompactPopup, Type = typeof(Popup))]
    public class NumberBox : Control
    {
        // Template part names. These must match the names used in the default control template.
        private const string PART_TextBox = "PART_TextBox";
        private const string PART_UpButton = "PART_UpButton";
        private const string PART_DownButton = "PART_DownButton";
        private const string PART_CompactPopup = "PART_CompactPopup";
        private const string PART_CompactUpButton = "PART_CompactUpButton";
        private const string PART_CompactDownButton = "PART_CompactDownButton";

        /// <summary>
        /// Initializes static members of the NumberBox class and overrides the default style metadata.
        /// </summary>
        /// <remarks>This static constructor ensures that the NumberBox control uses its custom style by
        /// associating the DefaultStyleKey with the NumberBox type. This enables the control to apply its default
        /// template as defined in themes or resource dictionaries.</remarks>
        static NumberBox()
        {
            DefaultStyleKeyProperty.OverrideMetadata(
                typeof(NumberBox),
                new FrameworkPropertyMetadata(typeof(NumberBox)));
            LanguageProperty.OverrideMetadata(typeof(NumberBox), new FrameworkPropertyMetadata(OnInputCultureChanged));
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="NumberBox"/> class.
        /// </summary>
        public NumberBox()
        {
            IsEnabledChanged += (sender, args) => UpdateCompactPopup();
            GotKeyboardFocus += (sender, args) => UpdateCompactPopup();
            LostKeyboardFocus += (sender, args) => ScheduleCompactPopupClose();
            Loaded += OnCompactLoaded;
            Unloaded += OnCompactUnloaded;
        }

        /// <summary>
        /// Identifies the <see cref="Value"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty ValueProperty =
            DependencyProperty.Register(
                nameof(Value),
                typeof(double),
                typeof(NumberBox),
                new FrameworkPropertyMetadata(
                    0.0,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                    OnValuePropertyChanged,
                    CoerceValueCallback));

        /// <summary>
        /// Identifies the <see cref="Minimum"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty MinimumProperty =
            DependencyProperty.Register(
                nameof(Minimum),
                typeof(double),
                typeof(NumberBox),
                new FrameworkPropertyMetadata(double.MinValue, OnMinMaxPropertyChanged));

        /// <summary>
        /// Identifies the <see cref="Maximum"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty MaximumProperty =
            DependencyProperty.Register(
                nameof(Maximum),
                typeof(double),
                typeof(NumberBox),
                new FrameworkPropertyMetadata(double.MaxValue, OnMinMaxPropertyChanged));

        /// <summary>
        /// Identifies the <see cref="SmallChange"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty SmallChangeProperty =
            DependencyProperty.Register(
                nameof(SmallChange),
                typeof(double),
                typeof(NumberBox),
                new FrameworkPropertyMetadata(1.0));

        /// <summary>
        /// Identifies the <see cref="LargeChange"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty LargeChangeProperty =
            DependencyProperty.Register(
                nameof(LargeChange),
                typeof(double),
                typeof(NumberBox),
                new FrameworkPropertyMetadata(10.0));

        /// <summary>
        /// Identifies the <see cref="Header"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty HeaderProperty =
            DependencyProperty.Register(
                nameof(Header),
                typeof(object),
                typeof(NumberBox),
                new FrameworkPropertyMetadata(propertyChangedCallback: null));

        /// <summary>
        /// Identifies the <see cref="SpinButtonPlacementMode"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty SpinButtonPlacementModeProperty =
            DependencyProperty.Register(
                nameof(SpinButtonPlacementMode),
                typeof(NumberBoxSpinButtonPlacementMode),
                typeof(NumberBox),
                new FrameworkPropertyMetadata(NumberBoxSpinButtonPlacementMode.Compact, OnSpinPlacementChanged));

        /// <summary>
        /// Identifies the <see cref="AcceptsExpression"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty AcceptsExpressionProperty =
            DependencyProperty.Register(
                nameof(AcceptsExpression),
                typeof(bool),
                typeof(NumberBox),
                new FrameworkPropertyMetadata(defaultValue: false, OnInputCultureChanged));

        /// <summary>
        /// Identifies the <see cref="PlaceholderText"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty PlaceholderTextProperty =
            DependencyProperty.Register(
                nameof(PlaceholderText),
                typeof(string),
                typeof(NumberBox),
                new FrameworkPropertyMetadata(propertyChangedCallback: null));

        /// <summary>
        /// Identifies the <see cref="Description"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty DescriptionProperty =
            DependencyProperty.Register(
                nameof(Description),
                typeof(string),
                typeof(NumberBox),
                new FrameworkPropertyMetadata(propertyChangedCallback: null));

        /// <summary>
        /// Identifies the <see cref="Text"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty TextProperty =
            DependencyProperty.Register(
                nameof(Text),
                typeof(string),
                typeof(NumberBox),
                new FrameworkPropertyMetadata(
                    "0",
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                    OnTextPropertyChanged));

        /// <summary>
        /// Occurs when <see cref="Value"/> changes after coercion.
        /// </summary>
        public event EventHandler<NumberBoxValueChangedEventArgs>? ValueChanged;

        /// <summary>
        /// Gets or sets the numeric value.
        /// </summary>
        public double Value
        {
            get => (double)GetValue(ValueProperty);
            set => SetValue(ValueProperty, value);
        }

        /// <summary>
        /// Gets or sets the minimum allowed value.
        /// </summary>
        public double Minimum
        {
            get => (double)GetValue(MinimumProperty);
            set => SetValue(MinimumProperty, value);
        }

        /// <summary>
        /// Gets or sets the maximum allowed value.
        /// </summary>
        public double Maximum
        {
            get => (double)GetValue(MaximumProperty);
            set => SetValue(MaximumProperty, value);
        }

        /// <summary>
        /// Gets or sets the increment used by spin buttons.
        /// </summary>
        public double SmallChange
        {
            get => (double)GetValue(SmallChangeProperty);
            set => SetValue(SmallChangeProperty, value);
        }

        /// <summary>
        /// Gets or sets the large increment (reserved for keyboard/page navigation).
        /// </summary>
        public double LargeChange
        {
            get => (double)GetValue(LargeChangeProperty);
            set => SetValue(LargeChangeProperty, value);
        }

        /// <summary>
        /// Gets or sets an optional header displayed above the input.
        /// </summary>
        public object Header
        {
            get => GetValue(HeaderProperty);
            set => SetValue(HeaderProperty, value);
        }

        /// <summary>
        /// Gets or sets where spin buttons are shown.
        /// </summary>
        public NumberBoxSpinButtonPlacementMode SpinButtonPlacementMode
        {
            get => (NumberBoxSpinButtonPlacementMode)GetValue(SpinButtonPlacementModeProperty);
            set => SetValue(SpinButtonPlacementModeProperty, value);
        }

        /// <summary>
        /// Gets or sets whether committing the input evaluates arithmetic expressions.
        /// </summary>
        /// <remarks>
        /// Supports addition, subtraction, multiplication, division, exponentiation, and parentheses.
        /// </remarks>
        public bool AcceptsExpression
        {
            get => (bool)GetValue(AcceptsExpressionProperty);
            set => SetValue(AcceptsExpressionProperty, value);
        }

        /// <summary>
        /// Gets or sets watermark text shown when the text box is empty.
        /// </summary>
        public string PlaceholderText
        {
            get => (string)GetValue(PlaceholderTextProperty);
            set => SetValue(PlaceholderTextProperty, value);
        }

        /// <summary>
        /// Gets or sets helper text displayed below the control.
        /// </summary>
        public string Description
        {
            get => (string)GetValue(DescriptionProperty);
            set => SetValue(DescriptionProperty, value);
        }

        /// <summary>
        /// Gets or sets the text representation of the value.
        /// </summary>
        public string Text
        {
            get => (string)GetValue(TextProperty);
            set => SetValue(TextProperty, value);
        }

        /// <summary>
        /// Updates <see cref="Value"/> from <see cref="Text"/> if parsing succeeds, and clears
        /// <see cref="Value"/> to <see cref="double.NaN"/> when the field is empty.
        /// </summary>
        /// <returns><see langword="true"/> if a number was parsed and applied; otherwise <see langword="false"/>.</returns>
        public bool TryParseText()
        {
            string text = Text ?? string.Empty;
            bool acceptsExpression = AcceptsExpression;
            bool isEmpty = string.IsNullOrWhiteSpace(text);
            double value = double.NaN;
            if (!isEmpty)
            {
                bool parsed = acceptsExpression
                    ? NumberBoxExpressionParser.TryParse(text, GetInputCulture(), out value)
                    : double.TryParse(text, NumberStyles.Any, CultureInfo.CurrentCulture, out value);
                if (!parsed || double.IsNaN(value))
                {
                    return false;
                }
            }

            if (!acceptsExpression)
            {
                // Keep the native coercion base value for existing plain-number consumers.
                Value = value;
                return !isEmpty;
            }

            double previous = Value;
            SetCurrentValue(ValueProperty, isEmpty ? value : ClampValue(value));
            if (!isEmpty && previous.Equals(Value))
            {
                // OnValuePropertyChanged only reformats when the effective value changes.
                UpdateTextFromValue();
            }

            return !isEmpty;
        }

        /// <summary>
        /// Raises the <see cref="ValueChanged"/> event.
        /// </summary>
        /// <param name="oldValue">The previous value.</param>
        /// <param name="newValue">The new value.</param>
        protected virtual void OnValueChanged(double oldValue, double newValue)
        {
            ValueChanged?.Invoke(this, new NumberBoxValueChangedEventArgs(oldValue, newValue));
            if (UIElementAutomationPeer.FromElement(this) is NumberBoxAutomationPeer peer)
            {
                peer.RaiseValueChanged(oldValue, newValue);
            }
        }

        /// <summary>
        /// Increments <see cref="Value"/> by <see cref="SmallChange"/> with clamping. A cleared
        /// value has nothing to step from, so the call does nothing.
        /// </summary>
        protected virtual void OnUpClick()
        {
            // WinUI guards its own StepValue the same way (NumberBox.cpp:605): NaN plus SmallChange
            // is NaN, so stepping a cleared box would only produce another cleared box.
            if (double.IsNaN(Value))
            {
                return;
            }
            Value = ClampValue(Value + SmallChange);
        }

        /// <summary>
        /// Decrements <see cref="Value"/> by <see cref="SmallChange"/> with clamping. A cleared
        /// value has nothing to step from, so the call does nothing.
        /// </summary>
        protected virtual void OnDownClick()
        {
            if (double.IsNaN(Value))
            {
                return;
            }
            Value = ClampValue(Value - SmallChange);
        }

        /// <inheritdoc />
        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new NumberBoxAutomationPeer(this);
        }

        /// <inheritdoc />
        protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
        {
            base.OnGotKeyboardFocus(e);
            if ((_partTextBox?.IsKeyboardFocusWithin) is false)
            {
                _ = _partTextBox.Focus();
            }
        }

        /// <inheritdoc />
        protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnPreviewMouseLeftButtonDown(e);
            if ((_partTextBox?.IsKeyboardFocusWithin) is false)
            {
                _ = _partTextBox.Focus();
            }
        }

        /// <inheritdoc />
        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            if (_partTextBox is not null)
            {
                _partTextBox.KeyDown -= OnPartTextBoxKeyDown;
                _partTextBox.LostKeyboardFocus -= OnPartTextBoxLostKeyboardFocus;
            }
            _partUpButton?.Click -= OnPartUpButtonClick;
            _partDownButton?.Click -= OnPartDownButtonClick;
            _compactUpButton?.Click -= OnPartUpButtonClick;
            _compactDownButton?.Click -= OnPartDownButtonClick;
            if (_compactPopup?.Child is FrameworkElement oldChild)
            {
                oldChild.GotKeyboardFocus -= OnCompactPopupGotKeyboardFocus;
                oldChild.LostKeyboardFocus -= OnCompactPopupLostKeyboardFocus;
            }
            _compactPopup?.SetCurrentValue(Popup.IsOpenProperty, value: false);
            _compactTargetScreenBounds = null;
            _partTextBox = GetTemplateChild(PART_TextBox) as System.Windows.Controls.TextBox;
            _partUpButton = GetTemplateChild(PART_UpButton) as System.Windows.Controls.Primitives.RepeatButton;
            _partDownButton = GetTemplateChild(PART_DownButton) as System.Windows.Controls.Primitives.RepeatButton;
            _compactPopup = GetTemplateChild(PART_CompactPopup) as Popup;
            if (_compactPopup is { Placement: PlacementMode.Custom, CustomPopupPlacementCallback: null })
            {
                _compactPopup.SetCurrentValue(Popup.CustomPopupPlacementCallbackProperty, new CustomPopupPlacementCallback(GetCompactPopupPlacements));
            }
            _compactUpButton = GetTemplateChild(PART_CompactUpButton) as System.Windows.Controls.Primitives.RepeatButton;
            _compactDownButton = GetTemplateChild(PART_CompactDownButton) as System.Windows.Controls.Primitives.RepeatButton;
            if (_partTextBox is not null)
            {
                _partTextBox.KeyDown += OnPartTextBoxKeyDown;
                _partTextBox.LostKeyboardFocus += OnPartTextBoxLostKeyboardFocus;
            }
            _partUpButton?.Click += OnPartUpButtonClick;
            _partDownButton?.Click += OnPartDownButtonClick;
            _compactUpButton?.Click += OnPartUpButtonClick;
            _compactDownButton?.Click += OnPartDownButtonClick;
            if (_compactPopup?.Child is FrameworkElement child)
            {
                child.GotKeyboardFocus += OnCompactPopupGotKeyboardFocus;
                child.LostKeyboardFocus += OnCompactPopupLostKeyboardFocus;
            }
            UpdateTextFromValue();
            UpdateSpinButtonsEnabled();
            UpdateCompactPopup();
        }

        private static void OnSpinPlacementChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((NumberBox)d).UpdateCompactPopup();
        }

        private CustomPopupPlacement[] GetCompactPopupPlacements(Size popupSize, Size targetSize, Point offset)
        {
            UIElement target = _compactPopup?.PlacementTarget ?? this;
            DpiScale dpi = VisualTreeHelper.GetDpi(target);
            bool rightToLeft = FlowDirection is FlowDirection.RightToLeft;

            // WinUI's compact panel overlaps the trailing edge by 21 DIPs and starts 27 DIPs
            // above the field. WPF passes screen-space bounds to a custom placement callback.
            double overlap = 21 * dpi.DpiScaleX;
            double top = -27 * dpi.DpiScaleY;
            double after = rightToLeft ? overlap - popupSize.Width - targetSize.Width : targetSize.Width - overlap;
            double before = rightToLeft ? -overlap : overlap - popupSize.Width;
            return
            [
                new CustomPopupPlacement(new Point(after, top), PopupPrimaryAxis.Vertical),
                new CustomPopupPlacement(new Point(before, top), PopupPrimaryAxis.Vertical),
            ];
        }

        private void OnCompactLoaded(object sender, RoutedEventArgs e)
        {
            LayoutUpdated -= OnCompactLayoutUpdated;
            LayoutUpdated += OnCompactLayoutUpdated;
            UpdateCompactPopup();
        }

        private void OnCompactUnloaded(object sender, RoutedEventArgs e)
        {
            LayoutUpdated -= OnCompactLayoutUpdated;
            if (_compactOwnerWindow is { } ownerWindow)
            {
                ownerWindow.LocationChanged -= OnCompactOwnerLocationChanged;
                _compactOwnerWindow = null;
            }
            _compactCloseTimer?.Stop();
            _compactTargetScreenBounds = null;
            _compactPopup?.SetCurrentValue(Popup.IsOpenProperty, value: false);
        }

        private void OnCompactPopupGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            UpdateCompactPopup();
        }

        private void OnCompactPopupLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            ScheduleCompactPopupClose();
        }

        private void OnCompactLayoutUpdated(object? sender, EventArgs e)
        {
            RefreshCompactPopupPosition();
        }

        private void OnCompactOwnerLocationChanged(object? sender, EventArgs e)
        {
            RefreshCompactPopupPosition();
        }

        private void RefreshCompactPopupPosition()
        {
            if (_compactPopup is null || SpinButtonPlacementMode is not NumberBoxSpinButtonPlacementMode.Compact ||
                (!_compactPopup.IsOpen && !IsKeyboardFocusWithin && !(_compactPopup.Child?.IsKeyboardFocusWithin ?? false)))
            {
                return;
            }

            UpdateCompactPopup();
            if (_compactPopup is not { IsOpen: true } popup)
            {
                return;
            }

            UIElement target = popup.PlacementTarget ?? this;
            Rect bounds = GetCompactTargetScreenBounds(target);
            if (_compactTargetScreenBounds == bounds)
            {
                return;
            }

            _compactTargetScreenBounds = bounds;
            // WPF does not follow a moving PlacementTarget while a Popup is open. Changing an
            // offset invokes Popup.Reposition; restore it immediately so template offsets remain intact.
            double offset = popup.HorizontalOffset;
            popup.SetCurrentValue(Popup.HorizontalOffsetProperty, offset + 0.01);
            popup.SetCurrentValue(Popup.HorizontalOffsetProperty, offset);
        }

        private static Rect GetCompactTargetScreenBounds(UIElement target)
        {
            return new Rect(target.PointToScreen(default), target.PointToScreen(new Point(target.RenderSize.Width, target.RenderSize.Height)));
        }

        private void UpdateCompactOwnerWindow()
        {
            Window? owner = IsLoaded ? Window.GetWindow(_compactPopup?.PlacementTarget ?? this) : null;
            if (ReferenceEquals(_compactOwnerWindow, owner))
            {
                return;
            }

            if (_compactOwnerWindow is { } oldWindow)
            {
                oldWindow.LocationChanged -= OnCompactOwnerLocationChanged;
            }
            _compactOwnerWindow = owner;
            if (owner is { } targetWindow)
            {
                targetWindow.LocationChanged += OnCompactOwnerLocationChanged;
            }
        }

        private bool IsCompactFieldVisible()
        {
            if (!IsLoaded || !IsVisible || _compactPopup is null)
            {
                return false;
            }

            UIElement target = _compactPopup.PlacementTarget ?? this;
            if (!target.IsVisible || PresentationSource.FromVisual(target) is null)
            {
                return false;
            }

            Rect targetBounds = new(target.RenderSize);
            DependencyObject? ancestor = VisualTreeHelper.GetParent(target);
            while (ancestor is not null)
            {
                if (ancestor is ScrollContentPresenter viewport &&
                    !target.TransformToAncestor(viewport).TransformBounds(targetBounds).IntersectsWith(new Rect(viewport.RenderSize)))
                {
                    return false;
                }
                ancestor = VisualTreeHelper.GetParent(ancestor);
            }

            Window? owner = Window.GetWindow(target);
            return owner is null || GetCompactTargetScreenBounds(target).IntersectsWith(GetCompactTargetScreenBounds(owner));
        }

        private void UpdateCompactPopup()
        {
            if (_compactPopup is null)
            {
                return;
            }
            UpdateCompactOwnerWindow();
            bool open = IsEnabled && SpinButtonPlacementMode is NumberBoxSpinButtonPlacementMode.Compact &&
                IsCompactFieldVisible() &&
                (IsKeyboardFocusWithin || (_compactPopup.Child?.IsKeyboardFocusWithin ?? false));
            if (open)
            {
                _compactCloseTimer?.Stop();
            }
            if (_compactPopup.IsOpen != open)
            {
                _compactPopup.IsOpen = open;
                _compactTargetScreenBounds = open ? GetCompactTargetScreenBounds(_compactPopup.PlacementTarget ?? this) : null;
            }
        }

        private void ScheduleCompactPopupClose()
        {
            if (_compactCloseTimer is null)
            {
                _compactCloseTimer = new DispatcherTimer(DispatcherPriority.Normal, Dispatcher) { Interval = TimeSpan.FromMilliseconds(150) };
                _compactCloseTimer.Tick += (sender, args) =>
                {
                    _compactCloseTimer.Stop();
                    UpdateCompactPopup();
                };
            }
            _compactCloseTimer.Stop();
            _compactCloseTimer.Start();
        }

        private static void OnInputCultureChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            NumberBox box = (NumberBox)d;
            if ((e.Property == AcceptsExpressionProperty || box.AcceptsExpression) &&
                box._lastFormattedText is not null && string.Equals(box.Text, box._lastFormattedText, StringComparison.Ordinal))
            {
                box.UpdateTextFromValue();
            }
        }

        private static object CoerceValueCallback(DependencyObject d, object baseValue)
        {
            // NaN is the cleared state, not out-of-range input, so the bounds do not apply to it.
            // WinUI exempts it from the same coercion: InvalidInputOverwritten only runs for a value
            // that is not NaN (NumberBox.cpp:463), because NaN is how it represents "value not set"
            // (NumberBox.cpp:120). Stepping a cleared box is what has to be guarded instead, and
            // OnUpClick and OnDownClick do that, so a cleared value can no longer strand the field.
            NumberBox box = (NumberBox)d;
            double v = (double)baseValue;
            return double.IsNaN(v) ? v : box.ClampValue(v);
        }

        private static void OnValuePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            // Value is already clamped by CoerceValueCallback; OldValue/NewValue are both committed values.
            NumberBox box = (NumberBox)d;
            box.OnValueChanged((double)e.OldValue, (double)e.NewValue);
            box.UpdateTextFromValue();
            box.UpdateSpinButtonsEnabled();
        }

        private static void OnMinMaxPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            // Re-coerce Value so it stays within the new bounds.
            d.CoerceValue(ValueProperty);
        }

        private static void OnTextPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            NumberBox box = (NumberBox)d;
            if (box._suppressTextSync)
            {
                return;
            }
            if (box._partTextBox is not null && !string.Equals(box._partTextBox.Text, box.Text, StringComparison.Ordinal))
            {
                box._partTextBox.Text = box.Text ?? string.Empty;
            }
        }

        private void OnPartTextBoxKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key is Key.Enter)
            {
                _ = TryParseText();
                e.Handled = true;
            }
            else if (e.Key is Key.Up)
            {
                _ = TryParseText();
                OnUpClick();
                e.Handled = true;
            }
            else if (e.Key is Key.Down)
            {
                _ = TryParseText();
                OnDownClick();
                e.Handled = true;
            }
        }

        private void OnPartTextBoxLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            _ = TryParseText();
        }

        private void OnPartUpButtonClick(object sender, RoutedEventArgs e)
        {
            OnUpClick();
            if (ReferenceEquals(sender, _compactUpButton))
            {
                _ = _partTextBox?.Focus();
            }
        }

        private void OnPartDownButtonClick(object sender, RoutedEventArgs e)
        {
            OnDownClick();
            if (ReferenceEquals(sender, _compactDownButton))
            {
                _ = _partTextBox?.Focus();
            }
        }

        private void UpdateSpinButtonsEnabled()
        {
            // A cleared value cannot be stepped, so the buttons that step it are disabled while it
            // is cleared. WinUI gates its own UpdateSpinButtonEnabled on the same test
            // (NumberBox.cpp:686).
            bool canStep = !double.IsNaN(Value);
            _partUpButton?.SetCurrentValue(IsEnabledProperty, canStep);
            _partDownButton?.SetCurrentValue(IsEnabledProperty, canStep);
            _compactUpButton?.SetCurrentValue(IsEnabledProperty, canStep);
            _compactDownButton?.SetCurrentValue(IsEnabledProperty, canStep);
        }

        private void UpdateTextFromValue()
        {
            // A cleared value has no number to show, so the field goes empty and the placeholder,
            // if the consumer set one, takes over. WinUI's UpdateTextToValue writes an empty string
            // for the same reason (NumberBox.cpp:640).
            string formatted = double.IsNaN(Value) ? string.Empty : Value.ToString(GetInputCulture());
            _lastFormattedText = formatted;
            _suppressTextSync = true;
            try
            {
                SetCurrentValue(TextProperty, formatted);
                if (_partTextBox is not null && !string.Equals(_partTextBox.Text, formatted, StringComparison.Ordinal))
                {
                    _partTextBox.Text = formatted;
                }
            }
            finally
            {
                _suppressTextSync = false;
            }
        }

        private CultureInfo GetInputCulture()
        {
            if (AcceptsExpression &&
                DependencyPropertyHelper.GetValueSource(this, LanguageProperty).BaseValueSource is not BaseValueSource.Default)
            {
                try
                {
                    return Language.GetSpecificCulture();
                }
                catch (InvalidOperationException)
                {
                    // An XML language tag may have no matching .NET culture.
                }
            }

            return CultureInfo.CurrentCulture;
        }

        private double ClampValue(double value)
        {
            // A NaN bound is no bound. Math.Max and Math.Min propagate NaN, so left in place it
            // would have switched clamping off for every value rather than for none.
            double min = double.IsNaN(Minimum) ? double.MinValue : Minimum;
            double max = double.IsNaN(Maximum) ? double.MaxValue : Maximum;
            if (min > max)
            {
                (max, min) = (min, max);
            }
            return Math.Min(Math.Max(value, min), max);
        }

        /// <summary>
        /// Represents the TextBox control associated with this part.
        /// </summary>
        private System.Windows.Controls.TextBox? _partTextBox;

        /// <summary>
        /// Represents the up button part of the control, typically used to increment a value or scroll upward.
        /// </summary>
        /// <remarks>This field is usually assigned by the control template and may be null if the
        /// template does not define an up button part. It is intended for internal use within the control to handle
        /// user interactions related to increasing values or scrolling.</remarks>
        private System.Windows.Controls.Primitives.RepeatButton? _partUpButton;

        /// <summary>
        /// Represents the down button part of the control template, typically used to decrease a value or scroll
        /// downward.
        /// </summary>
        /// <remarks>This field is usually assigned when the control template is applied and may be null
        /// if the template part is not present. It is intended for internal use within custom controls that utilize a
        /// RepeatButton for decrementing actions.</remarks>
        private System.Windows.Controls.Primitives.RepeatButton? _partDownButton;
        private Popup? _compactPopup;
        private System.Windows.Controls.Primitives.RepeatButton? _compactUpButton;
        private System.Windows.Controls.Primitives.RepeatButton? _compactDownButton;
        private DispatcherTimer? _compactCloseTimer;
        private Window? _compactOwnerWindow;
        private Rect? _compactTargetScreenBounds;

        /// <summary>
        /// Indicates whether text synchronization events should be suppressed.
        /// </summary>
        /// <remarks>When set to true, changes to the text will not trigger synchronization logic. This is
        /// typically used to prevent recursive or unwanted updates during programmatic changes.</remarks>
        private bool _suppressTextSync;

        private string? _lastFormattedText;
    }
}
