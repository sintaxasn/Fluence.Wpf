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
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Fluence.Wpf.Demo.Pages;
using Fluence.Wpf.Helpers;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;
using static Fluence.Wpf.Tests.Infrastructure.DispatcherWaits;
using static Fluence.Wpf.Tests.Infrastructure.VisualTree;

namespace Fluence.Wpf.Tests.Gallery.Pages
{
    /// <summary>
    /// Tests smooth scrolling in gallery samples.
    /// </summary>
    public sealed class GallerySmoothScrollingTests : IAsyncLifetime
    {
        /// <inheritdoc/>
        public ValueTask InitializeAsync()
        {
            return new ValueTask(WpfTestSta.RunOnStaAsync(static () => _ = TestApp.EnsureDemoTheme()));
        }

        /// <inheritdoc/>
        public ValueTask DisposeAsync()
        {
            return new ValueTask(WpfTestSta.RunOnStaAsync(static () =>
            {
                MotionHelper.OverrideIsMotionEnabled = null;
                _ = TestApp.EnsureLibraryTheme();
            }));
        }

        /// <summary>
        /// Rapid wheel input and external scroll requests both reach their requested offsets in the gallery viewer.
        /// </summary>
        /// <param name="colorsPage">True selects the Colors page, and false selects the Data page.</param>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public Task GalleryWheelBurstAndExternalScrollReachRequestedOffsetsAsync(bool colorsPage)
        {
            return WpfTestSta.RunOnStaAsync(async () =>
            {
                MotionHelper.OverrideIsMotionEnabled = true;
                Page page = colorsPage ? new GalleryColorsPage() : new GalleryDataPage();
                Window window = DemoTestHost.CreateHostWindow(page);
                try
                {
                    Controls.SmoothScrollViewer viewer = Assert.IsType<Controls.SmoothScrollViewer>(FindVisualChild<Controls.SmoothScrollViewer>(page));
                    Assert.True(viewer.ScrollableHeight > 288);
                    viewer.ScrollDuration = new Duration(TimeSpan.FromMilliseconds(100));

                    FrameworkElement content = Assert.IsType<FrameworkElement>(viewer.Content, exactMatch: false);
                    Rect contentBounds = content.TransformToAncestor(page).TransformBounds(new Rect(content.RenderSize));
                    Assert.True(contentBounds.Left > 0 && contentBounds.Right < page.ActualWidth, "The page should leave a gutter on each side of the scrolling content.");
                    double gutterY = viewer.TranslatePoint(new Point(0, viewer.ActualHeight / 2), page).Y;
                    Point leftGutter = page.TranslatePoint(new Point(contentBounds.Left / 2, gutterY), window);
                    Point rightGutter = page.TranslatePoint(new Point((contentBounds.Right + page.ActualWidth) / 2, gutterY), window);

                    ModifierKeys modifiersAtWheel = Keyboard.Modifiers;
                    for (int index = 0; index < 2; index++)
                    {
                        RaiseWheelAt(window, viewer, leftGutter, -120);
                        RaiseWheelAt(window, viewer, rightGutter, -120);
                    }

                    bool reachedWheelTarget = await WaitUntilAsync(window.Dispatcher, 2000,
                        () => Math.Abs(viewer.VerticalOffset - 288) < 0.01).ConfigureAwait(true);
                    Assert.True(reachedWheelTarget, string.Format(CultureInfo.InvariantCulture,
                        "Wheel burst did not reach 288: vertical={0}, horizontal={1}, scrollableHeight={2}, modifiersAtWheel={3}, modifiersNow={4}.",
                        viewer.VerticalOffset, viewer.HorizontalOffset, viewer.ScrollableHeight, modifiersAtWheel, Keyboard.Modifiers));
                    viewer.ScrollToVerticalOffset(100);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Equal(100, viewer.VerticalOffset);
                    RaiseWheelAt(window, viewer, leftGutter, -120);
                    Assert.True(await WaitUntilAsync(window.Dispatcher, 2000,
                        () => Math.Abs(viewer.VerticalOffset - 172) < 0.01).ConfigureAwait(true));

                    RaiseWheelAt(window, viewer, rightGutter, 120);
                    RaiseWheelAt(window, viewer, leftGutter, 120);
                    Assert.True(await WaitUntilAsync(window.Dispatcher, 2000,
                        () => Math.Abs(viewer.VerticalOffset - 28) < 0.01).ConfigureAwait(true));
                }
                finally
                {
                    DemoTestHost.CloseWindow(window);
                }
            });
        }

        private static void RaiseWheelAt(Window window, Controls.SmoothScrollViewer viewer, Point point, int delta)
        {
            UIElement hit = Assert.IsType<UIElement>(window.InputHitTest(point), exactMatch: false);
            Assert.True(ReferenceEquals(hit, viewer) || viewer.IsAncestorOf(hit), string.Format(CultureInfo.InvariantCulture,
                "The page scroll viewer should receive wheel input at gutter point {0}. Hit {1}.", point, hit.GetType().Name));

            MouseWheelEventArgs wheel = new(Mouse.PrimaryDevice, 0, delta) { RoutedEvent = Mouse.MouseWheelEvent };
            hit.RaiseEvent(wheel);
            Assert.True(wheel.Handled, "The page scroll viewer should handle the gutter wheel input.");
        }
    }
}
