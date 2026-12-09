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
using System.Windows.Input;
using System.Windows.Media;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests selection and appearance of a segmented selector bar.
    /// </summary>
    public sealed class SelectorBarSegmentedTests : IClassFixture<LightThemeFixture>
    {
        private static readonly string[] SegmentLabels = ["A", "B", "C"];

        /// <summary>
        /// Creates a test instance using the light-theme fixture shared by this class.
        /// </summary>
        /// <param name="fixture">The light-theme fixture shared by this test class.</param>
        public SelectorBarSegmentedTests(LightThemeFixture fixture)
        {
            _ = fixture;
        }

        /// <summary>
        /// A selected segment displays an inset, rounded selection plate.
        /// </summary>
        [Fact]
        public Task SegmentedSelectionUsesAnInsetRoundedPlateAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.SelectorBar bar = new()
                {
                    Style = Assert.IsType<Style>(WpfTestSta.CurrentApplication.TryFindResource("SegmentedSelectorBarStyle")),
                };
                _ = bar.Items.Add(new Controls.SelectorBarItem { Text = "List" });
                _ = bar.Items.Add(new Controls.SelectorBarItem { Text = "Grid" });
                _ = bar.Items.Add(new Controls.SelectorBarItem { Text = "Details" });
                bar.SelectedIndex = 0;
                Window window = new() { Content = bar, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Controls.SelectorBarItem selected = Assert.IsType<Controls.SelectorBarItem>(bar.ItemContainerGenerator.ContainerFromIndex(0));
                    Border plate = FindSegment(selected);

                    Assert.Equal(new Thickness(3), bar.Padding);
                    Assert.Equal(new Thickness(12, 8, 12, 8), selected.Padding);
                    Assert.Equal(new CornerRadius(6, 0, 0, 6), plate.CornerRadius);
                    Assert.Same(WpfTestSta.CurrentApplication.TryFindResource("SystemControlHighlightAccentBrush"), plate.Background);
                    Assert.Same(WpfTestSta.CurrentApplication.TryFindResource("PickerSelectedForegroundBrush"), selected.Foreground);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// The segmented styles join equally sized options into a group.
        /// </summary>
        /// <param name="styleKey">The resource key for the style.</param>
        /// <param name="vertical">Whether to use a vertical orientation.</param>
        /// <param name="flowDirection">The layout flow direction.</param>
        /// <param name="nextDirection">The requested keyboard focus direction.</param>
        [Theory]
        [InlineData("SegmentedSelectorBarStyle", false, FlowDirection.LeftToRight, FocusNavigationDirection.Right)]
        [InlineData("SegmentedSelectorBarStyle", false, FlowDirection.RightToLeft, FocusNavigationDirection.Left)]
        [InlineData("VerticalSegmentedSelectorBarStyle", true, FlowDirection.LeftToRight, FocusNavigationDirection.Down)]
        public Task SegmentedStylesUseUniformJoinedGroupsAsync(
            string styleKey,
            bool vertical,
            FlowDirection flowDirection,
            FocusNavigationDirection nextDirection)
        {
            return WpfTestSta.RunOnStaAsync(() =>
            {
                Controls.SelectorBar bar = new()
                {
                    Style = Assert.IsType<Style>(WpfTestSta.CurrentApplication.TryFindResource(styleKey)),
                    FlowDirection = flowDirection,
                    ItemsSource = SegmentLabels,
                    SelectedIndex = 1,
                };
                Window window = new() { Content = bar, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    UniformGrid panel = Assert.Single(WpfTestSta.FindVisualDescendants<UniformGrid>(bar));
                    Assert.Equal(1, vertical ? panel.Columns : panel.Rows);
                    Assert.Equal("B", bar.SelectedItem);
                    Assert.Equal(SelectionMode.Single, bar.SelectionMode);

                    Controls.SelectorBarItem first = Assert.IsType<Controls.SelectorBarItem>(bar.ItemContainerGenerator.ContainerFromIndex(0));
                    Controls.SelectorBarItem middle = Assert.IsType<Controls.SelectorBarItem>(bar.ItemContainerGenerator.ContainerFromIndex(1));
                    Controls.SelectorBarItem last = Assert.IsType<Controls.SelectorBarItem>(bar.ItemContainerGenerator.ContainerFromIndex(2));
                    Border start = FindSegment(first);
                    Border center = FindSegment(middle);
                    Border end = FindSegment(last);
                    CornerRadius leading = vertical ? new CornerRadius(6, 6, 0, 0) : new CornerRadius(6, 0, 0, 6);
                    CornerRadius trailing = vertical ? new CornerRadius(0, 0, 6, 6) : new CornerRadius(0, 6, 6, 0);
                    Thickness joined = vertical ? new Thickness(0, 1, 0, 0) : new Thickness(1, 0, 0, 0);

                    Assert.Equal(leading, start.CornerRadius);
                    Assert.Equal(default, center.CornerRadius);
                    Assert.Equal(trailing, end.CornerRadius);
                    Assert.Equal(default, start.BorderThickness);
                    Assert.Equal(joined, center.BorderThickness);
                    Assert.Equal(joined, end.BorderThickness);

                    if (flowDirection is FlowDirection.RightToLeft)
                    {
                        GeneralTransform transform = start.TransformToAncestor(window);
                        Assert.True(transform.Transform(default).X > transform.Transform(new Point(start.ActualWidth, 0)).X);
                    }

                    middle.IsEnabled = false;
                    Assert.Same(last, first.PredictFocus(nextDirection));
                    bar.SelectedItem = "C";
                    Assert.False(middle.IsSelected);
                    Assert.True(last.IsSelected);

                    // Hidden segments reserve a cell, so visible segments on both sides end
                    // their runs. Collapsed segments leave no gap.
                    middle.Visibility = Visibility.Hidden;
                    window.UpdateLayout();
                    Assert.Equal(new CornerRadius(6), start.CornerRadius);
                    Assert.Equal(new CornerRadius(6), end.CornerRadius);
                    Assert.Equal(default, end.BorderThickness);

                    middle.Visibility = Visibility.Collapsed;
                    window.UpdateLayout();
                    Assert.Equal(leading, start.CornerRadius);
                    Assert.Equal(trailing, end.CornerRadius);
                    Assert.Equal(joined, end.BorderThickness);

                    first.Visibility = Visibility.Collapsed;
                    window.UpdateLayout();
                    Assert.Equal(new CornerRadius(6), end.CornerRadius);
                    Assert.Equal(default, end.BorderThickness);

                    middle.Visibility = Visibility.Visible;
                    window.UpdateLayout();
                    Assert.Equal(leading, center.CornerRadius);
                    Assert.Equal(default, center.BorderThickness);
                    Assert.Equal(trailing, end.CornerRadius);
                    Assert.Equal(joined, end.BorderThickness);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        private static Border FindSegment(Controls.SelectorBarItem item)
        {
            return Assert.IsType<Border>(item.Template.FindName("PART_Segment", item));
        }
    }
}
