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

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Input;
using Fluence.Wpf.Demo;
using Fluence.Wpf.Demo.Pages;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Gallery.Pages
{
    /// <summary>
    /// Covers <see cref="GalleryDataGridPage"/>: three DataGrid samples and the catalog entry.
    /// </summary>
    public sealed class GalleryDataGridPageTests : IAsyncLifetime
    {
        private static readonly (double Width, bool Stacked, bool Scrolls)[] EditingPageLayouts =
        [
            (880, false, false),
            (704, true, false),
            (640, true, false),
            (512, true, true),
            (880, false, false),
        ];

        /// <inheritdoc/>
        public ValueTask InitializeAsync()
        {
            return new ValueTask(WpfTestSta.RunOnStaAsync(static () => _ = TestApp.EnsureDemoTheme()));
        }

        /// <inheritdoc/>
        public ValueTask DisposeAsync()
        {
            return default;
        }

        /// <summary>
        /// The Data Grid page shows a populated basic grid, a grouped grid and an editable grid.
        /// </summary>
        [Fact]
        public Task GalleryDataGridPage_RendersThreePopulatedGridsAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                GalleryDataGridPage page = new();
                Window window = DemoTestHost.CreateHostWindow(page);

                try
                {
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    List<DemoSampleControl> samples = [.. DemoTestHost.FindVisualChildren<DemoSampleControl>(page)];
                    Assert.Equal(3, samples.Count);

                    List<Controls.DataGrid> grids = [.. DemoTestHost.FindVisualChildren<Controls.DataGrid>(page)];
                    Assert.Equal(3, grids.Count);
                    Assert.Equal(1000, grids[0].Items.Count);
                    Assert.True(grids[1].IsGrouping, "The second sample groups its rows.");
                    Assert.True(grids[2].Items.Count > 0, "The editing sample starts with rows.");

                    Controls.DataGrid editableGrid = grids[2];
                    DataGridSampleItem row = Assert.IsType<DataGridSampleItem>(editableGrid.Items[0]);
                    DataGridColumn ratingColumn = Assert.Single(editableGrid.Columns, static column => string.Equals(column.Header as string, "Rating", System.StringComparison.Ordinal));
                    editableGrid.ScrollIntoView(row, ratingColumn);
                    editableGrid.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    Controls.RatingControl rating = Assert.Single(DemoTestHost.FindVisualChildren<Controls.RatingControl>(ratingColumn.GetCellContent(row)));
                    Assert.False(rating.IsReadOnly);
                    AutomationPeer? peer = UIElementAutomationPeer.CreatePeerForElement(rating);
                    Assert.NotNull(peer);
                    IRangeValueProvider editor = Assert.IsType<IRangeValueProvider>(peer.GetPattern(PatternInterface.RangeValue), exactMatch: false);
                    double updatedRating = row.Rating > 3.5 ? 3 : 4;
                    editor.SetValue(updatedRating);
                    Assert.Equal(updatedRating, row.Rating);
                    TextBlock output = Assert.IsType<TextBlock>(page.FindName("EditResultText"));
                    Assert.Equal(row.Name + " rating: " + row.Rating.ToString(System.Globalization.CultureInfo.CurrentCulture), output.Text);

                    // Exercise the star control's own keyboard input path as well as its automation pattern.
                    _ = rating.Focus();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    PresentationSource source = Assert.IsType<PresentationSource>(PresentationSource.FromVisual(rating), exactMatch: false);
                    rating.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.Right)
                    {
                        RoutedEvent = Keyboard.KeyDownEvent,
                    });
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Equal(updatedRating + 1, row.Rating);
                    Assert.Equal(row.Name + " rating: " + row.Rating.ToString(System.Globalization.CultureInfo.CurrentCulture), output.Text);
                }
                finally
                {
                    DemoTestHost.CloseWindow(window);
                }
            });
        }

        /// <summary>
        /// The editing grid keeps its columns usable at each tested width and displays edit feedback in the options rail.
        /// </summary>
        [Fact]
        public Task GalleryDataGridPage_EditingGrid_FitsColumnsWithOutputInOptionsRailAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                MainWindow window = DemoTestHost.CreateShownMainWindow();

                try
                {
                    window.NavigateTo("data grid");
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    GalleryDataGridPage page = Assert.Single(DemoTestHost.FindVisualChildren<GalleryDataGridPage>(window));
                    DemoSampleControl sample = DemoTestHost.FindVisualChildren<DemoSampleControl>(page).ElementAt(2);
                    Border rail = Assert.IsType<Border>(sample.FindName("RightRailBorder"));
                    TextBlock output = Assert.IsType<TextBlock>(page.FindName("EditResultText"));

                    // The edit result sits in the options rail under the row buttons, so the demo area has no output column.
                    Assert.Null(sample.OutputContent);
                    Assert.True(output.IsDescendantOf(rail), "The edit result must sit in the options rail.");

                    // The rail moves below the grid when the shell leaves too little room beside it.
                    Controls.DataGrid grid = DemoTestHost.FindVisualChildren<Controls.DataGrid>(page).ElementAt(2);
                    ScrollViewer scroller = Assert.IsType<ScrollViewer>(grid.Template.FindName("DG_ScrollViewer", grid), exactMatch: false);
                    DataGridColumn ratingColumn = Assert.Single(grid.Columns, static column => string.Equals(column.Header as string, "Rating", System.StringComparison.Ordinal));
                    string initialOutput = output.Text;
                    // These are the measured page viewports in the Gallery shell. Size the page
                    // directly so the host monitor and animated navigation pane cannot change them.
                    foreach ((double pageWidth, bool stacked, bool scrolls) in EditingPageLayouts)
                    {
                        output.Text = initialOutput;
                        page.Width = pageWidth;
                        window.UpdateLayout();
                        WpfTestSta.DrainDispatcher(window.Dispatcher);
                        window.UpdateLayout();
                        WpfTestSta.DrainDispatcher(window.Dispatcher);

                        string dimensions = string.Format(System.Globalization.CultureInfo.InvariantCulture,
                            "window={0}x{1}, requested page={2}, page={3}, sample={4}, grid={5}, rating={6}, viewport={7}, extent={8}",
                            window.ActualWidth, window.ActualHeight, pageWidth, page.ActualWidth, sample.ActualWidth,
                            grid.ActualWidth, ratingColumn.ActualWidth, scroller.ViewportWidth, scroller.ExtentWidth);
                        Assert.Equal(pageWidth, page.ActualWidth);
                        Assert.Equal(stacked ? 1 : 0, Grid.GetRow(rail));
                        Assert.True(scroller.ViewportWidth > 0, "The editing grid needs a real viewport. " + dimensions);
                        Assert.True(ratingColumn.ActualWidth >= 136, "The rating stars need a readable column. " + dimensions);

                        Assert.Equal(scrolls ? Visibility.Visible : Visibility.Collapsed, scroller.ComputedHorizontalScrollBarVisibility);
                        if (scrolls)
                        {
                            Assert.True(scroller.ScrollableWidth > 0, "The readable columns must be scrollable in a narrow viewport. " + dimensions);
                            scroller.ScrollToRightEnd();
                            WpfTestSta.DrainDispatcher(window.Dispatcher);
                            Assert.InRange(scroller.HorizontalOffset, scroller.ScrollableWidth - 1, scroller.ScrollableWidth + 1);
                        }

                        // A longer result message must wrap instead of widening either rail placement.
                        double width = grid.ActualWidth;
                        output.Text = "Validation error: Quantity cannot be negative.";
                        window.UpdateLayout();
                        WpfTestSta.DrainDispatcher(window.Dispatcher);
                        Assert.Equal(width, grid.ActualWidth);
                    }
                }
                finally
                {
                    DemoTestHost.CloseWindow(window);
                }
            });
        }

        /// <summary>
        /// The Data Grid destination follows Data in the navigation catalog.
        /// </summary>
        [Fact]
        public void DemoNavigationCatalog_ListsDataGridAfterData()
        {
            List<string> routes = [.. DemoNavigationCatalog.Items.Select(static item => item.Route)];

            int data = routes.IndexOf("data");
            Assert.True(data >= 0, "The Data route must exist.");
            Assert.Equal("data grid", routes[data + 1]);
        }
    }
}
