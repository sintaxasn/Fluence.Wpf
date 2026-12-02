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

using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests the native grid splitter grip across orientations and visual states.
    /// </summary>
    public sealed class GridSplitterStyleTests : IAsyncLifetime
    {
        /// <inheritdoc/>
        public ValueTask InitializeAsync()
        {
            return new ValueTask(WpfTestSta.RunOnStaAsync(static () => _ = TestApp.EnsureLibraryTheme()));
        }

        /// <inheritdoc/>
        public ValueTask DisposeAsync()
        {
            return new ValueTask(WpfTestSta.RunOnStaAsync(static () => _ = TestApp.EnsureLibraryTheme()));
        }

        /// <summary>
        /// Updates the native grip brush for theme changes and the disabled state.
        /// </summary>
        [Fact]
        public Task NativeGripBrushFollowsThemeAndDisabledStateAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Style style = Assert.IsType<Style>(WpfTestSta.CurrentApplication.TryFindResource("FluentGridSplitterStyle"));
                GridSplitter splitter = new() { Style = style, Width = 16, Height = 100 };
                Window window = new() { Content = splitter, Width = 100, Height = 180, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Border grip = Assert.IsType<Border>(splitter.Template.FindName("Grip", splitter));
                    ThemeTestHelpers.ApplyStandardThemeCycle(_ =>
                    {
                        WpfTestSta.DrainDispatcher(window.Dispatcher);
                        BrushAssert.AssertBrushColor(grip.Background, "ControlStrongFillColorDefaultBrush");
                        splitter.IsEnabled = false;
                        BrushAssert.AssertBrushColor(grip.Background, "ControlStrongFillColorDisabledBrush");
                        splitter.IsEnabled = true;
                    });
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Orients the automatic grip to match the native splitter's resize direction.
        /// </summary>
        /// <param name="horizontal">The splitter's horizontal alignment.</param>
        /// <param name="vertical">The splitter's vertical alignment.</param>
        /// <param name="width">The arranged splitter width.</param>
        /// <param name="height">The arranged splitter height.</param>
        /// <param name="rows">Whether the automatic grip is expected to resize rows.</param>
        [Theory]
        [InlineData(HorizontalAlignment.Stretch, VerticalAlignment.Center, 160, 16, true)]
        [InlineData(HorizontalAlignment.Center, VerticalAlignment.Stretch, 16, 160, false)]
        [InlineData(HorizontalAlignment.Stretch, VerticalAlignment.Stretch, 160, 16, true)]
        [InlineData(HorizontalAlignment.Stretch, VerticalAlignment.Stretch, 16, 160, false)]
        public Task AutoGripFollowsNativeSplitterDirectionAsync(HorizontalAlignment horizontal, VerticalAlignment vertical, double width, double height, bool rows)
        {
            return WpfTestSta.RunOnStaAsync(() =>
            {
                Style style = Assert.IsType<Style>(WpfTestSta.CurrentApplication.TryFindResource("FluentGridSplitterStyle"));
                GridSplitter splitter = new() { Style = style, HorizontalAlignment = horizontal, VerticalAlignment = vertical, Width = width, Height = height };
                Grid grid = new() { Children = { splitter } };
                Size size = new(width, height);
                grid.Measure(size);
                grid.Arrange(new Rect(size));
                grid.UpdateLayout();
                WpfTestSta.DrainDispatcher(splitter.Dispatcher);
                Border grip = Assert.IsType<Border>(splitter.Template.FindName("Grip", splitter));

                Assert.Equal(GridResizeDirection.Auto, splitter.ResizeDirection);
                Assert.Equal(2.0, rows ? grip.Height : grip.Width);
                Assert.True(double.IsNaN(rows ? grip.Width : grip.Height));
            });
        }

        /// <summary>
        /// Preserves native row resizing, preview and keyboard focus on a styled splitter.
        /// </summary>
        [Fact]
        public Task NativeSplitterStyleAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Style style = Assert.IsType<Style>(WpfTestSta.CurrentApplication.TryFindResource("FluentGridSplitterStyle"));
                GridSplitter splitter = new() { Style = style, ResizeDirection = GridResizeDirection.Rows, ShowsPreview = true };
                _ = splitter.ApplyTemplate();
                Assert.Equal(GridResizeDirection.Rows, splitter.ResizeDirection);
                Assert.True(splitter.ShowsPreview);
                Assert.True(splitter.Focusable);
                Assert.NotNull(splitter.FocusVisualStyle);
                _ = Assert.IsType<Brush>(WpfTestSta.CurrentApplication.TryFindResource("TextFillColorSecondaryBrush"), exactMatch: false);
            });
        }
    }
}
