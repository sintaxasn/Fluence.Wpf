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
using System.Threading;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Fluence.Wpf.Automation;
using Fluence.Wpf.Helpers;

namespace Fluence.Wpf.Controls
{
    /// <summary>
    /// Presents primary content alongside an inline or overlay pane.
    /// </summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0053", Justification = "Consumers can derive custom WPF controls from this control.")]
    [TemplatePart(Name = PART_Pane, Type = typeof(FrameworkElement))]
    [TemplatePart(Name = PART_ContentPresenter, Type = typeof(FrameworkElement))]
    [TemplatePart(Name = PART_Dismiss, Type = typeof(FrameworkElement))]
    [TemplatePart(Name = PART_PaneOffset, Type = typeof(TranslateTransform))]
    [TemplatePart(Name = PART_PaneRevealClip, Type = typeof(RectangleGeometry))]
    public class SplitView : ContentControl
    {
        private const string PART_Pane = "PART_Pane";
        private const string PART_ContentPresenter = "PART_ContentPresenter";
        private const string PART_Dismiss = "PART_Dismiss";
        private const string PART_PaneOffset = "PART_PaneOffset";
        private const string PART_PaneRevealClip = "PART_PaneRevealClip";
        private FrameworkElement? _pane;
        private FrameworkElement? _contentPresenter;
        private FrameworkElement? _dismiss;
        private TranslateTransform? _paneOffset;
        private RectangleGeometry? _paneRevealClip;
        private RectAnimationUsingKeyFrames? _paneRevealAnimation;
        private AnimationClock? _paneOffsetClock;
        private DoubleAnimation? _paneExitOffsetAnimation;
        private bool _isClosing;
        private double _closingPaneWidth;
        private WeakReference<IInputElement>? _focusBeforePane;
        private Window? _focusOwner;

        static SplitView()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(SplitView), new FrameworkPropertyMetadata(typeof(SplitView)));
            FocusableProperty.OverrideMetadata(typeof(SplitView), new FrameworkPropertyMetadata(defaultValue: false));
        }

        /// <summary>
        /// Initializes a control with inline and overlay pane modes.
        /// </summary>
        public SplitView()
        {
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
            IsVisibleChanged += OnOverlayVisibilityChanged;
        }

        /// <summary>
        /// Identifies the <see cref="Pane"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty PaneProperty =
            DependencyProperty.Register(nameof(Pane), typeof(object), typeof(SplitView),
                new FrameworkPropertyMetadata(defaultValue: null));

        /// <summary>
        /// Gets or sets the content of the pane.
        /// </summary>
        public object? Pane
        {
            get => (object?)GetValue(PaneProperty);
            set => SetValue(PaneProperty, value);
        }

        /// <summary>
        /// Identifies the <see cref="PaneTemplate"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty PaneTemplateProperty =
            DependencyProperty.Register(nameof(PaneTemplate), typeof(DataTemplate), typeof(SplitView),
                new FrameworkPropertyMetadata(defaultValue: null));

        /// <summary>
        /// Gets or sets the template for pane content.
        /// </summary>
        public DataTemplate? PaneTemplate
        {
            get => (DataTemplate?)GetValue(PaneTemplateProperty);
            set => SetValue(PaneTemplateProperty, value);
        }

        /// <summary>
        /// Identifies the <see cref="PaneBackground"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty PaneBackgroundProperty =
            DependencyProperty.Register(nameof(PaneBackground), typeof(Brush), typeof(SplitView),
                new FrameworkPropertyMetadata(defaultValue: null));

        /// <summary>
        /// Gets or sets the brush behind the pane.
        /// </summary>
        public Brush? PaneBackground
        {
            get => (Brush?)GetValue(PaneBackgroundProperty);
            set => SetValue(PaneBackgroundProperty, value);
        }

        /// <summary>
        /// Identifies the <see cref="IsPaneOpen"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty IsPaneOpenProperty =
            DependencyProperty.Register(nameof(IsPaneOpen), typeof(bool), typeof(SplitView),
                new FrameworkPropertyMetadata(defaultValue: false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnOpenStateChanged));

        /// <summary>
        /// Gets or sets whether the pane is open.
        /// </summary>
        public bool IsPaneOpen
        {
            get => (bool)GetValue(IsPaneOpenProperty);
            set => SetValue(IsPaneOpenProperty, value);
        }

        /// <summary>
        /// Identifies the <see cref="DisplayMode"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty DisplayModeProperty =
            DependencyProperty.Register(nameof(DisplayMode), typeof(SplitViewDisplayMode), typeof(SplitView),
                new FrameworkPropertyMetadata(defaultValue: SplitViewDisplayMode.Overlay, OnLayoutPropertyChanged));

        /// <summary>
        /// Gets or sets whether the pane overlays content or participates in layout.
        /// </summary>
        public SplitViewDisplayMode DisplayMode
        {
            get => (SplitViewDisplayMode)GetValue(DisplayModeProperty);
            set => SetValue(DisplayModeProperty, value);
        }

        /// <summary>
        /// Identifies the <see cref="PanePlacement"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty PanePlacementProperty =
            DependencyProperty.Register(nameof(PanePlacement), typeof(SplitViewPanePlacement), typeof(SplitView),
                new FrameworkPropertyMetadata(defaultValue: SplitViewPanePlacement.Left, OnLayoutPropertyChanged));

        /// <summary>
        /// Gets or sets which side of the content hosts the pane.
        /// </summary>
        public SplitViewPanePlacement PanePlacement
        {
            get => (SplitViewPanePlacement)GetValue(PanePlacementProperty);
            set => SetValue(PanePlacementProperty, value);
        }

        /// <summary>
        /// Identifies the <see cref="OpenPaneLength"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty OpenPaneLengthProperty =
            DependencyProperty.Register(nameof(OpenPaneLength), typeof(double), typeof(SplitView),
                new FrameworkPropertyMetadata(320.0, OnLayoutPropertyChanged), IsPaneLength);

        /// <summary>
        /// Gets or sets the open pane width in device-independent pixels.
        /// </summary>
        public double OpenPaneLength
        {
            get => (double)GetValue(OpenPaneLengthProperty);
            set => SetValue(OpenPaneLengthProperty, value);
        }

        /// <summary>
        /// Identifies the <see cref="CompactPaneLength"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty CompactPaneLengthProperty =
            DependencyProperty.Register(nameof(CompactPaneLength), typeof(double), typeof(SplitView),
                new FrameworkPropertyMetadata(48.0, OnLayoutPropertyChanged), IsPaneLength);

        /// <summary>
        /// Gets or sets the closed pane width in a compact mode.
        /// </summary>
        public double CompactPaneLength
        {
            get => (double)GetValue(CompactPaneLengthProperty);
            set => SetValue(CompactPaneLengthProperty, value);
        }

        private static readonly DependencyPropertyKey PaneWidthPropertyKey =
            DependencyProperty.RegisterReadOnly(nameof(PaneWidth), typeof(double), typeof(SplitView), new FrameworkPropertyMetadata(0.0));

        /// <summary>
        /// Identifies the <see cref="PaneWidth"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty PaneWidthProperty = PaneWidthPropertyKey.DependencyProperty;

        /// <summary>
        /// Gets the effective width of the pane.
        /// </summary>
        public double PaneWidth => (double)GetValue(PaneWidthProperty);

        private static readonly DependencyPropertyKey ContentMarginPropertyKey =
            DependencyProperty.RegisterReadOnly(nameof(ContentMargin), typeof(Thickness), typeof(SplitView), new FrameworkPropertyMetadata(default(Thickness)));

        /// <summary>
        /// Identifies the <see cref="ContentMargin"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty ContentMarginProperty = ContentMarginPropertyKey.DependencyProperty;

        /// <summary>
        /// Gets the space reserved for the pane by the content.
        /// </summary>
        public Thickness ContentMargin => (Thickness)GetValue(ContentMarginProperty);

        private static readonly DependencyPropertyKey IsDismissOverlayVisiblePropertyKey =
            DependencyProperty.RegisterReadOnly(nameof(IsDismissOverlayVisible), typeof(bool), typeof(SplitView), new FrameworkPropertyMetadata(defaultValue: false));

        /// <summary>
        /// Identifies the <see cref="IsDismissOverlayVisible"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty IsDismissOverlayVisibleProperty = IsDismissOverlayVisiblePropertyKey.DependencyProperty;

        /// <summary>
        /// Gets whether the pane can be dismissed by clicking the overlay.
        /// </summary>
        public bool IsDismissOverlayVisible => (bool)GetValue(IsDismissOverlayVisibleProperty);

        /// <inheritdoc />
        public override void OnApplyTemplate()
        {
            _dismiss?.MouseLeftButtonDown -= OnDismissPointer;

            StopPaneMotion();
            base.OnApplyTemplate();
            _pane = GetTemplateChild(PART_Pane) as FrameworkElement;
            _contentPresenter = GetTemplateChild(PART_ContentPresenter) as FrameworkElement;
            _dismiss = GetTemplateChild(PART_Dismiss) as FrameworkElement;
            _paneOffset = GetTemplateChild(PART_PaneOffset) as TranslateTransform;
            _paneRevealClip = GetTemplateChild(PART_PaneRevealClip) as RectangleGeometry;
            _dismiss?.MouseLeftButtonDown += OnDismissPointer;

            UpdatePaneLayout();
            QueueOverlayFocus();
        }

        /// <inheritdoc />
        protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
        {
            base.OnRenderSizeChanged(sizeInfo);
            StopPaneMotion();
            UpdatePaneLayout();
        }

        /// <inheritdoc />
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!e.Handled && e.Key is Key.Escape && IsDismissOverlayVisible)
            {
                SetCurrentValue(IsPaneOpenProperty, value: false);
                e.Handled = true;
            }
        }

        /// <inheritdoc />
        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new SplitViewAutomationPeer(this);
        }

        private bool IsOverlay => DisplayMode is SplitViewDisplayMode.Overlay or SplitViewDisplayMode.CompactOverlay;

        private static bool IsPaneLength(object value)
        {
            return value is double length && length >= 0.0 && !double.IsInfinity(length);
        }

        private static void OnLayoutPropertyChanged(DependencyObject owner, DependencyPropertyChangedEventArgs e)
        {
            SplitView splitView = (SplitView)owner;
            bool wasOverlay = splitView.IsDismissOverlayVisible;
            splitView.StopPaneMotion();
            splitView.UpdatePaneLayout();
            if (!wasOverlay)
            {
                splitView.QueueOverlayFocus();
            }
        }

        private static void OnOpenStateChanged(DependencyObject owner, DependencyPropertyChangedEventArgs e)
        {
            SplitView view = (SplitView)owner;
            bool open = (bool)e.NewValue;
            bool paneHadFocus = view._pane?.IsKeyboardFocusWithin is true;
            RectangleGeometry? revealClip = view._paneRevealClip;
            TranslateTransform? paneOffset = view._paneOffset;
            Rect? revealAtInterruption = revealClip?.HasAnimatedProperties is true ? revealClip.Rect : null;
            double? offsetAtInterruption = paneOffset?.HasAnimatedProperties is true ? paneOffset.X : null;
            double compactWidth = view._isClosing ? view.GetClosedPaneWidth() : view.PaneWidth;
            double openWidth = view.PaneWidth;
            Thickness oldMargin = view._contentPresenter?.Margin ?? view.ContentMargin;
            view.StopPaneMotion();
            if (!open && view.CanAnimatePane() && revealClip is not null && openWidth > view.GetClosedPaneWidth())
            {
                view._isClosing = true;
                view._closingPaneWidth = openWidth;
            }
            view.UpdatePaneLayout();
            view.AnimateContentMargin(oldMargin);

            if (open)
            {
                view.QueueOverlayFocus();
                view.AnimateOpen(compactWidth, revealAtInterruption, offsetAtInterruption);
            }
            else
            {
                view.RestoreFocus(paneHadFocus);
                view.AnimateClose(revealAtInterruption, offsetAtInterruption);
            }

            if (UIElementAutomationPeer.FromElement(view) is SplitViewAutomationPeer peer)
            {
                peer.RaisePaneStateChanged(open);
            }
        }

        private void UpdatePaneLayout()
        {
            bool compact = DisplayMode is SplitViewDisplayMode.CompactInline or SplitViewDisplayMode.CompactOverlay;
            double available = IsArrangeValid || ActualWidth > 0.0 ? ActualWidth : OpenPaneLength;
            double openWidth = Math.Min(OpenPaneLength, available);
            double closedWidth = compact ? Math.Min(CompactPaneLength, openWidth) : 0.0;
            double visibleWidth = IsPaneOpen ? openWidth : _isClosing ? _closingPaneWidth : closedWidth;
            double reserved = IsPaneOpen && !IsOverlay ? openWidth : closedWidth;

            SetValue(PaneWidthPropertyKey, visibleWidth);
            SetValue(ContentMarginPropertyKey, PanePlacement is SplitViewPanePlacement.Left
                ? new Thickness(reserved, 0.0, 0.0, 0.0)
                : new Thickness(0.0, 0.0, reserved, 0.0));
            SetValue(IsDismissOverlayVisiblePropertyKey, IsPaneOpen && IsOverlay);

            _paneRevealClip?.Rect = new Rect(0.0, 0.0, visibleWidth, ActualHeight);
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (_focusOwner is null && Window.GetWindow(this) is Window owner)
            {
                _focusOwner = owner;
                owner.Activated += OnFocusOwnerActivated;
            }

            QueueOverlayFocus();
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            if (_focusOwner is Window owner)
            {
                owner.Activated -= OnFocusOwnerActivated;
                _focusOwner = null;
            }

            _focusBeforePane = null;
            StopPaneMotion();
            UpdatePaneLayout();
        }

        private void OnFocusOwnerActivated(object? sender, EventArgs e)
        {
            QueueOverlayFocus();
        }

        private void OnOverlayVisibilityChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if ((bool)e.NewValue)
            {
                QueueOverlayFocus();
            }
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "MA0134", Justification = "This WPF notification schedules UI work and has no asynchronous caller to await its operation.")]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "VSTHRD001", Justification = "UI callbacks must run on the owning WPF dispatcher at the specified priority.")]
        private void QueueOverlayFocus()
        {
            if (!IsDismissOverlayVisible || !IsVisible || _pane is not { IsKeyboardFocusWithin: false } pane || Dispatcher.HasShutdownStarted)
            {
                return;
            }

            IInputElement? focusAtRequest = Keyboard.FocusedElement;
            if (focusAtRequest is DependencyObject previous && !ReferenceEquals(Window.GetWindow(this), Window.GetWindow(previous)))
            {
                focusAtRequest = null;
            }

            _ = Dispatcher.InvokeAsync(() =>
            {
                if (!IsLoaded || !IsDismissOverlayVisible || !ReferenceEquals(_pane, pane) || !pane.IsVisible ||
                    pane.IsKeyboardFocusWithin || Window.GetWindow(this) is not Window { IsActive: true } owner)
                {
                    return;
                }

                IInputElement? focused = Keyboard.FocusedElement;
                if (focusAtRequest is not null && !ReferenceEquals(focused, focusAtRequest))
                {
                    return;
                }

                if (focused is DependencyObject element)
                {
                    if (!ReferenceEquals(owner, Window.GetWindow(element)))
                    {
                        return;
                    }

                    _focusBeforePane = new WeakReference<IInputElement>(focused);
                }

                if (!pane.MoveFocus(new TraversalRequest(FocusNavigationDirection.First)))
                {
                    _ = pane.Focus();
                }
            }, DispatcherPriority.Loaded, CancellationToken.None);
        }

        private void AnimateOpen(double compactWidth, Rect? revealAtInterruption, double? offsetAtInterruption)
        {
            if (!CanAnimatePane() || PaneWidth <= 0.0)
            {
                return;
            }

            if (revealAtInterruption is Rect interruptedReveal && _paneRevealClip is RectangleGeometry interruptedClip)
            {
                AnimatePaneReveal(interruptedClip, interruptedReveal, 167);
            }
            else if (DisplayMode is SplitViewDisplayMode.CompactOverlay or SplitViewDisplayMode.CompactInline)
            {
                if (_paneRevealClip is RectangleGeometry clip && compactWidth < PaneWidth)
                {
                    // Reveal more of the open pane while keeping the compact edge visible.
                    double clipLeft = PanePlacement is SplitViewPanePlacement.Right ? PaneWidth - compactWidth : 0.0;
                    Rect start = new(clipLeft, 0.0, compactWidth, ActualHeight);
                    AnimatePaneReveal(clip, start, 350);
                }
            }
            else if (_paneOffset is not null)
            {
                double from = offsetAtInterruption ?? (PanePlacement is SplitViewPanePlacement.Left ? -PaneWidth : PaneWidth);
                _paneOffsetClock = BeginAlignedAnimation(_paneOffset, TranslateTransform.XProperty,
                    new DoubleAnimation(from, 0.0, new Duration(TimeSpan.FromMilliseconds(167))) { FillBehavior = FillBehavior.Stop });
            }
        }

        private bool CanAnimatePane()
        {
            return IsLoaded && IsVisible && _pane is not null && MotionHelper.IsMotionEnabled;
        }

        private void AnimateContentMargin(Thickness from)
        {
            if (CanAnimatePane() && _contentPresenter is not null && from != ContentMargin)
            {
                _ = BeginAlignedAnimation(_contentPresenter, MarginProperty,
                    new ThicknessAnimation(from, ContentMargin, new Duration(TimeSpan.FromMilliseconds(167)))
                    { FillBehavior = FillBehavior.Stop });
            }
        }

        private double GetClosedPaneWidth()
        {
            return DisplayMode is SplitViewDisplayMode.CompactInline or SplitViewDisplayMode.CompactOverlay
                ? Math.Min(CompactPaneLength, Math.Min(OpenPaneLength, ActualWidth > 0.0 ? ActualWidth : OpenPaneLength))
                : 0.0;
        }

        private void AnimateClose(Rect? revealAtInterruption, double? offsetAtInterruption)
        {
            if (!_isClosing || _paneRevealClip is not RectangleGeometry clip)
            {
                return;
            }

            double closedWidth = GetClosedPaneWidth();
            Rect end = new(PanePlacement is SplitViewPanePlacement.Right ? _closingPaneWidth - closedWidth : 0.0,
                0.0, closedWidth, ActualHeight);
            if (offsetAtInterruption is double interruptedOffset && _paneOffset is not null)
            {
                double offscreen = PanePlacement is SplitViewPanePlacement.Left ? -_closingPaneWidth : _closingPaneWidth;
                DoubleAnimation exit = new(interruptedOffset, offscreen, new Duration(TimeSpan.FromMilliseconds(167)));
                _paneExitOffsetAnimation = exit;
                exit.Completed += (_, _) =>
                {
                    if (ReferenceEquals(_paneExitOffsetAnimation, exit))
                    {
                        StopPaneMotion();
                        UpdatePaneLayout();
                    }
                };
                _paneOffsetClock = BeginAlignedAnimation(_paneOffset, TranslateTransform.XProperty, exit);
                return;
            }

            Rect start = revealAtInterruption ?? clip.Rect;
            RectAnimationUsingKeyFrames animation = new()
            {
                KeyFrames =
                {
                    new DiscreteRectKeyFrame(start, KeyTime.FromTimeSpan(TimeSpan.Zero)),
                    new SplineRectKeyFrame(end, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(167)), new KeySpline(0.1, 0.9, 0.2, 1.0)),
                },
            };
            _paneRevealAnimation = animation;
            animation.Completed += (_, _) =>
            {
                if (ReferenceEquals(_paneRevealAnimation, animation))
                {
                    StopPaneMotion();
                    UpdatePaneLayout();
                }
            };
            _ = BeginAlignedAnimation(clip, RectangleGeometry.RectProperty, animation);
        }

        private void AnimatePaneReveal(RectangleGeometry clip, Rect start, int milliseconds)
        {
            Rect end = clip.Rect;
            RectAnimationUsingKeyFrames animation = new()
            {
                KeyFrames =
                {
                    new DiscreteRectKeyFrame(start, KeyTime.FromTimeSpan(TimeSpan.Zero)),
                    new SplineRectKeyFrame(end, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(milliseconds)), new KeySpline(0.1, 0.9, 0.2, 1.0)),
                },
            };
            _paneRevealAnimation = animation;
            clip.Rect = start;
            animation.Completed += (_, _) =>
            {
                if (ReferenceEquals(_paneRevealAnimation, animation))
                {
                    clip.Rect = end;
                    StopPaneReveal();
                }
            };
            _ = BeginAlignedAnimation(clip, RectangleGeometry.RectProperty, animation);
        }

        private static AnimationClock BeginAlignedAnimation(IAnimatable target, DependencyProperty property, AnimationTimeline animation)
        {
            // BeginAnimation defers its first sample until the next render tick. When a pane
            // reverses direction, that leaves the property's new base value visible for one
            // frame. A controllable clock can be aligned to time zero immediately.
            AnimationClock clock = (AnimationClock)animation.CreateClock(hasControllableRoot: true);
            target.ApplyAnimationClock(property, clock, HandoffBehavior.SnapshotAndReplace);
            clock.Controller?.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
            return clock;
        }

        private void RestoreFocus(bool paneHadFocus)
        {
            WeakReference<IInputElement>? restore = _focusBeforePane;
            _focusBeforePane = null;
            if (!paneHadFocus || restore is null)
            {
                return;
            }

            if (restore.TryGetTarget(out IInputElement? target))
            {
                _ = Keyboard.Focus(target);
            }
        }

        private void StopPaneMotion()
        {
            _paneOffsetClock?.Controller?.Stop();
            _paneOffsetClock = null;
            _paneExitOffsetAnimation = null;
            _paneOffset?.BeginAnimation(TranslateTransform.XProperty, animation: null);
            _contentPresenter?.BeginAnimation(MarginProperty, animation: null);
            StopPaneReveal();
            _isClosing = false;
        }

        private void StopPaneReveal()
        {
            if (_paneRevealAnimation is not null)
            {
                _paneRevealAnimation = null;
                _paneRevealClip?.BeginAnimation(RectangleGeometry.RectProperty, animation: null);
            }
        }

        private void OnDismissPointer(object sender, MouseButtonEventArgs e)
        {
            SetCurrentValue(IsPaneOpenProperty, value: false);
            e.Handled = true;
        }
    }
}
