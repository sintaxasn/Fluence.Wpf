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
using Fluence.Wpf.Automation;

namespace Fluence.Wpf.Controls
{
    /// <summary>
    /// A slider with two independently adjustable endpoints.
    /// </summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0053", Justification = "Consumers can derive custom WPF controls from this control.")]
    [TemplatePart(Name = PART_Canvas, Type = typeof(Canvas))]
    [TemplatePart(Name = PART_Rail, Type = typeof(System.Windows.Controls.Border))]
    [TemplatePart(Name = PART_Selection, Type = typeof(System.Windows.Controls.Border))]
    [TemplatePart(Name = PART_LowerThumb, Type = typeof(Thumb))]
    [TemplatePart(Name = PART_UpperThumb, Type = typeof(Thumb))]
    public class RangeSelector : Control
    {
        private const string PART_Canvas = "PART_Canvas";
        private const string PART_Rail = "PART_Rail";
        private const string PART_Selection = "PART_Selection";
        private const string PART_LowerThumb = "PART_LowerThumb";
        private const string PART_UpperThumb = "PART_UpperThumb";
        private const double RailThickness = 4.0;

        private Canvas? _canvas;
        private System.Windows.Controls.Border? _rail;
        private System.Windows.Controls.Border? _selection;
        private bool _adjustingEndpoint;

        /// <summary>
        /// Identifies the <see cref="Minimum"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty MinimumProperty =
            DependencyProperty.Register(
                nameof(Minimum), typeof(double), typeof(RangeSelector),
                new FrameworkPropertyMetadata(0.0, OnRangeChanged), ValidateFinite);

        /// <summary>
        /// Identifies the <see cref="Maximum"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty MaximumProperty =
            DependencyProperty.Register(
                nameof(Maximum), typeof(double), typeof(RangeSelector),
                new FrameworkPropertyMetadata(100.0, OnRangeChanged, CoerceMaximum), ValidateFinite);

        /// <summary>
        /// Identifies the <see cref="LowerValue"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty LowerValueProperty =
            DependencyProperty.Register(
                nameof(LowerValue), typeof(double), typeof(RangeSelector),
                new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnEndpointChanged, CoerceLower), ValidateFinite);

        /// <summary>
        /// Identifies the <see cref="UpperValue"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty UpperValueProperty =
            DependencyProperty.Register(
                nameof(UpperValue), typeof(double), typeof(RangeSelector),
                new FrameworkPropertyMetadata(100.0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnEndpointChanged, CoerceUpper), ValidateFinite);

        /// <summary>
        /// Identifies the <see cref="Orientation"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty OrientationProperty =
            DependencyProperty.Register(
                nameof(Orientation), typeof(Orientation), typeof(RangeSelector),
                new FrameworkPropertyMetadata(Orientation.Horizontal, OnOrientationChanged), IsOrientation);

        /// <summary>
        /// Identifies the <see cref="StepFrequency"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty StepFrequencyProperty =
            DependencyProperty.Register(
                nameof(StepFrequency), typeof(double), typeof(RangeSelector),
                new FrameworkPropertyMetadata(1.0), IsPositiveStep);

        static RangeSelector()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(RangeSelector), new FrameworkPropertyMetadata(typeof(RangeSelector)));
            FocusableProperty.OverrideMetadata(typeof(RangeSelector), new FrameworkPropertyMetadata(defaultValue: false));
        }

        /// <summary>
        /// Gets or sets the inclusive minimum. The maximum cannot be lower than this value.
        /// </summary>
        public double Minimum
        {
            get => (double)GetValue(MinimumProperty);
            set => SetValue(MinimumProperty, value);
        }

        /// <summary>
        /// Gets or sets the inclusive maximum.
        /// </summary>
        public double Maximum
        {
            get => (double)GetValue(MaximumProperty);
            set => SetValue(MaximumProperty, value);
        }

        /// <summary>
        /// Gets or sets the selected interval's lower endpoint. The value is clamped between the minimum and upper endpoint.
        /// </summary>
        public double LowerValue
        {
            get => (double)GetValue(LowerValueProperty);
            set => SetValue(LowerValueProperty, value);
        }

        /// <summary>
        /// Gets or sets the selected interval's upper endpoint. The value is clamped between the lower endpoint and maximum.
        /// </summary>
        public double UpperValue
        {
            get => (double)GetValue(UpperValueProperty);
            set => SetValue(UpperValueProperty, value);
        }

        /// <summary>
        /// Gets or sets the direction of the range selector. Vertical values increase from bottom to top.
        /// </summary>
        public Orientation Orientation
        {
            get => (Orientation)GetValue(OrientationProperty);
            set => SetValue(OrientationProperty, value);
        }

        /// <summary>
        /// Gets or sets the positive interval between user-selectable values. Assigning endpoint properties does not snap them.
        /// </summary>
        public double StepFrequency
        {
            get => (double)GetValue(StepFrequencyProperty);
            set => SetValue(StepFrequencyProperty, value);
        }

        internal Thumb? LowerThumb { get; private set; }

        internal Thumb? UpperThumb { get; private set; }

        /// <inheritdoc />
        public override void OnApplyTemplate()
        {
            if (_canvas is not null)
            {
                _canvas.SizeChanged -= OnPartSizeChanged;
                _canvas.MouseLeftButtonDown -= OnTrackMouseLeftButtonDown;
            }

            WireThumb(LowerThumb, attach: false);
            WireThumb(UpperThumb, attach: false);

            base.OnApplyTemplate();

            _canvas = GetTemplateChild(PART_Canvas) as Canvas;
            _rail = GetTemplateChild(PART_Rail) as System.Windows.Controls.Border;
            _selection = GetTemplateChild(PART_Selection) as System.Windows.Controls.Border;
            LowerThumb = GetTemplateChild(PART_LowerThumb) as Thumb;
            UpperThumb = GetTemplateChild(PART_UpperThumb) as Thumb;

            if (_canvas is not null)
            {
                _canvas.SizeChanged += OnPartSizeChanged;
                _canvas.MouseLeftButtonDown += OnTrackMouseLeftButtonDown;
            }

            WireThumb(LowerThumb, attach: true);
            WireThumb(UpperThumb, attach: true);
            UpdateTrack();
            if (UIElementAutomationPeer.FromElement(this) is RangeSelectorAutomationPeer peer)
            {
                peer.InvalidatePeer();
            }
        }

        /// <inheritdoc />
        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new RangeSelectorAutomationPeer(this);
        }

        internal void SetEndpointFromAutomation(bool lower, double value)
        {
            SetEndpoint(lower, value);
        }

        private static bool ValidateFinite(object value)
        {
            return IsFinite((double)value);
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        private static double Clamp(double value, double minimum, double maximum)
        {
            return Math.Min(Math.Max(value, minimum), maximum);
        }

        private static bool IsPositiveStep(object value)
        {
            return IsFinite((double)value) && (double)value > 0;
        }

        private static bool IsOrientation(object value)
        {
            return (Orientation)value is Orientation.Horizontal or Orientation.Vertical;
        }

        private static object CoerceMaximum(DependencyObject sender, object value)
        {
            return Math.Max(((RangeSelector)sender).Minimum, (double)value);
        }

        private static object CoerceLower(DependencyObject sender, object value)
        {
            RangeSelector selector = (RangeSelector)sender;
            return Clamp((double)value, selector.Minimum, selector.ClampToBounds(selector.UpperValue));
        }

        private static object CoerceUpper(DependencyObject sender, object value)
        {
            RangeSelector selector = (RangeSelector)sender;
            return Clamp((double)value, selector.ClampToBounds(selector.LowerValue), selector.Maximum);
        }

        private double ClampToBounds(double value)
        {
            // A minimum update reaches coercion before a previously effective maximum is also updated.
            return Clamp(value, Minimum, Math.Max(Minimum, Maximum));
        }

        private static void OnRangeChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
        {
            RangeSelector selector = (RangeSelector)sender;
            if (e.Property == MinimumProperty)
            {
                selector.CoerceValue(MaximumProperty);
            }

            selector.CoerceValue(LowerValueProperty);
            selector.CoerceValue(UpperValueProperty);
            selector.UpdateTrack();
        }

        private static void OnEndpointChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
        {
            RangeSelector selector = (RangeSelector)sender;
            bool lower = e.Property == LowerValueProperty;
            if (!selector._adjustingEndpoint)
            {
                selector._adjustingEndpoint = true;
                try
                {
                    selector.CoerceValue(lower ? UpperValueProperty : LowerValueProperty);
                }
                finally
                {
                    selector._adjustingEndpoint = false;
                }
            }

            selector.UpdateTrack();
            if (UIElementAutomationPeer.FromElement(selector) is RangeSelectorAutomationPeer peer)
            {
                peer.OnEndpointChanged(lower, (double)e.OldValue, (double)e.NewValue);
            }
        }

        private static void OnOrientationChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
        {
            ((RangeSelector)sender).UpdateTrack();
        }

        private void WireThumb(Thumb? thumb, bool attach)
        {
            if (thumb is null)
            {
                return;
            }

            if (attach)
            {
                thumb.DragDelta += OnThumbDragDelta;
                thumb.PreviewKeyDown += OnThumbKeyDown;
                thumb.GotKeyboardFocus += OnThumbGotKeyboardFocus;
                thumb.SizeChanged += OnPartSizeChanged;
            }
            else
            {
                thumb.DragDelta -= OnThumbDragDelta;
                thumb.PreviewKeyDown -= OnThumbKeyDown;
                thumb.GotKeyboardFocus -= OnThumbGotKeyboardFocus;
                thumb.SizeChanged -= OnPartSizeChanged;
            }

            // Consumer templates may retain a plain Thumb. Route its focus event to
            // the endpoint peer even though that Thumb creates its own WPF peer.
            if (thumb is not RangeSelectorThumb
                && (attach ? UIElementAutomationPeer.CreatePeerForElement(this) : UIElementAutomationPeer.FromElement(this)) is RangeSelectorAutomationPeer rangePeer)
            {
                AutomationPeer? thumbPeer = attach
                    ? UIElementAutomationPeer.CreatePeerForElement(thumb)
                    : UIElementAutomationPeer.FromElement(thumb);
                if (thumbPeer is not null)
                {
                    AutomationPeer endpointPeer = rangePeer.GetEndpointPeer(thumb, ReferenceEquals(thumb, LowerThumb));
                    if (attach || ReferenceEquals(thumbPeer.EventsSource, endpointPeer))
                    {
                        thumbPeer.EventsSource = attach ? endpointPeer : null;
                    }
                }
            }
        }

        private void OnPartSizeChanged(object sender, SizeChangedEventArgs e)
        {
            UpdateTrack();
        }

        private void OnThumbGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            if (LowerThumb is not null && UpperThumb is not null)
            {
                bool lower = ReferenceEquals(sender, LowerThumb);
                Panel.SetZIndex(LowerThumb, lower ? 1 : 0);
                Panel.SetZIndex(UpperThumb, lower ? 0 : 1);
            }
        }

        private void OnThumbDragDelta(object sender, DragDeltaEventArgs e)
        {
            if (_canvas is null || sender is not Thumb thumb || !IsEnabled)
            {
                return;
            }

            Point center = thumb.TranslatePoint(new Point(thumb.ActualWidth / 2.0, thumb.ActualHeight / 2.0), _canvas);
            double position = IsHorizontal ? center.X + e.HorizontalChange : center.Y + e.VerticalChange;
            SetEndpoint(ReferenceEquals(thumb, LowerThumb), Snap(ValueAt(position)));
            e.Handled = true;
        }

        private void OnTrackMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (_canvas is null || !IsEnabled || e.Source is Thumb)
            {
                return;
            }

            Point point = e.GetPosition(_canvas);
            double value = ValueAt(IsHorizontal ? point.X : point.Y);
            double fraction = Normalize(value);
            double lowerFraction = Normalize(LowerValue);
            double upperFraction = Normalize(UpperValue);
            bool lower = fraction < lowerFraction ||
                fraction - lowerFraction < upperFraction - fraction;
            _ = (lower ? LowerThumb : UpperThumb)?.Focus();
            SetEndpoint(lower, Snap(value));
            e.Handled = true;
        }

        private void OnThumbKeyDown(object sender, KeyEventArgs e)
        {
            bool lower = ReferenceEquals(sender, LowerThumb);
            bool rtl = FlowDirection is FlowDirection.RightToLeft;
            double current = lower ? LowerValue : UpperValue;
            double value = (e.Key, IsHorizontal) switch
            {
                (Key.Left, true) => current + (rtl ? StepFrequency : -StepFrequency),
                (Key.Right, true) => current + (rtl ? -StepFrequency : StepFrequency),
                (Key.Up, _) => current + StepFrequency,
                (Key.Down, _) => current - StepFrequency,
                (Key.PageUp, _) => current + (StepFrequency * 10.0),
                (Key.PageDown, _) => current - (StepFrequency * 10.0),
                (Key.Home, _) => Minimum,
                (Key.End, _) => Maximum,
                _ => double.NaN,
            };
            if (!double.IsNaN(value) && IsEnabled)
            {
                SetEndpoint(lower, Snap(ClampToBounds(value)));
                e.Handled = true;
            }
        }

        private void SetEndpoint(bool lower, double value)
        {
            bool wasAdjusting = _adjustingEndpoint;
            _adjustingEndpoint = true;
            try
            {
                // A two-way binding can publish the proposed value before target coercion.
                // Clamp first so the model receives the same endpoint the control displays.
                if (lower)
                {
                    SetCurrentValue(LowerValueProperty, CoerceLower(this, value));
                }
                else
                {
                    SetCurrentValue(UpperValueProperty, CoerceUpper(this, value));
                }
            }
            finally
            {
                _adjustingEndpoint = wasAdjusting;
            }
        }

        private double Snap(double value)
        {
            if (value <= Minimum || value >= Maximum)
            {
                return value;
            }

            double steps = (value - Minimum) / StepFrequency;
            double snapped = Minimum + (Math.Round(steps, MidpointRounding.AwayFromZero) * StepFrequency);
            return IsFinite(snapped) ? ClampToBounds(snapped) : value;
        }

        private bool IsHorizontal => Orientation is Orientation.Horizontal;

        private (double Leading, double Travel) GetAxis()
        {
            if (_canvas is null)
            {
                return (0.0, 0.0);
            }

            double length = IsHorizontal ? _canvas.ActualWidth : _canvas.ActualHeight;
            double lowerSize = (IsHorizontal ? LowerThumb?.ActualWidth : LowerThumb?.ActualHeight).GetValueOrDefault();
            double upperSize = (IsHorizontal ? UpperThumb?.ActualWidth : UpperThumb?.ActualHeight).GetValueOrDefault();
            double travel = Math.Max(0.0, length - Math.Max(lowerSize, upperSize));
            return ((length - travel) / 2.0, travel);
        }

        private double Normalize(double value)
        {
            double span = Maximum - Minimum;
            return span switch
            {
                0.0 => 0.0,
                double.PositiveInfinity => ((value / 2.0) - (Minimum / 2.0)) / ((Maximum / 2.0) - (Minimum / 2.0)),
                _ => (value - Minimum) / span,
            };
        }

        private double ValueAt(double position)
        {
            (double leading, double travel) = GetAxis();
            if (travel <= 0.0 || !IsFinite(position))
            {
                return Minimum;
            }

            double fraction = Clamp((position - leading) / travel, 0.0, 1.0);
            if (!IsHorizontal)
            {
                fraction = 1.0 - fraction;
            }

            return ClampToBounds((Minimum * (1.0 - fraction)) + (Maximum * fraction));
        }

        private void UpdateTrack()
        {
            if (_canvas is null)
            {
                return;
            }

            (double leading, double travel) = GetAxis();
            double lower = Normalize(LowerValue);
            double upper = Normalize(UpperValue);
            double lowerPosition = leading + ((IsHorizontal ? lower : 1.0 - lower) * travel);
            double upperPosition = leading + ((IsHorizontal ? upper : 1.0 - upper) * travel);
            double cross = (IsHorizontal ? _canvas.ActualHeight : _canvas.ActualWidth) / 2.0;

            PlaceRail(_rail, leading, travel, cross);
            PlaceRail(_selection, Math.Min(lowerPosition, upperPosition), Math.Abs(upperPosition - lowerPosition), cross);
            PlaceThumb(LowerThumb, lowerPosition, cross);
            PlaceThumb(UpperThumb, upperPosition, cross);
        }

        private void PlaceRail(System.Windows.Controls.Border? rail, double position, double length, double cross)
        {
            if (rail is null)
            {
                return;
            }

            rail.SetCurrentValue(WidthProperty, IsHorizontal ? length : RailThickness);
            rail.SetCurrentValue(HeightProperty, IsHorizontal ? RailThickness : length);
            Canvas.SetLeft(rail, IsHorizontal ? position : cross - (RailThickness / 2.0));
            Canvas.SetTop(rail, IsHorizontal ? cross - (RailThickness / 2.0) : position);
        }

        private void PlaceThumb(Thumb? thumb, double position, double cross)
        {
            if (thumb is not null)
            {
                Canvas.SetLeft(thumb, (IsHorizontal ? position : cross) - (thumb.ActualWidth / 2.0));
                Canvas.SetTop(thumb, (IsHorizontal ? cross : position) - (thumb.ActualHeight / 2.0));
            }
        }
    }

}
