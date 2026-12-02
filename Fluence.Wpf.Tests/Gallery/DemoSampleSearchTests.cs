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
using System.Windows.Controls;
using System.Windows.Input;
using Fluence.Wpf.Demo;
using Fluence.Wpf.Demo.Pages;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Gallery
{
    /// <summary>
    /// Tests ranking and filtering of gallery sample search results.
    /// </summary>
    public sealed class DemoSampleSearchTests : IAsyncLifetime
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
        /// An exact sample query opens the matching page and moves focus to the requested card.
        /// </summary>
        /// <param name="query">The search input.</param>
        /// <param name="route">The gallery navigation route.</param>
        /// <param name="sampleId">The gallery sample identifier.</param>
        [Theory]
        [InlineData("RatingControl", "selection", "rating-control")]
        [InlineData("AutoSuggestBox", "inputs", "auto-suggest-box")]
        [InlineData("CommandBarFlyout", "menus", "command-bar-flyout")]
        [InlineData("FlipView", "data", "flip-view")]
        [InlineData("Image", "data", "image")]
        [InlineData("SettingsCard", "upstream", "settings-card")]
        public Task ExactSampleSearch_OpensAndFocusesCardAsync(string query, string route, string sampleId)
        {
            return WpfTestSta.RunOnStaAsync(() =>
            {
                MainWindow window = DemoTestHost.CreateShownMainWindow();
                try
                {
                    Assert.Equal((route, sampleId), (DemoSampleSearchCatalog.Search(query).First().Route, DemoSampleSearchCatalog.Search(query).First().SampleId));
                    Controls.AutoSuggestBox search = Assert.IsType<Controls.AutoSuggestBox>(DemoTestHost.FindByName<Controls.AutoSuggestBox>(window, "NavSearchBox"), exactMatch: false);
                    TextBox editor = Assert.IsType<TextBox>(search.Template.FindName("PART_TextBox", search), exactMatch: false);
                    _ = editor.Focus();
                    editor.Text = query;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.NotNull(search.ItemsSource);
                    Assert.Equal((route, sampleId), (Assert.IsType<DemoSampleSearchItem>(search.ItemsSource.Cast<object>().First()).Route,
                        Assert.IsType<DemoSampleSearchItem>(search.ItemsSource.Cast<object>().First()).SampleId));
                    RaiseSearchKey(editor, window, Key.Down);
                    RaiseSearchKey(editor, window, Key.Enter);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    _ = AssertTarget(window, route, sampleId);
                }
                finally
                {
                    DemoTestHost.CloseWindow(window);
                }
            });
        }

        /// <summary>
        /// A query containing only punctuation produces no sample suggestions.
        /// </summary>
        [Fact]
        public void PunctuationOnlyQuery_HasNoSampleMatches()
        {
            Assert.Empty(DemoSampleSearchCatalog.Search("!!!"));
        }

        /// <summary>
        /// An exact Settings query puts the Settings footer destination first.
        /// </summary>
        /// <param name="query">The search input.</param>
        [Theory]
        [InlineData("Settings")]
        [InlineData("preferences")]
        public Task ExactSettingsSearch_PrefersFooterPageAsync(string query)
        {
            return WpfTestSta.RunOnStaAsync(() =>
            {
                MainWindow window = DemoTestHost.CreateShownMainWindow();
                try
                {
                    Controls.AutoSuggestBox search = Assert.IsType<Controls.AutoSuggestBox>(DemoTestHost.FindByName<Controls.AutoSuggestBox>(window, "NavSearchBox"), exactMatch: false);
                    TextBox editor = Assert.IsType<TextBox>(search.Template.FindName("PART_TextBox", search), exactMatch: false);
                    _ = editor.Focus();
                    editor.Text = query;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.NotNull(search.ItemsSource);
                    Assert.Equal("settings", Assert.IsType<DemoNavigationItem>(search.ItemsSource.Cast<object>().First()).Route);
                    RaiseSearchKey(editor, window, Key.Down);
                    RaiseSearchKey(editor, window, Key.Enter);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    _ = Assert.IsType<GallerySettingsPage>(GetPage(window));
                }
                finally
                {
                    DemoTestHost.CloseWindow(window);
                }
            });
        }

        /// <summary>
        /// Links between samples reuse the current page, and Back restores the previous destination.
        /// </summary>
        [Fact]
        public Task SampleLink_ReusesPageAndBackRestoresPreviousPageAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                MainWindow window = DemoTestHost.CreateShownMainWindow();
                try
                {
                    Frame frame = Assert.IsType<Frame>(DemoTestHost.FindByName<Frame>(window, "PageFrame"), exactMatch: false);
                    object home = frame.Content;
                    window.NavigateToSample("selection", "rating-control");
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    object selection = frame.Content;
                    _ = AssertTarget(window, "selection", "rating-control");

                    window.NavigateToSample("selection", "radio-buttons");
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Same(selection, frame.Content);
                    _ = AssertTarget(window, "selection", "radio-buttons");

                    window.NavigateToSample("inputs", "auto-suggest-box");
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    _ = AssertTarget(window, "inputs", "auto-suggest-box");

                    NavigationCommands.BrowseBack.Execute(parameter: null, frame);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Same(selection, frame.Content);
                    _ = AssertTarget(window, "selection", "radio-buttons");

                    NavigationCommands.BrowseBack.Execute(parameter: null, frame);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Same(selection, frame.Content);
                    _ = AssertTarget(window, "selection", "rating-control");

                    NavigationCommands.BrowseBack.Execute(parameter: null, frame);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Same(home, frame.Content);

                    window.NavigateTo("inputs");
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    object inputs = frame.Content;
                    Controls.SmoothScrollViewer scroll = Assert.IsType<Controls.SmoothScrollViewer>(
                        DemoTestHost.FindVisualChildren<Controls.SmoothScrollViewer>(GetPage(window)).First(), exactMatch: false);
                    scroll.ScrollToVerticalOffset(160);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    double manualOffset = scroll.VerticalOffset;
                    Assert.True(manualOffset > 0);

                    window.NavigateToSample("inputs", "range-selector");
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Same(inputs, frame.Content);
                    _ = AssertTarget(window, "inputs", "range-selector");
                    Assert.True(scroll.VerticalOffset > manualOffset);

                    NavigationCommands.BrowseBack.Execute(parameter: null, frame);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Same(inputs, frame.Content);
                    Assert.Equal(manualOffset, scroll.VerticalOffset, 1.0);
                }
                finally
                {
                    DemoTestHost.CloseWindow(window);
                }
            });
        }

        /// <summary>
        /// A sample link focuses the card with the requested stable ID after the page changes its card order.
        /// </summary>
        [Fact]
        public Task SampleLink_UsesStableIdAfterCardsAreReorderedAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                MainWindow window = DemoTestHost.CreateShownMainWindow();
                try
                {
                    window.NavigateTo("selection");
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    DemoSampleControl card = Assert.Single(DemoTestHost.FindVisualChildren<DemoSampleControl>(GetPage(window)),
                        static sample => string.Equals(sample.SampleId, "rating-control", StringComparison.Ordinal));
                    Panel parent = Assert.IsType<Panel>(card.Parent, exactMatch: false);
                    parent.Children.Remove(card);
                    _ = parent.Children.Add(card);
                    window.NavigateToSample("selection", "rating-control");
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Same(card, AssertTarget(window, "selection", "rating-control"));
                }
                finally
                {
                    DemoTestHost.CloseWindow(window);
                }
            });
        }

        /// <summary>
        /// The search index contains exactly one entry for every live sample.
        /// </summary>
        [Fact]
        public Task SearchIndex_CoversEveryLiveSampleExactlyOnceAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                MainWindow window = DemoTestHost.CreateShownMainWindow();
                try
                {
                    List<(string Route, string Id)> actual = [];
                    foreach (DemoNavigationItem item in GalleryPageCatalog.SampleItems)
                    {
                        window.NavigateTo(item.Route);
                        WpfTestSta.DrainDispatcher(window.Dispatcher);
                        actual.AddRange(DemoTestHost.FindVisualChildren<DemoSampleControl>(GetPage(window))
                            .Select(sample => (item.Route, sample.SampleId)));
                    }

                    Assert.DoesNotContain(actual, static entry => string.IsNullOrWhiteSpace(entry.Id));
                    Assert.Equal(actual.Count, actual.Distinct().Count());
                    Assert.Equal(actual.OrderBy(static entry => entry.Route, StringComparer.Ordinal).ThenBy(static entry => entry.Id, StringComparer.Ordinal),
                        DemoSampleSearchCatalog.Items.Select(static item => (item.Route, item.SampleId))
                            .OrderBy(static entry => entry.Route, StringComparer.Ordinal).ThenBy(static entry => entry.SampleId, StringComparer.Ordinal));
                }
                finally
                {
                    DemoTestHost.CloseWindow(window);
                }
            });
        }

        private static DemoSampleControl AssertTarget(MainWindow window, string route, string sampleId)
        {
            Page page = GetPage(window);
            DemoNavigationItem metadata = Assert.Single(DemoNavigationCatalog.Items, item => item.PageType == page.GetType());
            Assert.Equal(route, metadata.Route);
            DemoSampleControl sample = Assert.Single(DemoTestHost.FindVisualChildren<DemoSampleControl>(page),
                item => string.Equals(item.SampleId, sampleId, StringComparison.Ordinal));
            Assert.True(sample.IsKeyboardFocusWithin);
            return sample;
        }

        private static Page GetPage(MainWindow window)
        {
            Frame frame = Assert.IsType<Frame>(DemoTestHost.FindByName<Frame>(window, "PageFrame"), exactMatch: false);
            return Assert.IsType<Page>(frame.Content, exactMatch: false);
        }

        private static void RaiseSearchKey(UIElement target, Window window, Key key)
        {
            using IDisposable keyModifiers = WpfTestSta.UseSyntheticKeyModifiers(ModifierKeys.None);
            target.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(window), 0, key)
            {
                RoutedEvent = UIElement.PreviewKeyDownEvent,
            });
        }
    }
}
