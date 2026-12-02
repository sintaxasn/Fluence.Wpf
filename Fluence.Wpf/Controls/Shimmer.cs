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
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Fluence.Wpf.Helpers;

namespace Fluence.Wpf.Controls
{
    /// <summary>
    /// Shows a shaped loading placeholder with an optional moving sheen. In the stock
    /// template, content and placeholder fade in place as loading changes. The first render
    /// and reduced-motion or High Contrast states switch immediately.
    /// </summary>
    /// <remarks>
    /// Custom templates can wrap <c language="xaml">PART_Content</c> in a <c language="xaml">PART_ContentGate</c> Grid
    /// that disables input while <see cref="IsActive"/> is true to opt into the crossfade.
    /// Without that gate, loading changes switch immediately so content cannot receive input.
    /// </remarks>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0053", Justification = "Consumers can derive custom WPF controls from this control.")]
    [TemplatePart(Name = PART_Content, Type = typeof(ContentPresenter))]
    [TemplatePart(Name = PART_ContentGate, Type = typeof(Grid))]
    [TemplatePart(Name = PART_Placeholder, Type = typeof(System.Windows.Controls.Border))]
    [TemplatePart(Name = PART_Highlight, Type = typeof(TranslateTransform))]
    [TemplatePart(Name = PART_Sheen, Type = typeof(System.Windows.Controls.Border))]
    public class Shimmer : ContentControl
    {
        private const string PART_Content = "PART_Content";
        private const string PART_ContentGate = "PART_ContentGate";
        private const string PART_Placeholder = "PART_Placeholder";
        private const string PART_Highlight = "PART_Highlight";
        private const string PART_Sheen = "PART_Sheen";
        private static readonly TimeSpan DefaultDuration = TimeSpan.FromSeconds(1.6);
        private static readonly TimeSpan LoadingFadeDuration = TimeSpan.FromMilliseconds(100);
        private static readonly TimeSpan ContentRevealDuration = TimeSpan.FromMilliseconds(167);
        private ContentPresenter? _content;
        private Grid? _contentGate;
        private System.Windows.Controls.Border? _placeholder;
        private System.Windows.Controls.Border? _sheen;
        private TranslateTransform? _highlight;
        private bool _animating;
        private bool _transitionActive;
        private bool _listening;
        private int _transitionVersion;

        static Shimmer()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(Shimmer), new FrameworkPropertyMetadata(typeof(Shimmer)));
            FocusableProperty.OverrideMetadata(typeof(Shimmer), new FrameworkPropertyMetadata(defaultValue: false));
            IsTabStopProperty.OverrideMetadata(typeof(Shimmer), new FrameworkPropertyMetadata(defaultValue: false));
        }

        /// <summary>
        /// Initializes a loading placeholder.
        /// </summary>
        public Shimmer()
        {
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
            IsVisibleChanged += (_, _) => ReevaluateVisuals();
        }

        /// <summary>
        /// Identifies the <see cref="IsActive"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty IsActiveProperty =
            DependencyProperty.Register(nameof(IsActive), typeof(bool), typeof(Shimmer),
                new FrameworkPropertyMetadata(defaultValue: true, static (owner, _) => ((Shimmer)owner).OnLoadingStateChanged()));

        /// <summary>
        /// Gets or sets whether the loading placeholder is shown instead of the content.
        /// Content becomes inert as soon as loading starts. The stock template crossfades
        /// content and placeholder after load unless motion is disabled or High Contrast is active.
        /// </summary>
        public bool IsActive
        {
            get => (bool)GetValue(IsActiveProperty);
            set => SetValue(IsActiveProperty, value);
        }

        /// <summary>
        /// Identifies the <see cref="CornerRadius"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty CornerRadiusProperty =
            DependencyProperty.Register(nameof(CornerRadius), typeof(CornerRadius), typeof(Shimmer),
                new FrameworkPropertyMetadata(new CornerRadius(4), propertyChangedCallback: null, coerceValueCallback: CoerceCornerRadius));

        /// <summary>
        /// Gets or sets the corner radius of the placeholder and its highlight.
        /// </summary>
        public CornerRadius CornerRadius
        {
            get => (CornerRadius)GetValue(CornerRadiusProperty);
            set => SetValue(CornerRadiusProperty, value);
        }

        /// <summary>
        /// Identifies the <see cref="ShimmerDuration"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty ShimmerDurationProperty =
            DependencyProperty.Register(nameof(ShimmerDuration), typeof(TimeSpan), typeof(Shimmer),
                new FrameworkPropertyMetadata(DefaultDuration, OnAnimationSettingChanged, CoerceDuration));

        /// <summary>
        /// Gets or sets one full sheen cycle, including the quiet interval after the sweep.
        /// </summary>
        public TimeSpan ShimmerDuration
        {
            get => (TimeSpan)GetValue(ShimmerDurationProperty);
            set => SetValue(ShimmerDurationProperty, value);
        }

        /// <summary>
        /// Identifies the <see cref="ShimmerWidth"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty ShimmerWidthProperty =
            DependencyProperty.Register(nameof(ShimmerWidth), typeof(double), typeof(Shimmer),
                new FrameworkPropertyMetadata(80.0, OnAnimationSettingChanged, CoerceWidth));

        /// <summary>
        /// Gets or sets the maximum width of the moving highlight, in device-independent pixels.
        /// </summary>
        public double ShimmerWidth
        {
            get => (double)GetValue(ShimmerWidthProperty);
            set => SetValue(ShimmerWidthProperty, value);
        }

        /// <summary>
        /// Identifies the <see cref="ShimmerOpacity"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty ShimmerOpacityProperty =
            DependencyProperty.Register(nameof(ShimmerOpacity), typeof(double), typeof(Shimmer),
                new FrameworkPropertyMetadata(0.6, propertyChangedCallback: null, coerceValueCallback: CoerceOpacity));

        /// <summary>
        /// Gets or sets the opacity of the moving highlight, from zero to one.
        /// </summary>
        public double ShimmerOpacity
        {
            get => (double)GetValue(ShimmerOpacityProperty);
            set => SetValue(ShimmerOpacityProperty, value);
        }

        /// <inheritdoc />
        public override void OnApplyTemplate()
        {
            StopAnimation();
            StopTransition();
            base.OnApplyTemplate();
            _content = GetTemplateChild(PART_Content) as ContentPresenter;
            _contentGate = GetTemplateChild(PART_ContentGate) as Grid;
            _placeholder = GetTemplateChild(PART_Placeholder) as System.Windows.Controls.Border;
            _sheen = GetTemplateChild(PART_Sheen) as System.Windows.Controls.Border;
            _highlight = GetTemplateChild(PART_Highlight) as TranslateTransform;
            SettleVisuals();
            RefreshAnimation();
        }

        /// <inheritdoc />
        protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
        {
            base.OnRenderSizeChanged(sizeInfo);
            RefreshAnimation(restart: true);
        }

        private static object CoerceCornerRadius(DependencyObject owner, object value)
        {
            CornerRadius radius = (CornerRadius)value;
            return new CornerRadius(
                CoerceRadius(radius.TopLeft), CoerceRadius(radius.TopRight),
                CoerceRadius(radius.BottomRight), CoerceRadius(radius.BottomLeft));
        }

        private static double CoerceRadius(double radius)
        {
            return double.IsNaN(radius) || double.IsInfinity(radius) ? 0 : Math.Max(0, radius);
        }

        private static object CoerceDuration(DependencyObject owner, object value)
        {
            return (TimeSpan)value > TimeSpan.Zero ? value : DefaultDuration;
        }

        private static object CoerceWidth(DependencyObject owner, object value)
        {
            double width = (double)value;
            return double.IsNaN(width) || double.IsInfinity(width) || width <= 0 ? 80.0 : width;
        }

        private static object CoerceOpacity(DependencyObject owner, object value)
        {
            double opacity = (double)value;
            return double.IsNaN(opacity) ? 0.6 : Math.Max(0, Math.Min(1, opacity));
        }

        private static void OnAnimationSettingChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
        {
            ((Shimmer)owner).RefreshAnimation(restart: true);
        }

        private void OnLoadingStateChanged()
        {
            if (CanAnimateTransition() && _content is not null && _placeholder is not null && _contentGate is not null)
            {
                StartTransition();
            }
            else
            {
                SettleVisuals();
            }
            RefreshAnimation();
            if (IsActive && _placeholder is { } placeholder)
            {
                // A collapsed placeholder may not have a usable width until the next layout,
                // even when the outer Shimmer keeps the same size for a second load.
                DispatcherCallbacks.Post(Dispatcher, () =>
                {
                    if (ReferenceEquals(placeholder, _placeholder))
                    {
                        RefreshAnimation();
                    }
                }, DispatcherPriority.Loaded);
            }
        }

        private bool CanAnimateTransition()
        {
            return IsLoaded && IsVisible && MotionHelper.IsMotionEnabled && !SystemParameters.HighContrast &&
                ApplicationThemeManager.GetResolvedTheme() is not ApplicationTheme.HighContrast;
        }

        private void SettleVisuals()
        {
            StopTransition();
            _content?.SetCurrentValue(VisibilityProperty, IsActive ? Visibility.Hidden : Visibility.Visible);
            _placeholder?.SetCurrentValue(VisibilityProperty, IsActive ? Visibility.Visible : Visibility.Collapsed);
        }

        private void StartTransition()
        {
            ContentPresenter content = _content!;
            System.Windows.Controls.Border placeholder = _placeholder!;
            double contentFrom = content.Visibility is Visibility.Visible ? content.Opacity : 0.0;
            double placeholderFrom = placeholder.Visibility is Visibility.Visible ? placeholder.Opacity : 0.0;
            StopTransition();
            int version = _transitionVersion;
            content.SetCurrentValue(VisibilityProperty, Visibility.Visible);
            placeholder.SetCurrentValue(VisibilityProperty, Visibility.Visible);
            TimeSpan duration = IsActive ? LoadingFadeDuration : ContentRevealDuration;
            double contentTo = IsActive ? 0.0 : (double)content.GetAnimationBaseValue(OpacityProperty);
            double placeholderTo = IsActive ? (double)placeholder.GetAnimationBaseValue(OpacityProperty) : 0.0;
            DoubleAnimationUsingKeyFrames contentFade = CreateFade(contentFrom, contentTo, duration);
            DoubleAnimationUsingKeyFrames placeholderFade = CreateFade(placeholderFrom, placeholderTo, duration);
            AnimationClock contentClock = contentFade.CreateClock();
            AnimationClock placeholderClock = placeholderFade.CreateClock();
            contentClock.Completed += (_, _) =>
            {
                if (version == _transitionVersion && ReferenceEquals(content, _content) &&
                    ReferenceEquals(placeholder, _placeholder))
                {
                    SettleVisuals();
                }
            };
            _transitionActive = true;
            content.ApplyAnimationClock(OpacityProperty, contentClock, HandoffBehavior.SnapshotAndReplace);
            placeholder.ApplyAnimationClock(OpacityProperty, placeholderClock, HandoffBehavior.SnapshotAndReplace);
            // Applying a clock alone leaves the previous base value visible until WPF's next
            // timing tick. Align both tracks now so a reversal has no full-opacity frame.
            contentClock.Controller!.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
            placeholderClock.Controller!.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
        }

        private static DoubleAnimationUsingKeyFrames CreateFade(double from, double to, TimeSpan duration)
        {
            DoubleAnimationUsingKeyFrames fade = new()
            {
                Duration = new Duration(duration),
                FillBehavior = FillBehavior.HoldEnd,
            };
            _ = fade.KeyFrames.Add(new DiscreteDoubleKeyFrame(from, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            _ = fade.KeyFrames.Add(new SplineDoubleKeyFrame(to, KeyTime.FromTimeSpan(duration), MotionHelper.FastOutSlowInKeySpline));
            return fade;
        }

        private void StopTransition()
        {
            _transitionVersion++;
            if (!_transitionActive)
            {
                return;
            }
            _transitionActive = false;
            _content?.BeginAnimation(OpacityProperty, animation: null);
            _placeholder?.BeginAnimation(OpacityProperty, animation: null);
        }

        private void ReevaluateVisuals()
        {
            if (!CanAnimateTransition())
            {
                SettleVisuals();
            }
            RefreshAnimation();
        }

        private void OnLoaded(object sender, RoutedEventArgs args)
        {
            if (!_listening)
            {
                ApplicationThemeManager.Changed += OnThemeChanged;
                SystemParameters.StaticPropertyChanged += OnSystemPropertyChanged;
                _listening = true;
            }

            SettleVisuals();
            RefreshAnimation();
        }

        private void OnUnloaded(object sender, RoutedEventArgs args)
        {
            if (_listening)
            {
                ApplicationThemeManager.Changed -= OnThemeChanged;
                SystemParameters.StaticPropertyChanged -= OnSystemPropertyChanged;
                _listening = false;
            }

            StopAnimation();
            SettleVisuals();
        }

        private void OnThemeChanged(object? sender, ThemeChangedEventArgs args)
        {
            ReevaluateOnDispatcher();
        }

        private void OnSystemPropertyChanged(object? sender, PropertyChangedEventArgs args)
        {
            if (string.Equals(args.PropertyName, nameof(SystemParameters.HighContrast), StringComparison.Ordinal) ||
                string.Equals(args.PropertyName, nameof(SystemParameters.ClientAreaAnimation), StringComparison.Ordinal))
            {
                ReevaluateOnDispatcher();
            }
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "MA0134", Justification = "This WPF notification schedules UI work and has no asynchronous caller to await its operation.")]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "VSTHRD001", Justification = "UI callbacks must run on the owning WPF dispatcher at the specified priority.")]
        private void ReevaluateOnDispatcher()
        {
            if (Dispatcher.CheckAccess())
            {
                ReevaluateVisuals();
            }
            else if (!Dispatcher.HasShutdownStarted)
            {
                _ = Dispatcher.InvokeAsync(ReevaluateVisuals);
            }
        }

        private void RefreshAnimation(bool restart = false)
        {
            if (!IsActive || !IsLoaded || !IsVisible || !MotionHelper.IsMotionEnabled || SystemParameters.HighContrast ||
                ApplicationThemeManager.GetResolvedTheme() is ApplicationTheme.HighContrast)
            {
                StopAnimation();
                return;
            }

            if (_sheen is null || _highlight is null || _placeholder is null || _placeholder.ActualWidth <= 0)
            {
                StopAnimation();
                return;
            }

            if (_animating && !restart)
            {
                return;
            }

            StopAnimation();
            double bandWidth = Math.Min(ShimmerWidth, _placeholder.ActualWidth);
            if (_sheen.Background is LinearGradientBrush brush)
            {
                brush.EndPoint = new Point(bandWidth, 0);
            }

            _sheen.SetCurrentValue(VisibilityProperty, Visibility.Visible);
            TimeSpan sweep = TimeSpan.FromTicks(Math.Max(1, (long)(ShimmerDuration.Ticks * 0.65)));
            DoubleAnimationUsingKeyFrames travel = new()
            {
                Duration = new Duration(ShimmerDuration),
                RepeatBehavior = RepeatBehavior.Forever,
            };
            _ = travel.KeyFrames.Add(new DiscreteDoubleKeyFrame(-bandWidth, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            _ = travel.KeyFrames.Add(new LinearDoubleKeyFrame(_placeholder.ActualWidth, KeyTime.FromTimeSpan(sweep)));
            _ = travel.KeyFrames.Add(new DiscreteDoubleKeyFrame(_placeholder.ActualWidth, KeyTime.FromTimeSpan(ShimmerDuration)));
            _highlight.BeginAnimation(TranslateTransform.XProperty, travel, HandoffBehavior.SnapshotAndReplace);
            _animating = true;
        }

        private void StopAnimation()
        {
            if (_animating)
            {
                _highlight?.BeginAnimation(TranslateTransform.XProperty, animation: null);
            }
            _sheen?.SetCurrentValue(VisibilityProperty, Visibility.Collapsed);
            _animating = false;
        }
    }
}
