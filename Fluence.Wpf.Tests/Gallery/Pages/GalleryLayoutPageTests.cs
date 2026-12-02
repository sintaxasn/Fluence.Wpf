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
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Xml.Linq;
using Fluence.Wpf.Demo.Pages;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Gallery.Pages
{
    /// <summary>
    /// Tests the layout examples shown in the gallery.
    /// </summary>
    public sealed class GalleryLayoutPageTests : IAsyncLifetime
    {
        /// <inheritdoc/>
        public ValueTask InitializeAsync()
        {
            return new ValueTask(WpfTestSta.RunOnStaAsync(static () => _ = TestApp.EnsureDemoTheme()));
        }

        /// <inheritdoc/>
        public ValueTask DisposeAsync()
        {
            return new ValueTask(WpfTestSta.RunOnStaAsync(static () => _ = TestApp.EnsureDemoTheme()));
        }

        /// <summary>
        /// The long list scrolls beyond its viewport, and the grid splitter separates two resizable panes.
        /// </summary>
        [Fact]
        public Task LongListReallyOverflowsAndGridSplitterHasTwoResizablePanesAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                GalleryLayoutPage page = new();
                Window window = DemoTestHost.CreateHostWindow(page);
                window.Width = 910;
                window.Height = 650;
                try
                {
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    ItemsControl items = Assert.IsType<ItemsControl>(page.FindName("ScrollItems"));
                    Controls.SmoothScrollViewer viewer = Assert.IsType<Controls.SmoothScrollViewer>(page.FindName("DemoLongList"));
                    Assert.Equal(60, items.Items.Count);
                    Assert.True(viewer.ViewportHeight > 0);
                    Assert.True(viewer.ScrollableHeight > viewer.ViewportHeight);

                    GridSplitter splitter = Assert.Single(DemoTestHost.FindVisualChildren<GridSplitter>(page));
                    Grid workspace = Assert.IsType<Grid>(splitter.Parent);
                    Assert.Equal(3, workspace.ColumnDefinitions.Count);
                    Assert.True(workspace.ColumnDefinitions[0].MinWidth >= 150);
                    Assert.True(workspace.ColumnDefinitions[2].MinWidth >= 150);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Each Layout sample includes source code and responds to its interactive options.
        /// </summary>
        [Fact]
        public Task AllLayoutSamplesHaveCompleteSourceAndInteractiveContentAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                GalleryLayoutPage page = new();
                Window window = DemoTestHost.CreateHostWindow(page);
                window.Width = 910;
                window.Height = 650;
                try
                {
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    List<DemoSampleControl> samples = [.. DemoTestHost.FindVisualChildren<DemoSampleControl>(page)];
                    Assert.Equal(11, samples.Count);
                    Grid sizerSample = Assert.IsType<Grid>(samples[5].DemoContent);
                    Controls.PropertySizer sizer = Assert.IsType<Controls.PropertySizer>(sizerSample.Children[0]);
                    Controls.Card preview = Assert.IsType<Controls.Card>(sizerSample.Children[1]);
                    TextBlock widthLabel = Assert.IsType<TextBlock>(preview.Content);
                    sizer.Value = 240;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Equal(240, preview.Width);
                    Assert.Equal("Width 240 DIPs", widthLabel.Text);

                    Controls.SwitchPresenter presenter = Assert.IsType<Controls.SwitchPresenter>(page.FindName("ReportPresenter"));
                    Assert.Equal("3 reports ready to review", presenter.Content as string, StringComparer.Ordinal);
                    Assert.IsType<Controls.ComboBox>(page.FindName("ReportView")).SelectedIndex = 1;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Equal("2 approved reports and 1 draft", presenter.Content as string, StringComparer.Ordinal);
                    _ = Assert.IsType<Controls.Border>(samples[0].DemoContent);
                    Controls.StackPanel dockPanelSample = Assert.IsType<Controls.StackPanel>(samples[1].DemoContent);
                    _ = Assert.Single(DemoTestHost.FindVisualChildren<Controls.DockPanel>(dockPanelSample));
                    _ = Assert.IsType<Controls.Expander>(samples[2].DemoContent);
                    _ = Assert.IsType<Controls.SmoothScrollViewer>(samples[3].DemoContent);
                    _ = Assert.IsType<Grid>(samples[4].DemoContent);
                    XNamespace xamlNamespace = "http://schemas.microsoft.com/winfx/2006/xaml";
                    foreach (DemoSampleControl sample in samples)
                    {
                        Assert.DoesNotContain("Intentionally partial", sample.XamlSource, StringComparison.Ordinal);
                        XDocument source = XDocument.Parse(sample.XamlSource);
                        XElement root = Assert.IsType<XElement>(source.Root);
                        Assert.Equal("UserControl", root.Name.LocalName);
                        string fullName = Assert.IsType<string>(root.Attribute(xamlNamespace + "Class")?.Value);
                        string shortName = fullName[(fullName.LastIndexOf('.') + 1)..];
                        Assert.Contains("public partial class " + shortName + " : UserControl", sample.CSharpSource, StringComparison.Ordinal);
                        Assert.Contains("InitializeComponent();", sample.CSharpSource, StringComparison.Ordinal);
                        XElement content = Assert.Single(root.Elements());
                        FrameworkElement live = Assert.IsType<FrameworkElement>(sample.DemoContent, exactMatch: false);
                        Assert.Equal(live.GetType().Name, content.Name.LocalName);
                    }

                    Controls.TextBox search = Assert.IsType<Controls.TextBox>(page.FindName("ProjectSearch"));
                    Controls.ListView files = Assert.IsType<Controls.ListView>(page.FindName("ProjectFiles"));
                    Controls.Button clear = Assert.IsType<Controls.Button>(page.FindName("ClearProjectSearchButton"));
                    Assert.Equal(6, files.Items.Count);
                    search.Text = "budget";
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Equal("Budget forecast.xlsx", Assert.Single(files.Items));
                    clear.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Equal(6, files.Items.Count);

                    Controls.Expander advanced = Assert.IsType<Controls.Expander>(page.FindName("AdvancedOptionsExpander"));
                    Assert.False(advanced.IsExpanded);
                    advanced.IsExpanded = true;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Equal(3, Assert.Single(DemoTestHost.FindVisualChildren<Controls.ComboBox>(advanced)).Items.Count);
                    Assert.Equal(2, new List<Controls.ToggleSwitch>(DemoTestHost.FindVisualChildren<Controls.ToggleSwitch>(advanced)).Count);
                    Assert.Contains(DemoTestHost.FindVisualChildren<TextBlock>(advanced), static label => string.Equals(label.Text, "Include archived work", StringComparison.Ordinal) && label.IsVisible);
                    Assert.Contains(DemoTestHost.FindVisualChildren<TextBlock>(advanced), static label => string.Equals(label.Text, "Show owner names", StringComparison.Ordinal) && label.IsVisible);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }
    }
}
