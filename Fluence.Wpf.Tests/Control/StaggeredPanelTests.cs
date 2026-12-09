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
    /// Tests item placement and column sizing in a staggered layout.
    /// </summary>
    public sealed class StaggeredPanelTests
    {
        /// <summary>
        /// Children fill the shortest column with consistent tie-breaking and no trailing gap.
        /// </summary>
        [Fact]
        public Task ChildrenFillShortestColumnWithStableTiesAndNoTrailingGapAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Border first = new() { Height = 35 };
                Border skipped = new() { Height = 300, Visibility = Visibility.Collapsed };
                Border second = new() { Height = 20 };
                Border third = new() { Height = 15 };
                Border fourth = new() { Height = 20 };
                Controls.StaggeredPanel panel = new()
                {
                    DesiredColumnWidth = 50,
                    ColumnSpacing = 6,
                    RowSpacing = 5,
                    Children = { first, skipped, second, third, fourth },
                };

                panel.Measure(new Size(106, 100));
                Assert.Equal(new Size(106, 60), panel.DesiredSize);
                panel.Arrange(new Rect(0, 0, 106, 100));
                Assert.Equal(new Rect(0, 0, 50, 35), LayoutInformation.GetLayoutSlot(first));
                Assert.Equal(new Rect(56, 0, 50, 20), LayoutInformation.GetLayoutSlot(second));
                Assert.Equal(new Rect(56, 25, 50, 15), LayoutInformation.GetLayoutSlot(third));
                Assert.Equal(new Rect(0, 40, 50, 20), LayoutInformation.GetLayoutSlot(fourth));

                panel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                Assert.Equal(new Size(50, 105), panel.DesiredSize);
                panel.Measure(new Size(53, 120));
                panel.Arrange(new Rect(0, 0, 53, 120));
                Assert.Equal(new Rect(0, 40, 53, 20), LayoutInformation.GetLayoutSlot(second));
                _ = Assert.Throws<ArgumentException>(() => panel.DesiredColumnWidth = 0.0);
                _ = Assert.Throws<ArgumentException>(() => panel.ColumnSpacing = double.NaN);
            });
        }

        /// <summary>
        /// The first staggered column starts on the leading side for the current flow direction.
        /// </summary>
        [Fact]
        public Task FirstColumnAppearsOnTheLogicalLeadingSideAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Border first = new() { Height = 20 };
                Border second = new() { Height = 20 };
                Controls.StaggeredPanel panel = new()
                {
                    DesiredColumnWidth = 50,
                    ColumnSpacing = 6,
                    FlowDirection = FlowDirection.RightToLeft,
                    Children = { first, second },
                };
                Grid host = new() { Children = { panel } };
                host.Measure(new Size(106, 60));
                host.Arrange(new Rect(0, 0, 106, 60));
                Point firstCenter = first.TranslatePoint(new Point(25, 0), host);
                Point secondCenter = second.TranslatePoint(new Point(25, 0), host);
                Assert.True(firstCenter.X > secondCenter.X);
            });
        }

        /// <summary>
        /// Collapsed children create no empty columns in a staggered layout.
        /// </summary>
        [Fact]
        public Task CollapsedChildrenDoNotCreateEmptyColumnsAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Border collapsed = new() { Height = 40, Visibility = Visibility.Collapsed };
                Border visible = new() { Height = 20 };
                Controls.StaggeredPanel panel = new()
                {
                    DesiredColumnWidth = 50,
                    ColumnSpacing = 6,
                    Children = { collapsed, visible },
                };

                panel.Measure(new Size(106, 60));
                panel.Arrange(new Rect(0, 0, 106, 60));
                Assert.Equal(new Rect(0, 0, 106, 20), LayoutInformation.GetLayoutSlot(visible));

                visible.Visibility = Visibility.Collapsed;
                panel.Measure(new Size(106, 60));
                Assert.Equal(new Size(0, 0), panel.DesiredSize);
            });
        }
    }
}
