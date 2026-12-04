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
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Fluence.Wpf.Automation;

namespace Fluence.Wpf.Controls
{
    /// <summary>
    /// A Fluent Design star-based rating control.
    /// Renders up to <see cref="MaxRating"/> star glyphs using Segoe Fluent Icons
    /// (U+E734 StarEmpty / U+E735 StarFilled).
    /// Authority: WinUI 3 RatingControl_themeresources.xaml + RatingControl.xaml.
    /// </summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0053", Justification = "Consumers can derive custom WPF controls from this control.")]
    [TemplatePart(Name = PART_StarsPanel, Type = typeof(System.Windows.Controls.StackPanel))]
    [TemplatePart(Name = PART_Caption, Type = typeof(System.Windows.Controls.TextBlock))]
    public class RatingControl : Control
    {
        // Template part names.
        private const string PART_StarsPanel = "PART_StarsPanel";
        private const string PART_Caption = "PART_Caption";

        private const string EmptyStarGlyph = "\uE734";
        private const string FilledStarGlyph = "\uE735";
        private const string EmptyStarBrush = "RatingControlUnselectedForeground";
        private const string UnsetPreviewBrush = "RatingControlPointerOverUnselectedForeground";
        private const string SelectedStarBrush = "SystemControlHighlightAccentBrush";
        private const string DisabledStarBrush = "TextFillColorDisabledBrush";
        private const double StarSize = 16;
        private const double StarSpacing = 8;
        private const double StarRowHeight = 32;

        private static readonly FontFamily StarFont = new("Segoe Fluent Icons, Segoe MDL2 Assets, Segoe UI Symbol");

        private readonly List<(System.Windows.Controls.TextBlock Glyph, RectangleGeometry Clip)> _filledStars = [];
        private System.Windows.Controls.StackPanel? _starsPanel;
        private System.Windows.Controls.TextBlock? _captionText;
        private int _pointerRating = -1;
        private bool _isPointerPressed;

        /// <summary>
        /// Initializes static members of the RatingControl class and overrides the default style key to associate the
        /// control with its style.
        /// </summary>
        /// <remarks>This static constructor ensures that the RatingControl uses the correct default style
        /// as defined in the application's resources. This is necessary for custom controls to apply their visual
        /// appearance properly.</remarks>
        static RatingControl()
        {
            DefaultStyleKeyProperty.OverrideMetadata(
                typeof(RatingControl),
                new FrameworkPropertyMetadata(typeof(RatingControl)));
            FocusableProperty.OverrideMetadata(typeof(RatingControl), new FrameworkPropertyMetadata(defaultValue: true));
            IsTabStopProperty.OverrideMetadata(typeof(RatingControl), new FrameworkPropertyMetadata(defaultValue: true));
        }

        /// <summary>
        /// Identifies the <see cref="Value"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty ValueProperty =
            DependencyProperty.Register(
                nameof(Value),
                typeof(double),
                typeof(RatingControl),
                new FrameworkPropertyMetadata(
                    0.0,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                    OnValueChanged,
                    CoerceValue));

        /// <summary>
        /// Gets or sets the current rating value (0 to <see cref="MaxRating"/>).
        /// </summary>
        public double Value
        {
            get => (double)GetValue(ValueProperty);
            set => SetValue(ValueProperty, value);
        }

        /// <summary>
        /// Identifies the <see cref="MaxRating"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty MaxRatingProperty =
            DependencyProperty.Register(
                nameof(MaxRating),
                typeof(int),
                typeof(RatingControl),
                new FrameworkPropertyMetadata(5, OnMaxRatingChanged));

        /// <summary>
        /// Gets or sets the maximum number of stars displayed. Default is 5.
        /// </summary>
        public int MaxRating
        {
            get => (int)GetValue(MaxRatingProperty);
            set => SetValue(MaxRatingProperty, value);
        }

        /// <summary>
        /// Identifies the <see cref="IsReadOnly"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty IsReadOnlyProperty =
            DependencyProperty.Register(
                nameof(IsReadOnly),
                typeof(bool),
                typeof(RatingControl),
                new FrameworkPropertyMetadata(defaultValue: false, OnIsReadOnlyChanged));

        /// <summary>
        /// Gets or sets whether the user can change the rating.
        /// When <see langword="true"/>, the control is display-only.
        /// </summary>
        public bool IsReadOnly
        {
            get => (bool)GetValue(IsReadOnlyProperty);
            set => SetValue(IsReadOnlyProperty, value);
        }

        /// <summary>
        /// Identifies the <see cref="Caption"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty CaptionProperty =
            DependencyProperty.Register(
                nameof(Caption),
                typeof(string),
                typeof(RatingControl),
                new FrameworkPropertyMetadata(string.Empty, OnCaptionChanged));

        /// <summary>
        /// Gets or sets the optional caption text shown after the stars.
        /// </summary>
        public string Caption
        {
            get => (string)GetValue(CaptionProperty);
            set => SetValue(CaptionProperty, value);
        }

        /// <inheritdoc />
        public override void OnApplyTemplate()
        {
            if (_starsPanel is not null)
            {
                _starsPanel.MouseEnter -= OnStarsPointerMoved;
                _starsPanel.MouseMove -= OnStarsPointerMoved;
                _starsPanel.MouseLeave -= OnStarsPointerLeft;
                _starsPanel.MouseLeftButtonDown -= OnStarsPointerPressed;
                _starsPanel.MouseLeftButtonUp -= OnStarsPointerReleased;
                _starsPanel.LostMouseCapture -= OnStarsLostCapture;
                CancelPointerInteraction();
            }

            base.OnApplyTemplate();
            _starsPanel = GetTemplateChild(PART_StarsPanel) as System.Windows.Controls.StackPanel;
            _captionText = GetTemplateChild(PART_Caption) as System.Windows.Controls.TextBlock;
            if (_starsPanel is not null)
            {
                if (_starsPanel.Background is null)
                {
                    _starsPanel.SetCurrentValue(Panel.BackgroundProperty, Brushes.Transparent);
                }

                _starsPanel.MouseEnter += OnStarsPointerMoved;
                _starsPanel.MouseMove += OnStarsPointerMoved;
                _starsPanel.MouseLeave += OnStarsPointerLeft;
                _starsPanel.MouseLeftButtonDown += OnStarsPointerPressed;
                _starsPanel.MouseLeftButtonUp += OnStarsPointerReleased;
                _starsPanel.LostMouseCapture += OnStarsLostCapture;
            }

            IsEnabledChanged -= OnIsEnabledChanged;
            IsEnabledChanged += OnIsEnabledChanged;
            BuildAndRefreshStars();
            UpdateCaption();
        }

        /// <inheritdoc />
        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new RatingControlAutomationPeer(this);
        }

        /// <inheritdoc />
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Handled || IsReadOnly || !IsEnabled)
            {
                return;
            }

            const double step = 1d;
            if (e.Key is Key.Right or Key.Up)
            {
                SetCurrentValue(ValueProperty, Math.Min(MaxRating, Value + step));
                e.Handled = true;
            }
            else if (e.Key is Key.Left or Key.Down)
            {
                SetCurrentValue(ValueProperty, Math.Max(0d, Value - step));
                e.Handled = true;
            }
            else if (e.Key is Key.Home)
            {
                SetCurrentValue(ValueProperty, 0d);
                e.Handled = true;
            }
            else if (e.Key is Key.End)
            {
                SetCurrentValue(ValueProperty, (double)MaxRating);
                e.Handled = true;
            }
        }

        private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            RatingControl ctrl = (RatingControl)d;
            ctrl.RefreshStars();
            if (UIElementAutomationPeer.FromElement(ctrl) is RatingControlAutomationPeer peer)
            {
                peer.RaiseValueChanged((double)e.OldValue, (double)e.NewValue);
            }
        }

        private static object CoerceValue(DependencyObject d, object baseValue)
        {
            double v = (double)baseValue;
            return v > 0 ? Math.Min(v, ((RatingControl)d).MaxRating) : 0;
        }

        private static void OnMaxRatingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            // Re-coerce Value in case it now exceeds the new MaxRating.
            RatingControl ctrl = (RatingControl)d;
            ctrl.CoerceValue(ValueProperty);
            ctrl.BuildAndRefreshStars();
        }

        private static void OnIsReadOnlyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((RatingControl)d).OnInteractionAvailabilityChanged();
        }

        private static void OnCaptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((RatingControl)d).UpdateCaption();
        }

        private void OnIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            OnInteractionAvailabilityChanged();
        }

        private void OnInteractionAvailabilityChanged()
        {
            if (!CanEdit)
            {
                CancelPointerInteraction();
            }

            RefreshStars();
        }

        private bool CanEdit => IsEnabled && !IsReadOnly;

        private void BuildAndRefreshStars()
        {
            _filledStars.Clear();
            if (_starsPanel is null)
            {
                return;
            }

            CancelPointerInteraction();
            _starsPanel.Children.Clear();
            int count = Math.Max(1, MaxRating);
            for (int index = 0; index < count; index++)
            {
                System.Windows.Controls.TextBlock outline = CreateGlyph(EmptyStarGlyph);
                outline.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, EmptyStarBrush);
                System.Windows.Controls.TextBlock fill = CreateGlyph(FilledStarGlyph);
                RectangleGeometry clip = new();
                System.Windows.Controls.Border foreground = new() { Child = fill, Clip = clip };
                Grid star = new()
                {
                    Width = StarSize,
                    Height = StarRowHeight,
                    Margin = index < count - 1 ? new Thickness(0, 0, StarSpacing, 0) : default,
                    IsHitTestVisible = false,
                    Children = { outline, foreground },
                };
                _filledStars.Add((fill, clip));
                _ = _starsPanel.Children.Add(star);
            }

            RefreshStars();
        }

        private static System.Windows.Controls.TextBlock CreateGlyph(string glyph)
        {
            return new System.Windows.Controls.TextBlock
            {
                FontFamily = StarFont,
                FontSize = StarSize,
                VerticalAlignment = VerticalAlignment.Center,
                Text = glyph,
            };
        }

        private void OnStarsPointerMoved(object sender, MouseEventArgs e)
        {
            if (_starsPanel is not null && CanEdit)
            {
                UpdatePointerPreview(e.GetPosition(_starsPanel));
            }
        }

        private void OnStarsPointerLeft(object sender, MouseEventArgs e)
        {
            if (!_isPointerPressed)
            {
                ResetPointerPreview();
            }
        }

        private void OnStarsPointerPressed(object sender, MouseButtonEventArgs e)
        {
            if (_starsPanel is not null && CanEdit && _starsPanel.CaptureMouse())
            {
                _ = Focus();
                _isPointerPressed = true;
                UpdatePointerPreview(e.GetPosition(_starsPanel));
                e.Handled = true;
            }
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Major Code Smell", "S1244", Justification = "Only clicking the exact current rating clears it. A nearby fractional rating selects the clicked value.")]
        private void OnStarsPointerReleased(object sender, MouseButtonEventArgs e)
        {
            if (_starsPanel is null || !_isPointerPressed)
            {
                return;
            }

            Point position = e.GetPosition(_starsPanel);
            int rating = GetPointerRating(position.X);
            _isPointerPressed = false;
            _starsPanel.ReleaseMouseCapture();
            if (CanEdit)
            {
                UpdatePointerPreview(position);
                SetCurrentValue(ValueProperty, Value == rating ? 0d : rating);
            }

            e.Handled = true;
        }

        private void OnStarsLostCapture(object sender, MouseEventArgs e)
        {
            _isPointerPressed = false;
            ResetPointerPreview();
        }

        private void CancelPointerInteraction()
        {
            _isPointerPressed = false;
            if (_starsPanel?.IsMouseCaptured is true)
            {
                _starsPanel.ReleaseMouseCapture();
            }

            ResetPointerPreview();
        }

        internal void UpdatePointerPreview(Point position)
        {
            if (!CanEdit || _starsPanel is null || !new Rect(_starsPanel.RenderSize).Contains(position))
            {
                ResetPointerPreview();
                return;
            }

            int rating = GetPointerRating(position.X);
            if (_pointerRating != rating)
            {
                _pointerRating = rating;
                RefreshStars();
            }
        }

        internal void ResetPointerPreview()
        {
            if (_pointerRating >= 0)
            {
                _pointerRating = -1;
                RefreshStars();
            }
        }

        private int GetPointerRating(double x)
        {
            int count = Math.Max(1, MaxRating);
            double width = (count * StarSize) + ((count - 1) * StarSpacing);
            return (int)Math.Ceiling(Math.Max(0, Math.Min(1, x / width)) * count);
        }

        private void RefreshStars()
        {
            // WinUI 3 changes the entire filled layer together, with no timed transitions.
            bool previewing = CanEdit && _pointerRating >= 0;
            double displayedValue = previewing ? _pointerRating : Value;
            string foregroundKey = !IsEnabled ? DisabledStarBrush
                : previewing && Value <= 0 ? UnsetPreviewBrush : SelectedStarBrush;
            for (int index = 0; index < _filledStars.Count; index++)
            {
                (System.Windows.Controls.TextBlock glyph, RectangleGeometry clip) = _filledStars[index];
                double fraction = Math.Max(0, Math.Min(1, displayedValue - index));
                clip.Rect = new Rect(0, 0, fraction * StarSize, StarRowHeight);
                glyph.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, foregroundKey);
            }
        }

        private void UpdateCaption()
        {
            if (_captionText is null)
            {
                return;
            }
            string text = Caption ?? string.Empty;
            _captionText.Text = text;
            _captionText.Visibility = string.IsNullOrWhiteSpace(text) ? Visibility.Collapsed : Visibility.Visible;
        }

    }
}
