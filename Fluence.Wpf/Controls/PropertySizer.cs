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

namespace Fluence.Wpf.Controls
{
    /// <summary>
    /// Changes a bounded numeric property using a pointer drag or the keyboard.
    /// </summary>
    /// <remarks>
    /// Bind <see cref="RangeBase.Value"/> to a width, height, or other numeric property.
    /// Each device-independent pixel of pointer travel changes the value by one.
    /// </remarks>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0053", Justification = "Consumers can derive custom WPF controls from this control.")]
    [TemplatePart(Name = PART_Thumb, Type = typeof(Thumb))]
    public class PropertySizer : RangeBase
    {
        private const string PART_Thumb = "PART_Thumb";

        private Thumb? _thumb;
        private double? _dragStartValue;
        private Point _dragScreenOrigin;

        /// <summary>
        /// Identifies the <see cref="Orientation"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(
            nameof(Orientation), typeof(Orientation), typeof(PropertySizer),
            new FrameworkPropertyMetadata(Orientation.Horizontal),
            static value => value is Orientation.Horizontal or Orientation.Vertical);

        /// <summary>
        /// Identifies the <see cref="IsDirectionReversed"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty IsDirectionReversedProperty = DependencyProperty.Register(
            nameof(IsDirectionReversed), typeof(bool), typeof(PropertySizer), new FrameworkPropertyMetadata(defaultValue: false));

        static PropertySizer()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(PropertySizer), new FrameworkPropertyMetadata(typeof(PropertySizer)));
            SmallChangeProperty.OverrideMetadata(typeof(PropertySizer), new FrameworkPropertyMetadata(1.0));
            LargeChangeProperty.OverrideMetadata(typeof(PropertySizer), new FrameworkPropertyMetadata(10.0));
        }

        /// <summary>
        /// Initializes a property sizer.
        /// </summary>
        public PropertySizer()
        {
            Unloaded += OnUnloaded;
        }

        /// <summary>
        /// Gets or sets the axis along which moving the pointer changes the value.
        /// </summary>
        public Orientation Orientation
        {
            get => (Orientation)GetValue(OrientationProperty);
            set => SetValue(OrientationProperty, value);
        }

        /// <summary>
        /// Gets or sets whether input along the sizing axis decreases the value instead of increasing it.
        /// </summary>
        public bool IsDirectionReversed
        {
            get => (bool)GetValue(IsDirectionReversedProperty);
            set => SetValue(IsDirectionReversedProperty, value);
        }

        /// <inheritdoc />
        public override void OnApplyTemplate()
        {
            CancelResize();
            if (_thumb is not null)
            {
                _thumb.DragStarted -= OnDragStarted;
                _thumb.DragDelta -= OnDragDelta;
                _thumb.DragCompleted -= OnDragCompleted;
            }

            base.OnApplyTemplate();
            _thumb = GetTemplateChild(PART_Thumb) as Thumb;
            if (_thumb is not null)
            {
                _thumb.DragStarted += OnDragStarted;
                _thumb.DragDelta += OnDragDelta;
                _thumb.DragCompleted += OnDragCompleted;
            }
        }

        /// <inheritdoc />
        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            base.OnPreviewKeyDown(e);
            if (e.Handled || !IsEnabled)
            {
                return;
            }

            if (e.Key is Key.Escape && _dragStartValue is not null)
            {
                CancelResize();
                e.Handled = true;
                return;
            }

            double change = (Orientation, e.Key) switch
            {
                (Orientation.Horizontal, Key.Left) or (Orientation.Vertical, Key.Up) => -SmallChange,
                (Orientation.Horizontal, Key.Right) or (Orientation.Vertical, Key.Down) => SmallChange,
                (_, Key.PageDown) => -LargeChange,
                (_, Key.PageUp) => LargeChange,
                _ => double.NaN,
            };
            if (!double.IsNaN(change))
            {
                SetBoundValue(Value + (ReversesAxis ? -change : change));
                e.Handled = true;
            }
            else if (e.Key is Key.Home or Key.End)
            {
                SetBoundValue(e.Key is Key.Home ? Minimum : Maximum);
                e.Handled = true;
            }
        }

        /// <inheritdoc />
        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new PropertySizerAutomationPeer(this);
        }

        private bool ReversesAxis =>
            IsDirectionReversed != (Orientation is Orientation.Horizontal && FlowDirection is FlowDirection.RightToLeft);

        private void OnDragStarted(object sender, DragStartedEventArgs e)
        {
            if (!IsEnabled || sender is not Thumb thumb)
            {
                return;
            }

            _ = Focus();
            _dragStartValue = Value;
            if (thumb.IsMouseCaptured && PresentationSource.FromVisual(thumb) is not null)
            {
                _dragScreenOrigin = thumb.PointToScreen(Mouse.GetPosition(thumb));
            }
        }

        private void OnDragDelta(object sender, DragDeltaEventArgs e)
        {
            if (!IsEnabled || _dragStartValue is not double start || sender is not Thumb thumb)
            {
                return;
            }

            Vector movement = new(e.HorizontalChange, e.VerticalChange);
            if (thumb.IsMouseCaptured && PresentationSource.FromVisual(thumb)?.CompositionTarget is { } composition)
            {
                // The thumb often moves as the bound width changes. Screen-space travel
                // remains relative to the same drag origin instead of the moving thumb.
                Point position = thumb.PointToScreen(Mouse.GetPosition(thumb));
                movement = composition.TransformFromDevice.Transform(position - _dragScreenOrigin);
            }

            double change = Orientation is Orientation.Horizontal ? movement.X : movement.Y;
            SetBoundValue(start + (ReversesAxis ? -change : change));
        }

        private void OnDragCompleted(object sender, DragCompletedEventArgs e)
        {
            if (e.Canceled)
            {
                CancelResize();
            }
            else
            {
                _dragStartValue = null;
            }
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            CancelResize();
        }

        private void CancelResize()
        {
            if (_dragStartValue is double start)
            {
                _dragStartValue = null;
                _thumb?.CancelDrag();
                SetBoundValue(start);
            }
        }

        private void SetBoundValue(double value)
        {
            SetCurrentValue(ValueProperty, Math.Max(Minimum, Math.Min(value, Maximum)));
        }

        private sealed class PropertySizerAutomationPeer(PropertySizer owner) : RangeBaseAutomationPeer(owner)
        {
            protected override string GetClassNameCore()
            {
                return nameof(PropertySizer);
            }

            protected override AutomationControlType GetAutomationControlTypeCore()
            {
                return AutomationControlType.Thumb;
            }

            protected override string GetNameCore()
            {
                string name = base.GetNameCore();
                return string.IsNullOrWhiteSpace(name) ? "Size" : name;
            }
        }
    }
}
