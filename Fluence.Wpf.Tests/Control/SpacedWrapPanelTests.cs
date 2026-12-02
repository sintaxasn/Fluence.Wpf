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
using System.Windows.Controls.Primitives;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests wrapping and spacing of panel children.
    /// </summary>
    public sealed class SpacedWrapPanelTests
    {
        /// <summary>
        /// A horizontal wrap skips collapsed children and stretches the last child on each line.
        /// </summary>
        [Fact]
        public Task HorizontalWrapSkipsCollapsedChildrenAndStretchesEachLineEndAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Border first = new() { Width = 30, Height = 10 };
                Border hidden = new() { Width = 90, Visibility = Visibility.Collapsed };
                Border second = new() { MinWidth = 30, Height = 14 };
                Border third = new() { MinWidth = 30, Height = 10 };
                Controls.SpacedWrapPanel panel = new()
                {
                    Padding = new Thickness(4),
                    HorizontalSpacing = 6,
                    VerticalSpacing = 5,
                    StretchMode = WrapPanelStretchMode.Last,
                    Children = { first, hidden, second, third },
                };

                panel.Measure(new Size(100, 100));
                Assert.Equal(new Size(74, 37), panel.DesiredSize);
                panel.Arrange(new Rect(0, 0, 100, 100));
                Assert.Equal(new Rect(4, 4, 30, 14), LayoutInformation.GetLayoutSlot(first));
                Assert.Equal(new Rect(40, 4, 56, 14), LayoutInformation.GetLayoutSlot(second));
                Assert.Equal(new Rect(4, 23, 92, 10), LayoutInformation.GetLayoutSlot(third));

                panel.Arrange(new Rect(0, 0, 112, 100));
                Assert.Equal(new Rect(76, 4, 32, 14), LayoutInformation.GetLayoutSlot(third));
            });
        }

        /// <summary>
        /// Unbounded vertical measurement and an oversized first child produce no empty leading line.
        /// </summary>
        [Fact]
        public Task InfiniteVerticalMeasureAndOversizedFirstChildHaveNoEmptyLineAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Border first = new() { Height = 80, Width = 8 };
                Border second = new() { Height = 20, Width = 12 };
                Controls.SpacedWrapPanel panel = new()
                {
                    Orientation = Orientation.Vertical,
                    Padding = new Thickness(2),
                    HorizontalSpacing = 3,
                    VerticalSpacing = 5,
                    Children = { first, second },
                };

                panel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                Assert.Equal(new Size(16, 109), panel.DesiredSize);

                panel.Measure(new Size(30, 55));
                panel.Arrange(new Rect(0, 0, 30, 55));
                Rect firstSlot = LayoutInformation.GetLayoutSlot(first);
                Rect secondSlot = LayoutInformation.GetLayoutSlot(second);
                Assert.Equal(2.0, firstSlot.X);
                Assert.Equal(2.0, firstSlot.Y);
                Assert.True(secondSlot.X > firstSlot.X);
                Assert.Equal(2.0, secondSlot.Y);

                panel.Children.Clear();
                panel.Measure(new Size(30, 55));
                Assert.Equal(new Size(4, 4), panel.DesiredSize);
            });
        }
    }
}
