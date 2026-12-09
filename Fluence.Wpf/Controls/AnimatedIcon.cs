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
using Fluence.Wpf.Helpers;
using Fluence.Wpf.Icons;

namespace Fluence.Wpf.Controls
{
    /// <summary>
    /// Plays local storyboard transitions between explicitly set icon states.
    /// </summary>
    /// <remarks>
    /// A HoldEnd storyboard retains its final pose until the next state request or until
    /// the icon is unloaded or motion becomes unavailable.
    /// </remarks>
    [TemplatePart(Name = PART_IconHost, Type = typeof(FrameworkElement))]
    public sealed class AnimatedIcon : Control
    {
        private const string PART_IconHost = "PART_IconHost";

        /// <summary>
        /// Identifies the <see cref="Source"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty SourceProperty =
            DependencyProperty.Register(nameof(Source), typeof(AnimatedIconSource), typeof(AnimatedIcon), new PropertyMetadata(defaultValue: null, OnSourceChanged));

        /// <summary>
        /// Identifies the <see cref="State"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty StateProperty =
            DependencyProperty.Register(nameof(State), typeof(string), typeof(AnimatedIcon), new PropertyMetadata(defaultValue: null, OnStateChanged));

        private FrameworkElement? _host;
        private Storyboard? _clock;
        private EventHandler? _completed;

        static AnimatedIcon()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(AnimatedIcon), new FrameworkPropertyMetadata(typeof(AnimatedIcon)));
        }

        /// <summary>
        /// Initializes an animated icon.
        /// </summary>
        public AnimatedIcon()
        {
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
            IsVisibleChanged += OnIsVisibleChanged;
        }

        /// <summary>
        /// Gets or sets the static icon and its transition definitions.
        /// </summary>
        public AnimatedIconSource? Source
        {
            get => (AnimatedIconSource?)GetValue(SourceProperty);
            set => SetValue(SourceProperty, value);
        }

        /// <summary>
        /// Gets or sets the current named state.
        /// </summary>
        public string? State
        {
            get => (string?)GetValue(StateProperty);
            set => SetValue(StateProperty, value);
        }

        internal bool IsPlaying { get; private set; }

        /// <inheritdoc />
        public override void OnApplyTemplate()
        {
            Stop();
            base.OnApplyTemplate();
            _host = GetTemplateChild(PART_IconHost) as FrameworkElement;
        }

        private static void OnSourceChanged(DependencyObject element, DependencyPropertyChangedEventArgs args)
        {
            ((AnimatedIcon)element).Stop();
        }

        private static void OnStateChanged(DependencyObject element, DependencyPropertyChangedEventArgs args)
        {
            ((AnimatedIcon)element).Play(args.OldValue as string, args.NewValue as string);
        }

        private void Play(string? fromState, string? toState)
        {
            Stop();
            if (_host is null || Source is not AnimatedIconSource source || !CanAnimate())
            {
                return;
            }

            foreach (AnimatedIconTransition transition in source.Transitions)
            {
                if (!string.Equals(transition.ToState, toState, StringComparison.Ordinal) ||
                    (transition.FromState is not null && !string.Equals(transition.FromState, fromState, StringComparison.Ordinal)))
                {
                    continue;
                }

                if (transition.Storyboard is Storyboard storyboard && TryValidateTimeline(storyboard, out bool rotates))
                {
                    if (rotates)
                    {
                        if (_host.RenderTransform is not RotateTransform rotation)
                        {
                            return;
                        }

                        // Give this host its own transform, preserving the template's base angle when
                        // WPF has yet to remove an interrupted animation clock.
                        _host.SetCurrentValue(RenderTransformProperty, rotation.Clone());
                    }

                    Begin(storyboard.Clone(), _host);
                }

                return;
            }
        }

        private void Begin(Storyboard storyboard, FrameworkElement host)
        {
            _clock = storyboard;
            IsPlaying = true;
            _completed = (_, _) =>
            {
                if (!ReferenceEquals(_clock, storyboard))
                {
                    return;
                }

                IsPlaying = false;
                if (storyboard.FillBehavior is FillBehavior.Stop)
                {
                    Stop();
                }
            };
            storyboard.Completed += _completed;
            try
            {
                storyboard.Begin(host, HandoffBehavior.SnapshotAndReplace, isControllable: true);
            }
            catch (InvalidOperationException)
            {
                // A storyboard that does not fit the template falls back to the static icon.
                Stop();
            }
        }

        private void Stop()
        {
            Storyboard? storyboard = _clock;
            if (storyboard is null)
            {
                return;
            }

            _clock = null;
            IsPlaying = false;
            storyboard.Completed -= _completed;
            _completed = null;
            if (_host is not null)
            {
                storyboard.Remove(_host);
            }
        }

        private bool CanAnimate()
        {
            return IsLoaded && IsVisible && MotionHelper.IsMotionEnabled &&
                !SystemParameters.HighContrast && ApplicationThemeManager.GetResolvedTheme() is not ApplicationTheme.HighContrast;
        }

        private static bool TryValidateTimeline(Timeline timeline, out bool rotates)
        {
            rotates = false;
            if (timeline.Duration == Duration.Forever || timeline.RepeatBehavior == RepeatBehavior.Forever ||
                Storyboard.GetTarget(timeline) is not null || Storyboard.GetTargetName(timeline) is not null)
            {
                return false;
            }

            PropertyPath? path = Storyboard.GetTargetProperty(timeline);
            if (timeline is TimelineGroup group)
            {
                if (path is not null)
                {
                    return false;
                }

                foreach (Timeline child in group.Children)
                {
                    if (!TryValidateTimeline(child, out bool childRotates))
                    {
                        return false;
                    }

                    rotates |= childRotates;
                }

                return group.Children.Count > 0;
            }

            if (timeline is not DoubleAnimationBase || path is null)
            {
                return false;
            }

            if (path.PathParameters.Count is 0)
            {
                rotates = string.Equals(path.Path, "RenderTransform.Angle", StringComparison.Ordinal) ||
                    string.Equals(path.Path, "(UIElement.RenderTransform).(RotateTransform.Angle)", StringComparison.Ordinal);
                return rotates || string.Equals(path.Path, "Opacity", StringComparison.Ordinal) ||
                    string.Equals(path.Path, "(UIElement.Opacity)", StringComparison.Ordinal);
            }

            rotates = path.PathParameters.Count is 2 &&
                ReferenceEquals(path.PathParameters[0], RenderTransformProperty) &&
                ReferenceEquals(path.PathParameters[1], RotateTransform.AngleProperty) &&
                string.Equals(path.Path, "(0).(1)", StringComparison.Ordinal);
            return rotates || (path.PathParameters.Count is 1 &&
                ReferenceEquals(path.PathParameters[0], OpacityProperty) &&
                string.Equals(path.Path, "(0)", StringComparison.Ordinal));
        }

        private void OnLoaded(object sender, RoutedEventArgs args)
        {
            ApplicationThemeManager.Changed += OnThemeChanged;
            SystemParameters.StaticPropertyChanged += OnSystemPropertyChanged;
            RenderCapability.TierChanged += OnRenderTierChanged;
        }

        private void OnUnloaded(object sender, RoutedEventArgs args)
        {
            ApplicationThemeManager.Changed -= OnThemeChanged;
            SystemParameters.StaticPropertyChanged -= OnSystemPropertyChanged;
            RenderCapability.TierChanged -= OnRenderTierChanged;
            Stop();
        }

        private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs args)
        {
            StopIfMotionUnavailable();
        }

        private void OnThemeChanged(object? sender, ThemeChangedEventArgs args)
        {
            ReevaluateMotion();
        }

        private void OnSystemPropertyChanged(object? sender, PropertyChangedEventArgs args)
        {
            if (string.Equals(args.PropertyName, nameof(SystemParameters.HighContrast), StringComparison.Ordinal) ||
                string.Equals(args.PropertyName, nameof(SystemParameters.ClientAreaAnimation), StringComparison.Ordinal))
            {
                ReevaluateMotion();
            }
        }

        private void OnRenderTierChanged(object? sender, EventArgs args)
        {
            ReevaluateMotion();
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "MA0134", Justification = "This WPF notification schedules UI work and has no asynchronous caller to await its operation.")]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "VSTHRD001", Justification = "UI callbacks must run on the owning WPF dispatcher at the specified priority.")]
        private void ReevaluateMotion()
        {
            if (Dispatcher.CheckAccess())
            {
                StopIfMotionUnavailable();
            }
            else if (!Dispatcher.HasShutdownStarted)
            {
                _ = Dispatcher.InvokeAsync(StopIfMotionUnavailable);
            }
        }

        private void StopIfMotionUnavailable()
        {
            if (!CanAnimate())
            {
                Stop();
            }
        }
    }
}
