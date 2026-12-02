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
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;
using static Fluence.Wpf.Tests.Infrastructure.DispatcherWaits;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests placeholder sizing, content reveal, and motion settings.
    /// </summary>
    public sealed class ShimmerTests : IAsyncLifetime
    {
        /// <inheritdoc/>
        public ValueTask InitializeAsync()
        {
            return new ValueTask(WpfTestSta.RunOnStaAsync(static () =>
            {
                Helpers.MotionHelper.OverrideIsMotionEnabled = null;
                _ = TestApp.EnsureLibraryTheme();
            }));
        }

        /// <inheritdoc/>
        public ValueTask DisposeAsync()
        {
            return new ValueTask(WpfTestSta.RunOnStaAsync(static () =>
            {
                try
                {
                    _ = TestApp.EnsureLibraryTheme();
                }
                finally
                {
                    Helpers.MotionHelper.OverrideIsMotionEnabled = null;
                }
            }));
        }

        /// <summary>
        /// In high contrast, shimmer uses a static themed placeholder and switches immediately between that placeholder and the content in either direction.
        /// </summary>
        [Fact]
        public Task PlaceholderBrushFollowsLiveThemeAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.Shimmer shimmer = new() { Width = 180, Height = 24 };
                Window window = new() { Content = shimmer, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Color light = BrushAssert.SolidColor(shimmer.Background);
                    ThemeTestHelpers.ApplyStandardThemeCycle(theme =>
                    {
                        WpfTestSta.DrainDispatcher(window.Dispatcher);
                        BrushAssert.AssertBrushColor(shimmer.Background, "ControlAltFillColorQuarternaryBrush");
                        BrushAssert.AssertBrushColor(shimmer.BorderBrush, "ControlStrokeColorDefaultBrush");
                        if (theme is ApplicationTheme.Dark)
                        {
                            Assert.NotEqual(light, BrushAssert.SolidColor(shimmer.Background));
                        }
                        if (theme is ApplicationTheme.HighContrast)
                        {
                            ContentPresenter content = Assert.IsType<ContentPresenter>(shimmer.Template.FindName("PART_Content", shimmer));
                            Border placeholder = Assert.IsType<Border>(shimmer.Template.FindName("PART_Placeholder", shimmer));
                            Border sheen = Assert.IsType<Border>(shimmer.Template.FindName("PART_Sheen", shimmer));
                            Assert.Equal(Visibility.Visible, placeholder.Visibility);
                            Assert.Equal(Visibility.Collapsed, sheen.Visibility);
                            shimmer.IsActive = false;
                            Assert.Equal(Visibility.Visible, content.Visibility);
                            Assert.Equal(Visibility.Collapsed, placeholder.Visibility);
                            Assert.False(content.HasAnimatedProperties);
                            Assert.False(placeholder.HasAnimatedProperties);
                            shimmer.IsActive = true;
                            Assert.Equal(Visibility.Hidden, content.Visibility);
                            Assert.Equal(Visibility.Visible, placeholder.Visibility);
                        }
                    });
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Reduced motion keeps the placeholder visible and stops its moving highlight.
        /// </summary>
        [Fact]
        public Task ReducedMotionLeavesPlaceholderAndStopsHighlightAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Window? window = null;
                try
                {
                    Helpers.MotionHelper.OverrideIsMotionEnabled = false;
                    Controls.Shimmer shimmer = new() { Width = 180, Height = 24, Content = new Button { Content = "Loaded" } };
                    window = new Window { Content = shimmer, ShowActivated = false };
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.NotNull(shimmer.Background);
                    Assert.False(shimmer.Focusable);
                    Assert.True(shimmer.IsHitTestVisible);
                    Border placeholder = Assert.IsType<Border>(shimmer.Template.FindName("PART_Placeholder", shimmer));
                    ContentPresenter content = Assert.IsType<ContentPresenter>(shimmer.Template.FindName("PART_Content", shimmer));
                    Assert.False(placeholder.IsHitTestVisible);
                    FrameworkElement sheen = Assert.IsType<FrameworkElement>(shimmer.Template.FindName("PART_Sheen", shimmer), exactMatch: false);
                    TranslateTransform highlight = Assert.IsType<TranslateTransform>(shimmer.Template.FindName("PART_Highlight", shimmer));
                    Assert.Equal(Visibility.Collapsed, sheen.Visibility);
                    Assert.False(highlight.HasAnimatedProperties);
                    shimmer.IsActive = false;
                    Assert.Equal(Visibility.Visible, content.Visibility);
                    Assert.Equal(Visibility.Collapsed, placeholder.Visibility);
                    Assert.Equal(1.0, content.Opacity);
                    Assert.False(content.HasAnimatedProperties);
                    Assert.False(placeholder.HasAnimatedProperties);
                    shimmer.IsActive = true;
                    Assert.Equal(Visibility.Hidden, content.Visibility);
                    Assert.Equal(Visibility.Visible, placeholder.Visibility);
                    Assert.False(content.HasAnimatedProperties);
                    Assert.False(placeholder.HasAnimatedProperties);
                }
                finally
                {
                    Helpers.MotionHelper.OverrideIsMotionEnabled = null;
                    if (window is not null)
                    {
                        VisualTree.CloseWindowAndDrain(window);
                    }
                }
            });
        }

        /// <summary>
        /// Completing the loading state replaces the placeholder with the real content.
        /// </summary>
        [Fact]
        public Task LoadingStateSwapsPlaceholderForRealContentAsync()
        {
            return WpfTestSta.RunOnStaAsync(static async () =>
            {
                Helpers.MotionHelper.OverrideIsMotionEnabled = true;
                Controls.Shimmer shimmer = new() { Width = 180, Height = 28 };
                ContentControl contentControl = Assert.IsType<ContentControl>(shimmer, exactMatch: false);
                Button profileButton = new() { Content = "Open Avery Chen profile" };
                contentControl.Content = profileButton;
                Border host = new() { Child = shimmer, IsEnabled = false, IsHitTestVisible = false };
                Window window = new() { Content = host, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    ContentPresenter content = Assert.IsType<ContentPresenter>(shimmer.Template.FindName("PART_Content", shimmer));
                    Border placeholder = Assert.IsType<Border>(shimmer.Template.FindName("PART_Placeholder", shimmer));
                    Assert.Equal(Visibility.Hidden, content.Visibility);
                    Assert.Equal(Visibility.Visible, placeholder.Visibility);
                    Assert.Equal(1.0, content.Opacity);
                    Assert.Equal(1.0, placeholder.Opacity);
                    Assert.False(content.HasAnimatedProperties);
                    Assert.False(placeholder.HasAnimatedProperties);
                    Assert.False(profileButton.IsEnabled);
                    Assert.False(profileButton.IsHitTestVisible);

                    // An ancestor may become interactive while loading remains active.
                    host.IsEnabled = true;
                    host.IsHitTestVisible = true;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.False(profileButton.IsEnabled);
                    Assert.False(profileButton.IsHitTestVisible);

                    shimmer.IsActive = false;
                    Assert.Equal(0.0, content.Opacity, precision: 2);
                    Assert.Equal(1.0, placeholder.Opacity, precision: 2);
                    Assert.True(await WaitUntilAsync(window.Dispatcher, 3000,
                        () => content.Visibility is Visibility.Visible && placeholder.Visibility is Visibility.Collapsed).ConfigureAwait(true));
                    Assert.Same(contentControl.Content, content.Content);
                    Assert.Equal(1.0, content.Opacity, precision: 2);
                    Assert.True(shimmer.IsHitTestVisible);
                    Assert.True(content.IsHitTestVisible);
                    Assert.True(profileButton.IsHitTestVisible);
                    Assert.True(profileButton.IsEnabled);

                    shimmer.IsActive = true;
                    Assert.False(profileButton.IsEnabled);
                    Assert.False(profileButton.IsHitTestVisible);
                    Assert.True(await WaitUntilAsync(window.Dispatcher, 3000,
                        () => content.Visibility is Visibility.Hidden && placeholder.Visibility is Visibility.Visible).ConfigureAwait(true));
                    Assert.Equal(Visibility.Hidden, content.Visibility);
                    Assert.Equal(Visibility.Visible, placeholder.Visibility);
                    Assert.Equal(1.0, placeholder.Opacity, precision: 2);

                    // Reverse each handoff before its completion callback can restore stale content.
                    shimmer.IsActive = false;
                    Assert.Equal(Visibility.Visible, content.Visibility);
                    Assert.Equal(Visibility.Visible, placeholder.Visibility);
                    Assert.True(content.HasAnimatedProperties);
                    SeekOpacityToMidpoint(content);
                    SeekOpacityToMidpoint(placeholder);
                    double contentBeforeReverse = content.Opacity;
                    double placeholderBeforeReverse = placeholder.Opacity;
                    Assert.True(contentBeforeReverse is > 0.01 and < 0.99);
                    Assert.True(placeholderBeforeReverse is > 0.01 and < 0.99);
                    shimmer.IsActive = true;
                    Assert.Equal(contentBeforeReverse, content.Opacity, precision: 2);
                    Assert.Equal(placeholderBeforeReverse, placeholder.Opacity, precision: 2);
                    Assert.False(profileButton.IsEnabled);
                    Assert.False(profileButton.IsHitTestVisible);
                    Assert.True(await WaitUntilAsync(window.Dispatcher, 3000,
                        () => content.Visibility is Visibility.Hidden && placeholder.Visibility is Visibility.Visible).ConfigureAwait(true));
                    shimmer.IsActive = false;
                    Assert.True(await WaitUntilAsync(window.Dispatcher, 3000,
                        () => content.Visibility is Visibility.Visible && placeholder.Visibility is Visibility.Collapsed).ConfigureAwait(true));
                    Assert.True(profileButton.IsEnabled);
                    Assert.True(profileButton.IsHitTestVisible);

                    // The completed animation must release Opacity back to a live binding.
                    shimmer.Tag = 0.7;
                    _ = content.SetBinding(UIElement.OpacityProperty, new Binding(nameof(FrameworkElement.Tag)) { Source = shimmer });
                    shimmer.IsActive = true;
                    Assert.True(await WaitUntilAsync(window.Dispatcher, 3000,
                        () => content.Visibility is Visibility.Hidden).ConfigureAwait(true));
                    shimmer.Tag = 0.45;
                    shimmer.IsActive = false;
                    Assert.True(await WaitUntilAsync(window.Dispatcher, 3000,
                        () => content.Visibility is Visibility.Visible && placeholder.Visibility is Visibility.Collapsed).ConfigureAwait(true));
                    Assert.Equal(0.45, content.Opacity, precision: 2);
                    Assert.NotNull(BindingOperations.GetBindingExpression(content, UIElement.OpacityProperty));
                }
                finally
                {
                    Helpers.MotionHelper.OverrideIsMotionEnabled = null;
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// The shimmer band has an absolute width and its travel adapts when the placeholder resizes.
        /// </summary>
        [Fact]
        public Task ShimmerBandUsesAbsoluteWidthAndResizesWithPlaceholderAsync()
        {
            return WpfTestSta.RunOnStaAsync(static async () =>
            {
                Window? window = null;
                try
                {
                    Helpers.MotionHelper.OverrideIsMotionEnabled = true;
                    Controls.Shimmer shimmer = new() { Width = 180, Height = 24 };
                    PropertyInfo widthProperty = RequireProperty(shimmer, "ShimmerWidth");
                    widthProperty.SetValue(shimmer, 42.0);
                    window = new Window { Content = shimmer, ShowActivated = false };
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Border sheen = Assert.IsType<Border>(shimmer.Template.FindName("PART_Sheen", shimmer));
                    Border placeholder = Assert.IsType<Border>(shimmer.Template.FindName("PART_Placeholder", shimmer));
                    LinearGradientBrush brush = Assert.IsType<LinearGradientBrush>(sheen.Background);
                    TranslateTransform highlight = Assert.IsType<TranslateTransform>(shimmer.Template.FindName("PART_Highlight", shimmer));
                    Assert.Equal(BrushMappingMode.Absolute, brush.MappingMode);
                    Assert.Equal(42, brush.EndPoint.X);
                    Assert.True(highlight.HasAnimatedProperties);

                    shimmer.Width = 300;
                    widthProperty.SetValue(shimmer, 64.0);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.True(sheen.ActualWidth >= 299);
                    Assert.Equal(64, brush.EndPoint.X);
                    Assert.True(highlight.HasAnimatedProperties);

                    shimmer.IsActive = false;
                    Assert.True(await WaitUntilAsync(window.Dispatcher, 3000,
                        () => placeholder.Visibility is Visibility.Collapsed).ConfigureAwait(true));
                    Assert.Equal(Visibility.Collapsed, sheen.Visibility);
                    Assert.False(highlight.HasAnimatedProperties);

                    // Re-enter loading at the same size after the placeholder had no layout width.
                    shimmer.IsActive = true;
                    Assert.True(await WaitUntilAsync(window.Dispatcher, 3000,
                        () => highlight.HasAnimatedProperties && sheen.Visibility is Visibility.Visible).ConfigureAwait(true));
                }
                finally
                {
                    Helpers.MotionHelper.OverrideIsMotionEnabled = null;
                    if (window is not null)
                    {
                        VisualTree.CloseWindowAndDrain(window);
                    }
                }
            });
        }

        /// <summary>
        /// Shimmer coerces invalid animation settings and stays static when motion is reduced.
        /// </summary>
        [Fact]
        public Task InvalidAnimationSettingsAreCoercedAndReducedMotionRemainsStaticAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Window? window = null;
                try
                {
                    Helpers.MotionHelper.OverrideIsMotionEnabled = false;
                    Controls.Shimmer shimmer = new() { Width = 72, Height = 72 };
                    RequireProperty(shimmer, "CornerRadius").SetValue(shimmer, new CornerRadius(36));
                    RequireProperty(shimmer, "ShimmerWidth").SetValue(shimmer, double.NaN);
                    RequireProperty(shimmer, "ShimmerOpacity").SetValue(shimmer, double.PositiveInfinity);
                    RequireProperty(shimmer, "ShimmerDuration").SetValue(shimmer, TimeSpan.Zero);
                    window = new Window { Content = shimmer, ShowActivated = false };
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Border placeholder = Assert.IsType<Border>(shimmer.Template.FindName("PART_Placeholder", shimmer));
                    Border sheen = Assert.IsType<Border>(shimmer.Template.FindName("PART_Sheen", shimmer));
                    Assert.Equal(new CornerRadius(36), placeholder.CornerRadius);
                    double width = Assert.IsType<double>(RequireProperty(shimmer, "ShimmerWidth").GetValue(shimmer));
                    Assert.True(width > 0 && !double.IsInfinity(width) && !double.IsNaN(width));
                    Assert.InRange(Assert.IsType<double>(RequireProperty(shimmer, "ShimmerOpacity").GetValue(shimmer)), 0, 1);
                    Assert.True(Assert.IsType<TimeSpan>(RequireProperty(shimmer, "ShimmerDuration").GetValue(shimmer)) > TimeSpan.Zero);
                    Assert.Equal(Visibility.Visible, placeholder.Visibility);
                    Assert.Equal(Visibility.Collapsed, sheen.Visibility);
                }
                finally
                {
                    Helpers.MotionHelper.OverrideIsMotionEnabled = null;
                    if (window is not null)
                    {
                        VisualTree.CloseWindowAndDrain(window);
                    }
                }
            });
        }

        /// <summary>
        /// Unloading the shimmer stops the moving highlight.
        /// </summary>
        [Fact]
        public Task UnloadingStopsTheMovingHighlightAsync()
        {
            return WpfTestSta.RunOnStaAsync(static async () =>
            {
                Helpers.MotionHelper.OverrideIsMotionEnabled = true;
                Controls.Shimmer shimmer = new() { Width = 180, Height = 24 };
                Window window = new() { Content = shimmer, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    TranslateTransform highlight = Assert.IsType<TranslateTransform>(shimmer.Template.FindName("PART_Highlight", shimmer));
                    ContentPresenter content = Assert.IsType<ContentPresenter>(shimmer.Template.FindName("PART_Content", shimmer));
                    Border placeholder = Assert.IsType<Border>(shimmer.Template.FindName("PART_Placeholder", shimmer));
                    Assert.True(highlight.HasAnimatedProperties);

                    shimmer.Visibility = Visibility.Collapsed;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.False(highlight.HasAnimatedProperties);
                    Assert.False(content.HasAnimatedProperties);
                    Assert.False(placeholder.HasAnimatedProperties);
                    shimmer.Visibility = Visibility.Visible;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.True(highlight.HasAnimatedProperties);

                    shimmer.IsActive = false;
                    Assert.True(content.HasAnimatedProperties);
                    ControlTemplate template = shimmer.Template;
                    shimmer.Template = null;
                    _ = shimmer.ApplyTemplate();
                    shimmer.Template = template;
                    _ = shimmer.ApplyTemplate();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.False(highlight.HasAnimatedProperties);
                    Assert.False(content.HasAnimatedProperties);
                    Assert.False(placeholder.HasAnimatedProperties);

                    shimmer.IsActive = true;
                    TranslateTransform replacementHighlight = Assert.IsType<TranslateTransform>(shimmer.Template.FindName("PART_Highlight", shimmer));
                    Assert.True(await WaitUntilAsync(window.Dispatcher, 3000,
                        () => replacementHighlight.HasAnimatedProperties).ConfigureAwait(true));
                    window.Content = null;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.False(replacementHighlight.HasAnimatedProperties);
                    Assert.False(content.HasAnimatedProperties);
                    Assert.False(placeholder.HasAnimatedProperties);
                }
                finally
                {
                    Helpers.MotionHelper.OverrideIsMotionEnabled = null;
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// The loading placeholder reserves the space needed for the real content.
        /// </summary>
        [Fact]
        public Task LoadingPlaceholderReservesTheContentSizeAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.Shimmer shimmer = new()
                {
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Content = new TextBlock { Text = "Avery Chen - Product Design", FontSize = 20 },
                };
                StackPanel panel = new();
                _ = panel.Children.Add(shimmer);
                Window window = new() { Content = panel, Width = 420, Height = 160, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Size loadingSize = shimmer.RenderSize;
                    Assert.True(loadingSize.Width > 100);
                    Assert.True(loadingSize.Height > 12);

                    shimmer.IsActive = false;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Equal(loadingSize.Width, shimmer.ActualWidth, precision: 2);
                    Assert.Equal(loadingSize.Height, shimmer.ActualHeight, precision: 2);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        private static void SeekOpacityToMidpoint(UIElement element)
        {
            // WPF has no public getter for an applied animation clock. Seek the real fade
            // before reversing it, even if the renderer would skip every intermediate frame.
            Type storageType = Assert.IsType<Type>(typeof(AnimationClock).Assembly.GetType(
                "System.Windows.Media.Animation.AnimationStorage"), exactMatch: false);
            object? storage = storageType.GetMethod("GetStorage", BindingFlags.Static | BindingFlags.NonPublic)
                ?.Invoke(null, [element, UIElement.OpacityProperty]);
            Assert.NotNull(storage);
            object? clocks = storageType.GetField("_animationClocks", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(storage);
            Assert.NotNull(clocks);
            Assert.Equal(1, Assert.IsType<int>(clocks.GetType().GetProperty("Count")?.GetValue(clocks)));
            AnimationClock clock = Assert.IsType<AnimationClock>(clocks.GetType().GetProperty("Item")?.GetValue(clocks, [0]));
            TimeSpan midpoint = TimeSpan.FromTicks(clock.Timeline.Duration.TimeSpan.Ticks / 2);
            Assert.IsType<ClockController>(clock.Controller).SeekAlignedToLastTick(midpoint, TimeSeekOrigin.BeginTime);
        }

        private static PropertyInfo RequireProperty(Controls.Shimmer shimmer, string name)
        {
            PropertyInfo? property = shimmer.GetType().GetProperty(name);
            return Assert.IsType<PropertyInfo>(property, exactMatch: false);
        }
    }
}
