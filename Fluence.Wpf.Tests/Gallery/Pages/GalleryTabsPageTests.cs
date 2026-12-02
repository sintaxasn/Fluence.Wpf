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
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Fluence.Wpf.Demo.Pages;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;
using static Fluence.Wpf.Tests.Infrastructure.VisualTree;

namespace Fluence.Wpf.Tests.Gallery.Pages
{
    /// <summary>
    /// Covers <see cref="GalleryTabsPage"/>.
    /// </summary>
    public sealed class GalleryTabsPageTests : IAsyncLifetime
    {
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

        // This test clicks the TabView add-tab button, so it builds its own instance rather
        // than mutating the one the class shares.
        /// <summary>
        /// The TabView pages use the layer-fill surface for both the displayed content and its copied example.
        /// </summary>
        [Fact]
        public Task GalleryTabsPage_TabViewContentUsesLayerFillSurfaceAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                GalleryTabsPage page = new();
                Window window = DemoTestHost.CreateHostWindow(page);
                try
                {
                    Controls.TabView tabView = Assert.IsType<Controls.TabView>(DemoTestHost.FindByName<Controls.TabView>(page, "DemoTabView"), exactMatch: false);
                    Assert.True(tabView.CanReorderTabs);

                    foreach (Controls.TabViewItem item in tabView.Items.OfType<Controls.TabViewItem>())
                    {
                        AssertTabViewItemContentSurface(item);
                    }

                    ButtonBase addButton = Assert.IsType<ButtonBase>(tabView.Template.FindName("PART_AddTabButton", tabView), exactMatch: false);
                    addButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, addButton));
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    Assert.Equal(4, tabView.Items.Count);
                    Controls.TabViewItem selectedTab = Assert.IsType<Controls.TabViewItem>(tabView.SelectedItem);
                    AssertTabViewItemContentSurface(selectedTab);

                    DemoSampleControl sample = Assert.IsType<DemoSampleControl>(DemoTestHost.FindVisualChildren<DemoSampleControl>(page)
                        .FirstOrDefault(static control => control.XamlSource.Contains("TabViewDocuments", StringComparison.Ordinal)), exactMatch: false);
                    Assert.Contains("LayerFillColorDefaultBrush", sample.XamlSource, StringComparison.Ordinal);
                    Assert.Contains("LayerFillColorDefaultBrush", sample.CSharpSource, StringComparison.Ordinal);
                    Assert.Contains("CanReorderTabs", sample.XamlSource, StringComparison.Ordinal);
                }
                finally
                {
                    DemoTestHost.CloseWindow(window);
                }
            });
        }

        /// <summary>
        /// The primary tab sample moves its tab strip to each of the four selectable edges.
        /// </summary>
        [Fact]
        public Task GalleryTabsPage_PrimaryTabControlSupportsAllPlacementsAsync()
        {
            return DemoTestHost.RunDemoPageTestAsync(static () => new GalleryTabsPage(), static window =>
            {
                TabControl tabs = Assert.IsType<TabControl>(FindVisualChildByName<TabControl>(window, "StandardTabs"), exactMatch: false);
                Controls.ComboBox picker = Assert.IsType<Controls.ComboBox>(FindVisualChildByName<Controls.ComboBox>(window, "TabPlacementPicker"), exactMatch: false);
                Assert.Equal(Dock.Top, tabs.TabStripPlacement);
                Assert.Equal(4, picker.Items.Count);

                Dock[] placements = [Dock.Top, Dock.Left, Dock.Bottom, Dock.Right];
                for (int index = 0; index < placements.Length; index++)
                {
                    picker.SelectedIndex = index;
                    Assert.Equal(placements[index], tabs.TabStripPlacement);
                }

                Assert.Collection(DemoTestHost.FindVisualChildren<DemoSampleControl>(window),
                    sample => Assert.Same(tabs, sample.DemoContent),
                    static sample => Assert.IsType<Controls.TabView>(sample.DemoContent));
            });
        }

        private static void AssertTabViewItemContentSurface(Controls.TabViewItem item)
        {
            Border surface = Assert.IsType<Border>(item.Content);
            BrushAssert.AssertBrushColor(surface.Background, "LayerFillColorDefaultBrush");
        }

    }
}
