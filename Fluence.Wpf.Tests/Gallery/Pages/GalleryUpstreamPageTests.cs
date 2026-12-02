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
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Fluence.Wpf.Demo;
using Fluence.Wpf.Demo.Pages;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Gallery.Pages
{
    /// <summary>
    /// Tests the interactive gallery examples for the additional controls.
    /// </summary>
    public sealed class GalleryUpstreamPageTests : IAsyncLifetime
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
        /// Toggling background updates or invoking the settings card keeps its detail text in sync.
        /// </summary>
        [Fact]
        public Task SettingsCardToggleAndHeaderKeepDetailsCurrentAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                GalleryUpstreamPage page = new();
                Window window = DemoTestHost.CreateHostWindow(page);
                window.Width = 910;
                window.Height = 630;
                try
                {
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Controls.SettingsCard card = Assert.IsType<Controls.SettingsCard>(page.FindName("UpdatesCard"));
                    Controls.ToggleSwitch toggle = Assert.IsType<Controls.ToggleSwitch>(page.FindName("BackgroundUpdates"));
                    System.Windows.Controls.TextBlock details = Assert.IsType<System.Windows.Controls.TextBlock>(page.FindName("UpdateDetails"));

                    Assert.Equal("Background updates are on.", details.Text);
                    Assert.True(details.IsVisible);
                    toggle.IsChecked = false;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Equal("Background updates are off.", details.Text);

                    details.Text = "stale";
                    ApplicationCommands.Properties.Execute(parameter: null, target: card);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Equal("Background updates are off.", details.Text);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// The SplitView sample keeps its pane toggle available, and turning off Shimmer reveals the profile.
        /// </summary>
        [Fact]
        public Task SplitViewKeepsItsToggleAvailableAndShimmerRevealsProfileAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                GalleryNavigationPage page = new();
                Window window = DemoTestHost.CreateHostWindow(page);
                window.Width = 940;
                window.Height = 700;
                try
                {
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Controls.ToggleSwitch paneToggle = Assert.IsType<Controls.ToggleSwitch>(page.FindName("PaneOpenToggle"));
                    Controls.SplitView splitView = Assert.IsType<Controls.SplitView>(page.FindName("ProjectSplitView"));
                    Assert.False(splitView.IsPaneOpen);
                    paneToggle.IsChecked = true;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.True(splitView.IsPaneOpen);
                    Assert.True(paneToggle.IsVisible);
                    Controls.Button closePane = Assert.IsType<Controls.Button>(page.FindName("CloseProjectPaneButton"));
                    closePane.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.False(splitView.IsPaneOpen);
                    Assert.Equal(false, paneToggle.IsChecked);
                    paneToggle.IsChecked = true;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.True(splitView.IsPaneOpen);
                    closePane.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    DemoSampleControl splitSample = Assert.Single(DemoTestHost.FindVisualChildren<DemoSampleControl>(page),
                        static card => card.SampleDescription.StartsWith("SplitView.", StringComparison.Ordinal));
                    Assert.Contains("PaneOpenToggle", splitSample.XamlSource, StringComparison.Ordinal);
                    Assert.Contains("SetCurrentValue", splitSample.CSharpSource, StringComparison.Ordinal);

                    Controls.Expander details = Assert.IsType<Controls.Expander>(page.FindName("ProjectDetailsExpander"));
                    Assert.False(details.IsExpanded);
                    details.IsExpanded = true;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Equal("Next review: Friday", Assert.IsType<System.Windows.Controls.TextBlock>(details.Content).Text);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }

                GalleryStatusPage statusPage = new();
                Window statusWindow = DemoTestHost.CreateHostWindow(statusPage);
                try
                {
                    Controls.ToggleButton loading = Assert.IsType<Controls.ToggleButton>(statusPage.FindName("ProfileLoadingToggle"));
                    List<Controls.Shimmer> shapes = [.. DemoTestHost.FindVisualChildren<Controls.Shimmer>(statusPage)];
                    DemoSampleControl shimmerSample = Assert.Single(DemoTestHost.FindVisualChildren<DemoSampleControl>(statusPage),
                        static card => card.SampleDescription.StartsWith("Shimmer.", StringComparison.Ordinal));
                    Assert.Contains("morgan.chen@example.com", shimmerSample.XamlSource, StringComparison.Ordinal);
                    Assert.Equal(6, shapes.Count);
                    Assert.All(shapes, static shape => Assert.True(shape.IsActive));
                    loading.IsChecked = false;
                    WpfTestSta.DrainDispatcher(statusWindow.Dispatcher);
                    Assert.All(shapes, static shape =>
                    {
                        Assert.False(shape.IsActive);
                        Assert.NotNull(shape.Content);
                    });
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(statusWindow);
                }
            });
        }

        /// <summary>
        /// The Settings controls page loads both interactive examples in each supported theme.
        /// </summary>
        [Fact]
        public Task ToolkitAdditionsPageLoadsAllSamplesAcrossThemesAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                DemoNavigationItem entry = Assert.Single(DemoNavigationCatalog.Items, static item => string.Equals(item.Route, "upstream", StringComparison.Ordinal));
                Assert.Equal(typeof(GalleryUpstreamPage), entry.PageType);
                GalleryUpstreamPage page = new();
                Window window = DemoTestHost.CreateHostWindow(page);
                window.Width = 910;
                window.Height = 630;
                try
                {
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    List<DemoSampleControl> samples = [.. DemoTestHost.FindVisualChildren<DemoSampleControl>(page)];
                    Assert.Equal(2, samples.Count);
                    Assert.All(samples, static sample =>
                    {
                        Assert.NotNull(sample.DemoContent);
                        Assert.False(string.IsNullOrWhiteSpace(sample.XamlSource));
                    });

                    foreach (ApplicationTheme theme in new[] { ApplicationTheme.Dark, ApplicationTheme.HighContrast, ApplicationTheme.Light })
                    {
                        ApplicationThemeManager.Apply(theme);
                        WpfTestSta.DrainDispatcher(window.Dispatcher);
                        Assert.All(samples, static sample => Assert.NotNull(sample.DemoContent));
                    }
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }

                GalleryDataPage dataPage = new();
                window = DemoTestHost.CreateHostWindow(dataPage);
                try
                {
                    List<DemoSampleControl> collectionSamples = [.. DemoTestHost.FindVisualChildren<DemoSampleControl>(dataPage)];
                    Assert.Equal(8, collectionSamples.Count);
                    Controls.ItemContainer item = Assert.IsType<Controls.ItemContainer>(Assert.Single(collectionSamples, static sample => string.Equals(sample.SampleId, "item-container", StringComparison.Ordinal)).DemoContent);
                    Controls.ToggleButton flag = Assert.IsType<Controls.ToggleButton>(item.Content);
                    Assert.False(flag.IsChecked);
                    flag.IsChecked = true;
                    Assert.True(item.IsSelected);

                    DemoSampleControl flipSample = Assert.Single(collectionSamples, static sample => string.Equals(sample.SampleId, "flip-view", StringComparison.Ordinal));
                    Controls.StackPanel flipDemo = Assert.IsType<Controls.StackPanel>(flipSample.DemoContent);
                    Controls.FlipView flip = Assert.IsType<Controls.FlipView>(flipDemo.Children[0]);
                    Controls.PipsPager pager = Assert.IsType<Controls.PipsPager>(flipDemo.Children[1]);
                    Assert.Equal(3, pager.NumberOfPages);
                    double flipCenter = flip.TransformToAncestor(flipDemo).Transform(new Point(flip.ActualWidth / 2, 0)).X;
                    double pagerCenter = pager.TransformToAncestor(flipDemo).Transform(new Point(pager.ActualWidth / 2, 0)).X;
                    Assert.True(pager.ActualWidth > 0);
                    Assert.InRange(Math.Abs(flipCenter - pagerCenter), 0, 1);
                    Assert.Contains("HorizontalAlignment=\"Center\"", flipSample.XamlSource, StringComparison.Ordinal);
                    pager.SelectedPageIndex = 2;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Equal(2, flip.SelectedIndex);
                }
                finally
                {
                    DemoTestHost.CloseWindow(window);
                }

                AssertCommandBarAndRadioMenu();
            });
        }

        private static void AssertCommandBarAndRadioMenu()
        {
            GalleryMenusPage page = new();
            Window window = DemoTestHost.CreateHostWindow(page);
            try
            {
                Controls.CommandBar commands = Assert.Single(DemoTestHost.FindVisualChildren<Controls.CommandBar>(page));
                System.Windows.Controls.Panel primary = Assert.IsType<System.Windows.Controls.Panel>(
                    commands.Template.FindName("PART_PrimaryCommands", commands), exactMatch: false);
                Assert.Collection(primary.Children.Cast<UIElement>(),
                    static child => Assert.Equal("Pin", Assert.IsType<Controls.AppBarToggleButton>(child).Label),
                    static child => Assert.IsType<System.Windows.Controls.Separator>(child),
                    static child => Assert.Equal("Favorite", Assert.IsType<Controls.AppBarToggleButton>(child).Label));

                Controls.AppBarToggleButton pin = Assert.IsType<Controls.AppBarToggleButton>(primary.Children[0]);
                DependencyObject iconContent = Assert.IsType<DependencyObject>(pin.Icon, exactMatch: false);
                Assert.Contains(DemoTestHost.FindVisualChildren<Controls.FontIcon>(iconContent),
                    static icon => !string.IsNullOrWhiteSpace(icon.Glyph));
                pin.IsChecked = true;

                Controls.Menu menu = Assert.Single(DemoTestHost.FindVisualChildren<Controls.Menu>(page));
                Controls.MenuItem view = Assert.Single(menu.Items.OfType<Controls.MenuItem>(),
                    static item => string.Equals(item.Header as string, "_View", StringComparison.Ordinal));
                Controls.MenuItem layout = Assert.Single(view.Items.OfType<Controls.MenuItem>(),
                    static item => string.Equals(item.Header as string, "Reading layout", StringComparison.Ordinal));
                Controls.RadioMenuFlyoutItem first = Assert.IsType<Controls.RadioMenuFlyoutItem>(layout.Items[0]);
                Controls.RadioMenuFlyoutItem second = Assert.IsType<Controls.RadioMenuFlyoutItem>(layout.Items[1]);
                Assert.True(second.IsChecked);
                first.IsChecked = true;
                WpfTestSta.DrainDispatcher(window.Dispatcher);
                Assert.False(second.IsChecked);

                ApplicationThemeManager.Apply(ApplicationTheme.HighContrast);
                WpfTestSta.DrainDispatcher(window.Dispatcher);
                pin = Assert.IsType<Controls.AppBarToggleButton>(primary.Children[0]);
                System.Windows.Controls.Border plate = Assert.IsType<System.Windows.Controls.Border>(pin.Template.FindName("Backplate", pin));
                Assert.Equal(SystemColors.HighlightColor, Assert.IsType<SolidColorBrush>(plate.Background).Color);
                Assert.Equal(SystemColors.HighlightTextColor, Assert.IsType<SolidColorBrush>(pin.Foreground).Color);
            }
            finally
            {
                DemoTestHost.CloseWindow(window);
                ApplicationThemeManager.Apply(ApplicationTheme.Light);
            }
        }
    }
}
