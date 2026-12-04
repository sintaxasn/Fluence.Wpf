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
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests layout constraints among sibling elements in a relative panel.
    /// </summary>
    public sealed class RelativePanelTests
    {
        /// <summary>
        /// Resizing the panel repositions children anchored to an edge or sibling.
        /// </summary>
        [Fact]
        public Task ArrangesPanelEdgesAndSiblingAnchorsAfterResizeAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Border anchor = new() { Width = 40, Height = 20 };
                Border follower = new() { Width = 20, Height = 12 };
                Border strip = new() { Height = 15 };
                Border centered = new() { Width = 18, Height = 10 };
                Controls.RelativePanel panel = new() { Children = { follower, strip, anchor, centered } };
                Controls.RelativePanel.SetAlignLeftWithPanel(anchor, value: true);
                Controls.RelativePanel.SetAlignTopWithPanel(anchor, value: true);
                Controls.RelativePanel.SetRightOf(follower, anchor);
                Controls.RelativePanel.SetAlignVerticalCenterWith(follower, anchor);
                Controls.RelativePanel.SetBelow(strip, anchor);
                Controls.RelativePanel.SetAlignLeftWith(strip, anchor);
                Controls.RelativePanel.SetAlignRightWithPanel(strip, value: true);
                Controls.RelativePanel.SetAlignHorizontalCenterWithPanel(centered, value: true);
                Controls.RelativePanel.SetAlignBottomWithPanel(centered, value: true);

                panel.Measure(new Size(120, 100));
                panel.Arrange(new Rect(0, 0, 120, 100));
                Assert.Equal(new Rect(0, 0, 40, 20), LayoutInformation.GetLayoutSlot(anchor));
                Assert.Equal(new Rect(40, 4, 20, 12), LayoutInformation.GetLayoutSlot(follower));
                Assert.Equal(new Rect(0, 20, 120, 15), LayoutInformation.GetLayoutSlot(strip));
                Assert.Equal(new Rect(51, 90, 18, 10), LayoutInformation.GetLayoutSlot(centered));

                anchor.Width = 55;
                panel.Measure(new Size(140, 100));
                panel.Arrange(new Rect(0, 0, 140, 100));
                Assert.Equal(new Rect(55, 4, 20, 12), LayoutInformation.GetLayoutSlot(follower));
                Assert.Equal(new Rect(0, 20, 140, 15), LayoutInformation.GetLayoutSlot(strip));
                Assert.Equal(new Rect(61, 90, 18, 10), LayoutInformation.GetLayoutSlot(centered));

                anchor.Visibility = Visibility.Collapsed;
                panel.Measure(new Size(141, 100));
                panel.Arrange(new Rect(0, 0, 141, 100));
                Assert.Equal(0.0, LayoutInformation.GetLayoutSlot(follower).X);
                Assert.Equal(0.0, LayoutInformation.GetLayoutSlot(strip).Y);
            });
        }

        /// <summary>
        /// Unbounded measure returns a finite size and independent horizontal and vertical constraints can coexist.
        /// </summary>
        [Fact]
        public Task InfiniteMeasureIsFiniteAndCrossAxisConstraintsDoNotCreateCyclesAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Border first = new() { Width = 30, Height = 16 };
                Border second = new() { Width = 20, Height = 10 };
                Controls.RelativePanel panel = new() { Children = { first, second } };
                Controls.RelativePanel.SetLeftOf(first, second);
                Controls.RelativePanel.SetBelow(second, first);

                panel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                Assert.Equal(new Size(50, 26), panel.DesiredSize);
                panel.Arrange(new Rect(0, 0, 100, 100));
                Assert.Equal(new Rect(0, 0, 30, 16), LayoutInformation.GetLayoutSlot(first));
                Assert.Equal(new Rect(30, 16, 20, 10), LayoutInformation.GetLayoutSlot(second));
            });
        }

        /// <summary>
        /// A child wraps in the space to its sibling's right and the dependent child below is remeasured.
        /// </summary>
        [Fact]
        public Task WrapsToTheRightOfASiblingAndRemeasuresTheChildBelowAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Border anchor = new() { Width = 80, Height = 10 };
                TextBlock wrapping = new() { Text = "One two three four five six", FontSize = 14, TextWrapping = TextWrapping.Wrap };
                Border below = new() { Width = 10, Height = 180 };
                Controls.RelativePanel panel = new() { Children = { below, wrapping, anchor } };
                Controls.RelativePanel.SetAlignLeftWithPanel(anchor, value: true);
                Controls.RelativePanel.SetRightOf(wrapping, anchor);
                Controls.RelativePanel.SetBelow(below, wrapping);
                Size viewport = new(120, 180);

                panel.Measure(viewport);
                panel.Arrange(new Rect(viewport));
                Rect wrapSlot = LayoutInformation.GetLayoutSlot(wrapping);
                Rect belowSlot = LayoutInformation.GetLayoutSlot(below);
                Assert.Equal(80.0, wrapSlot.X);
                Assert.InRange(wrapSlot.Width, 1.0, 40.0);
                Assert.Equal(wrapSlot.Bottom, belowSlot.Y);
                Assert.Equal(viewport.Height - wrapSlot.Height, below.DesiredSize.Height);

                panel.Measure(new Size(viewport.Width, double.PositiveInfinity));
                Assert.Equal(wrapSlot.Height, wrapping.DesiredSize.Height, precision: 5);
                Assert.Equal(180, below.DesiredSize.Height);
                Assert.Equal(wrapSlot.Height + 180, panel.DesiredSize.Height, precision: 5);
                panel.Arrange(new Rect(panel.DesiredSize));
                Assert.Equal(wrapSlot.Bottom, LayoutInformation.GetLayoutSlot(below).Y, precision: 5);

                anchor.Width = 0;
                panel.InvalidateMeasure();
                panel.Measure(viewport);
                panel.Arrange(new Rect(viewport));
                Rect expandedSlot = LayoutInformation.GetLayoutSlot(wrapping);
                Assert.Equal(0.0, expandedSlot.X);
                Assert.True(expandedSlot.Height < wrapSlot.Height);
                Assert.Equal(viewport.Height - expandedSlot.Height, below.DesiredSize.Height);
                Assert.Equal(expandedSlot.Bottom, LayoutInformation.GetLayoutSlot(below).Y);
            });
        }

        /// <summary>
        /// An end-aligned sibling limits the space available to the preceding child.
        /// </summary>
        [Fact]
        public Task MeasuresInTheRemainingSpaceBeforeAnEndAlignedSiblingAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Border anchor = new() { Width = 80, Height = 65 };
                Border before = new() { Width = 100, Height = 100 };
                Controls.RelativePanel panel = new() { Children = { before, anchor } };
                Controls.RelativePanel.SetAlignRightWithPanel(anchor, value: true);
                Controls.RelativePanel.SetAlignBottomWithPanel(anchor, value: true);
                Controls.RelativePanel.SetLeftOf(before, anchor);
                Controls.RelativePanel.SetAbove(before, anchor);
                Size viewport = new(120, 100);

                panel.Measure(viewport);
                panel.Arrange(new Rect(viewport));

                Assert.Equal(new Size(40, 35), before.DesiredSize);
                Assert.Equal(new Rect(0, 0, 40, 35), LayoutInformation.GetLayoutSlot(before));
                Assert.Equal(new Rect(40, 35, 80, 65), LayoutInformation.GetLayoutSlot(anchor));
            });
        }

        /// <summary>
        /// Opposing sibling anchors reserve the children's intrinsic span.
        /// </summary>
        [Fact]
        public Task OpposingSiblingAnchorsReserveTheirIntrinsicSpanAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Border leading = new() { Width = 30, Height = 10 };
                Border trailing = new() { Width = 30, Height = 10 };
                Border middle = new() { Width = 100, Height = 10 };
                Controls.RelativePanel panel = new() { Children = { middle, trailing, leading } };
                Controls.RelativePanel.SetAlignLeftWithPanel(leading, value: true);
                Controls.RelativePanel.SetAlignRightWithPanel(trailing, value: true);
                Controls.RelativePanel.SetRightOf(middle, leading);
                Controls.RelativePanel.SetLeftOf(middle, trailing);

                foreach (double width in new[] { 200.0, double.PositiveInfinity })
                {
                    panel.Measure(new Size(width, 40));
                    Assert.Equal(new Size(160, 10), panel.DesiredSize);
                    Assert.Equal(new Size(100, 10), middle.DesiredSize);
                    panel.Arrange(new Rect(panel.DesiredSize));
                    Assert.Equal(new Rect(0, 0, 30, 10), LayoutInformation.GetLayoutSlot(leading));
                    Assert.Equal(new Rect(30, 0, 100, 10), LayoutInformation.GetLayoutSlot(middle));
                    Assert.Equal(new Rect(130, 0, 30, 10), LayoutInformation.GetLayoutSlot(trailing));
                }

                Border fixedEdges = new() { Width = 40, Height = 10 };
                TextBlock text = new() { Text = "One two three four five six", FontSize = 14, TextWrapping = TextWrapping.Wrap };
                text.Measure(new Size(40, double.PositiveInfinity));
                double expectedHeight = text.DesiredSize.Height;
                Controls.RelativePanel fixedSpan = new() { Children = { text, fixedEdges } };
                Controls.RelativePanel.SetAlignLeftWith(text, fixedEdges);
                Controls.RelativePanel.SetAlignRightWith(text, fixedEdges);
                Controls.RelativePanel.SetBelow(text, fixedEdges);
                fixedSpan.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                Assert.Equal(expectedHeight + fixedEdges.DesiredSize.Height, fixedSpan.DesiredSize.Height, precision: 5);
                Assert.Equal(expectedHeight, text.DesiredSize.Height, precision: 5);
            });
        }

        /// <summary>
        /// The panel rejects external targets and cycles and applies precedence to conflicting left constraints.
        /// </summary>
        [Fact]
        public Task RejectsOutsideTargetsAndCyclesAndResolvesConflictingLeftConstraintsAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Border first = new() { Width = 20, Height = 10 };
                Border second = new() { Width = 10, Height = 10 };
                Controls.RelativePanel panel = new() { Children = { first, second } };
                Controls.RelativePanel.SetRightOf(first, new Border());
                _ = Assert.Throws<InvalidOperationException>(() => panel.Measure(new Size(100, 50)));

                Controls.RelativePanel.SetRightOf(first, second);
                Controls.RelativePanel.SetRightOf(second, first);
                _ = Assert.Throws<InvalidOperationException>(() => panel.Measure(new Size(101, 50)));

                Controls.RelativePanel.SetAlignLeftWithPanel(first, value: true);
                panel.Measure(new Size(102, 50));
                panel.Arrange(new Rect(0, 0, 102, 50));
                Assert.Equal(0.0, LayoutInformation.GetLayoutSlot(first).X);
                Assert.Equal(20.0, LayoutInformation.GetLayoutSlot(second).X);
            });
        }

        /// <summary>
        /// Horizontal positioning follows the panel's flow direction.
        /// </summary>
        [Fact]
        public Task HorizontalRelationsMirrorWithNativeFlowDirectionAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Border anchor = new() { Width = 20, Height = 20 };
                Border adjacent = new() { Width = 15, Height = 20 };
                Controls.RelativePanel panel = new() { FlowDirection = FlowDirection.RightToLeft, Children = { anchor, adjacent } };
                Controls.RelativePanel.SetAlignLeftWithPanel(anchor, value: true);
                Controls.RelativePanel.SetRightOf(adjacent, anchor);
                Grid parent = new() { Children = { panel } };
                parent.Measure(new Size(100, 50));
                parent.Arrange(new Rect(0, 0, 100, 50));

                Assert.True(anchor.TranslatePoint(new Point(10, 0), parent).X >
                    adjacent.TranslatePoint(new Point(7.5, 0), parent).X);
            });
        }
    }
}
