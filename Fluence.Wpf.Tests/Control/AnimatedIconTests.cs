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
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Fluence.Wpf.Controls;
using Fluence.Wpf.Helpers;
using Fluence.Wpf.Icons;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests animated icon states, transitions, and fallback behavior.
    /// </summary>
    public sealed class AnimatedIconTests : IAsyncLifetime
    {
        /// <inheritdoc/>
        public async ValueTask InitializeAsync()
        {
            await WpfTestSta.RunOnStaAsync(static () => TestApp.EnsureLibraryTheme()).ConfigureAwait(false);
        }

        /// <inheritdoc/>
        public async ValueTask DisposeAsync()
        {
            await WpfTestSta.RunOnStaAsync(static () => MotionHelper.OverrideIsMotionEnabled = null).ConfigureAwait(false);
        }

        /// <summary>
        /// Plays only the latest local request on a shared source and stops playback on unload.
        /// </summary>
        [Fact]
        public Task SharedSource_PlaysOnlyTheLastLocalRequestAndStopsOnUnloadAsync()
        {
            return WpfTestSta.RunOnStaAsync(static async () =>
            {
                MotionHelper.OverrideIsMotionEnabled = true;
                AnimatedIconSource source = new()
                {
                    Icon = new PathIconSource { Data = Geometry.Parse("M 0,0 L 10,0 10,10 Z") },
                };
                source.Transitions.Add(MakeTransition("Selected", 0.4));
                source.Transitions.Add(MakeTransition("Hover", 0.6));
                source.Freeze();

                AnimatedIconSource clone = Assert.IsType<AnimatedIconSource>(source.Clone());
                Assert.Equal(2, clone.Transitions.Count);
                Assert.NotSame(source.Transitions, clone.Transitions);

                AnimatedIcon first = new() { Source = source, Width = 24, Height = 24 };
                AnimatedIcon second = new() { Source = source, Width = 24, Height = 24 };
                System.Windows.Controls.StackPanel panel = new();
                _ = panel.Children.Add(first);
                _ = panel.Children.Add(second);
                Window window = new() { Content = panel, Width = 200, Height = 150, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    FrameworkElement firstHost = Assert.IsType<FrameworkElement>(first.Template.FindName("PART_IconHost", first), exactMatch: false);
                    FrameworkElement secondHost = Assert.IsType<FrameworkElement>(second.Template.FindName("PART_IconHost", second), exactMatch: false);
                    Assert.NotSame(firstHost, secondHost);

                    first.State = "Selected";
                    first.State = "Hover";
                    Assert.True(first.IsPlaying);
                    Assert.False(second.IsPlaying);
                    Assert.True(await DispatcherWaits.WaitUntilAsync(first.Dispatcher, milliseconds: 3000, () => Math.Abs(firstHost.Opacity - 0.6) < 0.05).ConfigureAwait(true));
                    Assert.Equal(1, secondHost.Opacity);

                    first.State = "Missing";
                    Assert.False(first.IsPlaying);
                    Assert.True(await DispatcherWaits.WaitUntilAsync(first.Dispatcher, milliseconds: 3000, () => Math.Abs(firstHost.Opacity - 1) < 0.001).ConfigureAwait(true));

                    second.State = "Selected";
                    Assert.True(second.IsPlaying);
                    panel.Children.Remove(second);
                    Assert.True(await DispatcherWaits.WaitUntilAsync(window.Dispatcher, milliseconds: 3000, () => !second.IsPlaying && !second.IsLoaded).ConfigureAwait(true));

                    MotionHelper.OverrideIsMotionEnabled = false;
                    first.State = "Selected";
                    Assert.False(first.IsPlaying);
                    Assert.Equal(1, firstHost.Opacity);
                    IconSourceElement staticIcon = Assert.Single(WpfTestSta.FindVisualDescendants<IconSourceElement>(first));
                    Assert.Same(source.Icon, staticIcon.Source);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Holds the final pose of a finite animation and rejects an indirect target.
        /// </summary>
        [Fact]
        public Task FiniteHoldEndKeepsItsPoseAndRejectsAnIndirectTargetAsync()
        {
            return WpfTestSta.RunOnStaAsync(static async () =>
            {
                MotionHelper.OverrideIsMotionEnabled = true;
                const double opacity = 0.25;
                AnimatedIconSource source = new() { Icon = new PathIconSource { Data = Geometry.Parse("M 0,0 L 10,0 10,10 Z") } };
                source.Transitions.Add(MakeTransition("Held", opacity, TimeSpan.FromMilliseconds(35), new PropertyPath("Opacity", [])));
                source.Transitions.Add(MakeTransition("Unsafe", 0, TimeSpan.FromSeconds(20), new PropertyPath("Child.Opacity", [])));
                source.Transitions.Add(MakeTransition(
                    "Rotated",
                    25,
                    TimeSpan.FromMilliseconds(35),
                    new PropertyPath("(0).(1)", UIElement.RenderTransformProperty, RotateTransform.AngleProperty)));
                source.Freeze();

                AnimatedIcon icon = new() { Source = source, Width = 24, Height = 24 };
                Window window = new() { Content = icon, Width = 120, Height = 90, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    FrameworkElement host = Assert.IsType<FrameworkElement>(icon.Template.FindName("PART_IconHost", icon), exactMatch: false);
                    IconSourceElement child = Assert.Single(WpfTestSta.FindVisualDescendants<IconSourceElement>(icon));
                    icon.State = "Held";
                    Assert.True(icon.IsPlaying);
                    Assert.True(await DispatcherWaits.WaitUntilAsync(icon.Dispatcher, milliseconds: 3000,
                        () => !icon.IsPlaying && Math.Abs(host.Opacity - opacity) < 0.001).ConfigureAwait(true));
                    WpfTestSta.DrainDispatcher(icon.Dispatcher);
                    Assert.Equal(opacity, host.Opacity);

                    icon.State = "Unsafe";
                    Assert.False(icon.IsPlaying);
                    Assert.True(await DispatcherWaits.WaitUntilAsync(icon.Dispatcher, milliseconds: 3000,
                        () => Math.Abs(host.Opacity - 1) < 0.001).ConfigureAwait(true));
                    Assert.Equal(1, child.Opacity);

                    Transform initial = host.RenderTransform;
                    icon.State = "Rotated";
                    Assert.True(icon.IsPlaying);
                    RotateTransform transformed = Assert.IsType<RotateTransform>(host.RenderTransform);
                    Assert.NotSame(initial, transformed);
                    Assert.True(await DispatcherWaits.WaitUntilAsync(icon.Dispatcher, milliseconds: 3000,
                        () => !icon.IsPlaying && Math.Abs(transformed.Angle - 25) < 0.001).ConfigureAwait(true));

                    icon.Visibility = Visibility.Collapsed;
                    Assert.True(await DispatcherWaits.WaitUntilAsync(icon.Dispatcher, milliseconds: 3000,
                        () => Math.Abs(transformed.Angle) < 0.001).ConfigureAwait(true));
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        private static AnimatedIconTransition MakeTransition(string state, double value, TimeSpan? duration = null, PropertyPath? path = null)
        {
            DoubleAnimation animation = new(value, value, new Duration(duration ?? TimeSpan.FromSeconds(20)));
            Storyboard.SetTargetProperty(animation, path ?? new PropertyPath(UIElement.OpacityProperty));
            Storyboard storyboard = new() { FillBehavior = FillBehavior.HoldEnd };
            storyboard.Children.Add(animation);
            return new AnimatedIconTransition { ToState = state, Storyboard = storyboard };
        }
    }
}
