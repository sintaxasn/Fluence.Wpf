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
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Fluence.Wpf.Demo;
using Fluence.Wpf.Demo.Pages;
using Fluence.Wpf.Helpers;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;
using static Fluence.Wpf.Tests.Infrastructure.FluentButtonQueries;
using static Fluence.Wpf.Tests.Infrastructure.VisualGeometry;
using static Fluence.Wpf.Tests.Infrastructure.VisualTree;

namespace Fluence.Wpf.Tests.Gallery
{
    /// <summary>
    /// The demo gallery shell (<see cref="MainWindow"/>): navigation between pages, the
    /// Settings page's theme, accent, and backdrop controls, and caption button defaults, plus
    /// every gallery page that has not been split into its own test class (Buttons, Inputs,
    /// Selection, Trees, Layout, Data, Data binding, Forms) and a handful of cross-page tests.
    /// </summary>
    public sealed class DemoShellTests : IAsyncLifetime
    {
        /// <summary>
        /// Submitting Settings or Preferences in gallery search selects the Settings footer item, including for mixed case and surrounding spaces.
        /// </summary>
        /// <param name="query">The Settings search term submitted with Enter.</param>
        [Theory]
        [InlineData("settings")]
        [InlineData("preferences")]
        [InlineData("  SeTtInGs  ")]
        public Task MainWindow_Search_EnterSettingsAndPreferencesSelectsFooterAsync(string query)
        {
            return WpfTestSta.RunOnStaAsync(() =>
            {
                MainWindow window = DemoTestHost.CreateShownMainWindow();
                try
                {
                    Controls.AutoSuggestBox search = Assert.IsType<Controls.AutoSuggestBox>(DemoTestHost.FindByName<Controls.AutoSuggestBox>(window, "NavSearchBox"), exactMatch: false);
                    search.Text = query;
                    RaiseSearchKey(search, window, Key.Enter);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    AssertSettingsFooterSelected(window);
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Submitting an empty, whitespace-only or unmatched search leaves the current gallery page selected.
        /// </summary>
        /// <param name="query">The empty or unmatched text submitted with Enter.</param>
        [Theory]
        [InlineData("")]
        [InlineData("  ")]
        [InlineData("no such gallery route")]
        public Task MainWindow_Search_EmptyAndUnmatchedEnter_PreservesCurrentPageAsync(string query)
        {
            return WpfTestSta.RunOnStaAsync(() =>
            {
                MainWindow window = DemoTestHost.CreateShownMainWindow();
                try
                {
                    window.NavigateTo("buttons");
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    object before = GetSelectedPageContent(window);
                    Controls.AutoSuggestBox search = Assert.IsType<Controls.AutoSuggestBox>(DemoTestHost.FindByName<Controls.AutoSuggestBox>(window, "NavSearchBox"), exactMatch: false);
                    search.Text = query;
                    RaiseSearchKey(search, window, Key.Enter);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Same(before, GetSelectedPageContent(window));
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Choosing the Settings search suggestion selects the Settings footer item and opens its page.
        /// </summary>
        [Fact]
        public Task MainWindow_Search_ChosenSettingsSuggestionSelectsFooterAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                MainWindow window = DemoTestHost.CreateShownMainWindow();
                try
                {
                    Controls.AutoSuggestBox search = Assert.IsType<Controls.AutoSuggestBox>(DemoTestHost.FindByName<Controls.AutoSuggestBox>(window, "NavSearchBox"), exactMatch: false);
                    TextBox editor = Assert.IsType<TextBox>(search.Template.FindName("PART_TextBox", search), exactMatch: false);
                    _ = editor.Focus();
                    editor.Text = "preferences";
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    RaiseSearchKey(editor, window, Key.Down);
                    RaiseSearchKey(editor, window, Key.Enter);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    AssertSettingsFooterSelected(window);
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Multiword queries find the matching gallery routes while the current page and navigation items remain visible.
        /// </summary>
        [Fact]
        public Task MainWindow_Search_MatchesEachWordWithoutHidingPagesAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                MainWindow window = DemoTestHost.CreateShownMainWindow();
                try
                {
                    Controls.NavigationView nav = Assert.IsType<Controls.NavigationView>(DemoTestHost.FindByName<Controls.NavigationView>(window, "DemoNav"), exactMatch: false);
                    Controls.AutoSuggestBox search = Assert.IsType<Controls.AutoSuggestBox>(DemoTestHost.FindByName<Controls.AutoSuggestBox>(window, "NavSearchBox"), exactMatch: false);
                    TextBox editor = Assert.IsType<TextBox>(search.Template.FindName("PART_TextBox", search), exactMatch: false);
                    object originalPage = GetSelectedPageContent(window);
                    _ = editor.Focus();

                    editor.Text = "theme   swatch";
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    Assert.Same(originalPage, GetSelectedPageContent(window));
                    Assert.All(nav.Items.OfType<Controls.NavigationViewItem>(), static item => Assert.Equal(Visibility.Visible, item.Visibility));
                    Assert.NotNull(search.ItemsSource);
                    Assert.Contains(search.ItemsSource.OfType<DemoNavigationItem>(), static item => string.Equals(item.Route, "colors", StringComparison.Ordinal));

                    RaiseSearchKey(editor, window, Key.Enter);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    _ = Assert.IsType<GalleryColorsPage>(GetSelectedPageContent(window));

                    editor.Text = "info badge";
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.NotNull(search.ItemsSource);
                    Assert.Contains(search.ItemsSource.OfType<DemoNavigationItem>(), static item => string.Equals(item.Route, "navigation", StringComparison.Ordinal));

                    editor.Text = "person picture";
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.NotNull(search.ItemsSource);
                    Assert.Contains(search.ItemsSource.OfType<DemoNavigationItem>(), static item => string.Equals(item.Route, "data", StringComparison.Ordinal));
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }

        private static void AssertSettingsFooterSelected(MainWindow window)
        {
            Controls.NavigationView nav = Assert.IsType<Controls.NavigationView>(DemoTestHost.FindByName<Controls.NavigationView>(window, "DemoNav"), exactMatch: false);
            Controls.NavigationViewItem settings = Assert.IsType<Controls.NavigationViewItem>(DemoTestHost.FindByName<Controls.NavigationViewItem>(window, "SettingsNavigationItem"), exactMatch: false);
            Frame frame = Assert.IsType<Frame>(nav.Content, exactMatch: false);
            _ = Assert.IsType<GallerySettingsPage>(frame.Content);
            Assert.Same(settings, nav.SelectedFooterItem);
            Assert.Null(nav.SelectedItem);
        }

        private static void RaiseSearchKey(UIElement target, Window window, Key key)
        {
            using IDisposable keyModifiers = WpfTestSta.UseSyntheticKeyModifiers(ModifierKeys.None);
            target.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(window), 0, key)
            {
                RoutedEvent = UIElement.PreviewKeyDownEvent,
            });
        }

        // The four TreeView samples the Trees page hosts, all deliberately borderless.
        private static readonly string[] BorderlessTreeSampleNames =
            ["HierarchyTreeView", "SelectionTreeView", "MultiSelectTreeView", "ExpansionTreeView"];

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
        /// The search box is horizontally centered in the window and fits vertically within the title bar.
        /// </summary>
        [Fact]
        public Task MainWindow_TitleBarSearchBox_CentresInWindowAndFitsBarHeightAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                MainWindow? window = null;

                try
                {
                    window = new MainWindow
                    {
                        Width = 1200,
                        Height = 800,
                    };
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    Controls.TitleBar titleBar = FindVisualChild<Controls.TitleBar>(window)
                        ?? throw new InvalidOperationException("The shell title bar is missing.");
                    FrameworkElement search = FindVisualChildByName<FrameworkElement>(window, "NavSearchBox")
                        ?? throw new InvalidOperationException("The title bar search box is missing.");

                    // The title bar leaves room for caption buttons, while the gallery search box
                    // remains centered in the full window.
                    Assert.Equal(window.ActualWidth / 2.0, GetVisualCenterX(search, window), 1.0);

                    // Vertically the box must both sit centred and measure what it draws: while the
                    // field reserved a helper row it never showed, its layout box ran 9 dip taller
                    // than its chrome and the visible field sat high in the bar.
                    Point searchTopLeft = search.TransformToAncestor(titleBar).Transform(new Point(0, 0));
                    Assert.Equal(titleBar.ActualHeight / 2.0, searchTopLeft.Y + (search.ActualHeight / 2.0), 0.5);
                    Assert.True(
                        search.ActualHeight < 40.0,
                        string.Format(CultureInfo.InvariantCulture, "The search box must not reserve an unused helper row; it measured {0}.", search.ActualHeight));
                }
                finally
                {
                    window?.Close();
                }
            });
        }

        /// <summary>
        /// The Settings page renders its ordered accent palette as Fluence buttons.
        /// </summary>
        [Fact]
        public Task MainWindow_AccentColorButtons_UseButtonControlAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                MainWindow? window = null;

                try
                {
                    window = new MainWindow();
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    window.NavigateTo("settings");
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    List<Controls.Button> accentSwatchButtons = [.. FindVisualChildren<Controls.Button>(window).Where(static b => b.Tag is string hex && hex.Length > 0 && hex[0] == '#')];

                    List<string> expectedSwatches =
                    [
                        "#E80000",
                        "#F58809",
                        "#F5E70C",
                        "#2BDE11",
                        "#09C4DE",
                        "#AA04DE",
                        "#FF00E8",
                    ];

                    Assert.Equal(expectedSwatches, accentSwatchButtons.ConvertAll(static b => (string)b.Tag));
                    foreach (Controls.Button swatch in accentSwatchButtons)
                    {
                        _ = Assert.IsType<Controls.Button>(swatch, exactMatch: false);
                    }
                }
                finally
                {
                    window?.Close();
                }
            });
        }

        /// <summary>
        /// Settings uses combo boxes for theme, navigation style and backdrop, and a toggle switch for system theme watching.
        /// </summary>
        [Fact]
        public Task MainWindow_SettingsSelectors_UseExpectedControlsAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                MainWindow? window = null;

                try
                {
                    window = new MainWindow();
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    window.NavigateTo("settings");
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    _ = Assert.IsType<Controls.ComboBox>(FindVisualChildByName<Controls.ComboBox>(window, "AppThemeComboBox"), exactMatch: false);
                    _ = Assert.IsType<Controls.ComboBox>(FindVisualChildByName<Controls.ComboBox>(window, "NavigationStyleComboBox"), exactMatch: false);
                    _ = Assert.IsType<Controls.ComboBox>(FindVisualChildByName<Controls.ComboBox>(window, "BackdropComboBox"), exactMatch: false);
                    _ = Assert.IsType<Controls.ToggleSwitch>(FindVisualChildByName<Controls.ToggleSwitch>(window, "ThemeWatcherToggle"), exactMatch: false);
                }
                finally
                {
                    window?.Close();
                }
            });
        }

        /// <summary>
        /// Selecting the dark theme in Settings updates the current-theme label.
        /// </summary>
        [Fact]
        public Task MainWindow_AppThemeComboBox_UpdatesStateLabelAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                ApplicationThemeManager.Apply(ApplicationTheme.Auto, WindowBackdropType.Auto);
                MainWindow? window = null;

                try
                {
                    window = new MainWindow();
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    window.NavigateTo("settings");
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    Controls.ComboBox themeComboBox = Assert.IsType<Controls.ComboBox>(FindVisualChildByName<Controls.ComboBox>(window, "AppThemeComboBox"), exactMatch: false);
                    TextBlock themeStateLabel = Assert.IsType<TextBlock>(FindVisualChildByName<TextBlock>(window, "ThemeStateLabel"), exactMatch: false);

                    themeComboBox.SelectedIndex = 2;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    Assert.Equal("Current: Dark", themeStateLabel.Text, StringComparer.Ordinal);
                }
                finally
                {
                    window?.Close();
                }
            });
        }

        /// <summary>
        /// The left- and right-icon button samples render their assigned glyphs.
        /// </summary>
        [Fact]
        public Task MainWindow_DemoButtons_RenderTheirIconsAsync()
        {
            return WpfTestSta.RunOnStaAsync(async static () =>
            {
                MainWindow? window = null;

                try
                {
                    window = new MainWindow();
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    await SelectMainWindowNavPageAsync(window, window.Dispatcher, "Buttons").ConfigureAwait(true);

                    Controls.Button iconLeftButton = Assert.IsType<Controls.Button>(FindFluentButtonByContent(window, "Icon Left"), exactMatch: false);
                    Controls.Button iconRightButton = Assert.IsType<Controls.Button>(FindFluentButtonByContent(window, "Icon Right"), exactMatch: false);

                    AssertButtonShowsGlyph(iconLeftButton, "\uE774");
                    AssertButtonShowsGlyph(iconRightButton, "\uE8D6");
                }
                finally
                {
                    window?.Close();
                }
            });
        }

        /// <summary>
        /// Both standard button sample icons use the primary text brush.
        /// </summary>
        [Fact]
        public Task MainWindow_StandardDemoButtonIcons_UsePrimaryTextBrushAsync()
        {
            return WpfTestSta.RunOnStaAsync(async static () =>
            {
                Application application = WpfTestSta.EnsureApplication();
                ApplicationThemeManager.Apply(ApplicationTheme.Light, WindowBackdropType.None);
                MainWindow? window = null;

                try
                {
                    window = new MainWindow();
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    await SelectMainWindowNavPageAsync(window, window.Dispatcher, "Buttons").ConfigureAwait(true);

                    Controls.Button iconLeftButton = Assert.IsType<Controls.Button>(FindFluentButtonByContent(window, "Icon Left"), exactMatch: false);
                    Controls.Button iconRightButton = Assert.IsType<Controls.Button>(FindFluentButtonByContent(window, "Icon Right"), exactMatch: false);
                    SolidColorBrush expectedBrush = Assert.IsType<SolidColorBrush>(application.Resources["TextFillColorPrimaryBrush"]);

                    TextBlock iconLeftGlyph = Assert.IsType<TextBlock>(FindButtonIconTextBlock(iconLeftButton), exactMatch: false);
                    TextBlock iconRightGlyph = Assert.IsType<TextBlock>(FindButtonIconTextBlock(iconRightButton), exactMatch: false);

                    _ = Assert.IsType<SolidColorBrush>(iconLeftGlyph.Foreground, exactMatch: false);
                    _ = Assert.IsType<SolidColorBrush>(iconRightGlyph.Foreground, exactMatch: false);
                    Assert.Equal(expectedBrush.Color, ((SolidColorBrush)iconLeftGlyph.Foreground).Color);
                    Assert.Equal(expectedBrush.Color, ((SolidColorBrush)iconRightGlyph.Foreground).Color);
                }
                finally
                {
                    window?.Close();
                }
            });
        }

        /// <summary>
        /// Selecting a gallery destination in the shell opens content containing the controls advertised for that page.
        /// </summary>
        [Fact]
        public Task MainWindow_TabSelection_ActivatesExpectedContentAsync()
        {
            return WpfTestSta.RunOnStaAsync(async static () =>
            {
                MainWindow? window = null;

                try
                {
                    window = new MainWindow();
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    await SelectMainWindowNavPageAsync(window, window.Dispatcher, "Buttons").ConfigureAwait(true);
                    Assert.NotNull(FindFluentButtonByContent(window, "Icon Left"));

                    await SelectMainWindowNavPageAsync(window, window.Dispatcher, "Inputs").ConfigureAwait(true);
                    Assert.NotNull(FindVisualChildByName<Controls.TextBox>(window, "CharCountTextBox"));

                    await SelectMainWindowNavPageAsync(window, window.Dispatcher, "Selection").ConfigureAwait(true);
                    Assert.NotNull(FindVisualChildByName<Controls.ToggleSwitch>(window, "WorkToggleSwitch"));

                    await SelectMainWindowNavPageAsync(window, window.Dispatcher, "Selection").ConfigureAwait(true);
                    Assert.NotNull(FindVisualChildByName<Controls.ComboBox>(window, "SelectionDemoCombo"));

                    await SelectMainWindowNavPageAsync(window, window.Dispatcher, "Status").ConfigureAwait(true);
                    Assert.NotNull(FindVisualChildByName<Controls.ProgressBar>(window, "StepProgressBar"));

                    await SelectMainWindowNavPageAsync(window, window.Dispatcher, "Data").ConfigureAwait(true);
                    Assert.NotNull(FindVisualChildByName<Controls.ListView>(window, "BoundListView"));
                }
                finally
                {
                    window?.Close();
                }
            });
        }

        /// <summary>
        /// The navigation pane lists gallery pages as flat entries without category badges.
        /// </summary>
        [Fact]
        public Task MainWindow_NavigationView_UsesFlatGalleryTaxonomyAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                MainWindow? window = null;

                try
                {
                    window = new MainWindow();
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    Controls.NavigationView nav = Assert.IsType<Controls.NavigationView>(window.FindName("DemoNav"));
                    List<string> pages = [];
                    foreach (object? obj in nav.Items)
                    {
                        if (obj is not Controls.NavigationViewItem item || item.Content is not string content)
                        {
                            continue;
                        }

                        Assert.Null(item.InfoBadge);
                        pages.Add(content);
                    }

                    Assert.Contains("Home", pages, StringComparer.Ordinal);
                    Assert.Contains("Buttons", pages, StringComparer.Ordinal);
                    Assert.Contains("Selection", pages, StringComparer.Ordinal);
                    Assert.Contains("Inputs", pages, StringComparer.Ordinal);
                    Assert.Contains("Typography", pages, StringComparer.Ordinal);
                    Assert.Contains("Icons", pages, StringComparer.Ordinal);
                    Assert.False(pages.Contains("Windowing"), "Windowing controls should move to Settings rather than the main navigation list.");
                    Assert.False(pages.Contains("Button"), "Demo navigation should use grouped pages, not generated per-control pages.");
                    Assert.False(pages.Contains("Fundamentals"), "Demo navigation should not expose the old Fundamentals section.");
                }
                finally
                {
                    window?.Close();
                }
            });
        }

        /// <summary>
        /// The gallery window starts with minimize, maximize and close enabled, and its close button visible.
        /// </summary>
        [Fact]
        public Task MainWindow_CaptionButtons_DefaultOverridesAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                MainWindow? window = null;

                try
                {
                    window = new MainWindow();
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    Assert.True(window.IsMinimizable);
                    Assert.True(window.IsMaximizable);
                    Assert.True(window.IsClosable);

                    Button closeButton = Assert.IsType<Button>(window.Template.FindName("PART_CloseButton", window));
                    Assert.Equal(Visibility.Visible, closeButton.Visibility);
                }
                finally
                {
                    window?.Close();
                }
            });
        }

        /// <summary>
        /// The watcher starts enabled and its status label follows the Settings toggle.
        /// </summary>
        [Fact]
        public Task MainWindow_ThemeWatcherToggle_UpdatesLabelAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                MainWindow? window = null;

                try
                {
                    window = new MainWindow();
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    window.NavigateTo("settings");
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    Controls.ToggleSwitch toggle = Assert.IsType<Controls.ToggleSwitch>(FindVisualChildByName<Controls.ToggleSwitch>(window, "ThemeWatcherToggle"), exactMatch: false);
                    TextBlock label = Assert.IsType<TextBlock>(FindVisualChildByName<TextBlock>(window, "SystemThemeLabel"), exactMatch: false);

                    Assert.True(toggle.IsChecked is true, "ThemeWatcherToggle should default to checked.");
                    Assert.Equal("Watching: Yes", label.Text, StringComparer.Ordinal);

                    toggle.IsChecked = false;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    Assert.Equal("Watching: No", label.Text, StringComparer.Ordinal);
                }
                finally
                {
                    window?.Close();
                }
            });
        }

        /// <summary>
        /// The icon in the left-icon button is vertically centered within the button.
        /// </summary>
        [Fact]
        public Task MainWindow_IconLeftButton_IconIsVerticallyCenteredAsync()
        {
            return WpfTestSta.RunOnStaAsync(async static () =>
            {
                MainWindow? window = null;

                try
                {
                    window = new MainWindow();
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    await SelectMainWindowNavPageAsync(window, window.Dispatcher, "Buttons").ConfigureAwait(true);

                    Controls.Button button = Assert.IsType<Controls.Button>(FindFluentButtonByContent(window, "Icon Left"), exactMatch: false);

                    TextBlock glyphTextBlock = Assert.IsType<TextBlock>(FindButtonGlyphTextBlock(button, "\uE774"), exactMatch: false);
                    Point buttonOrigin = button.TransformToAncestor(window).Transform(new Point(0, 0));
                    Point glyphOrigin = glyphTextBlock.TransformToAncestor(window).Transform(new Point(0, 0));
                    double buttonCenterY = buttonOrigin.Y + (button.ActualHeight / 2.0);
                    double glyphCenterY = glyphOrigin.Y + (glyphTextBlock.ActualHeight / 2.0);

                    Assert.Equal(buttonCenterY, glyphCenterY, 1.0);
                }
                finally
                {
                    window?.Close();
                }
            });
        }

        /// <summary>
        /// Both the left- and right-icon samples keep their glyphs within the button bounds.
        /// </summary>
        [Fact]
        public Task MainWindow_StandardButtonIcons_AreInsideButtonBoundsAsync()
        {
            return WpfTestSta.RunOnStaAsync(async static () =>
            {
                MainWindow? window = null;

                try
                {
                    window = new MainWindow();
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    await SelectMainWindowNavPageAsync(window, window.Dispatcher, "Buttons").ConfigureAwait(true);

                    Controls.Button iconLeftButton = Assert.IsType<Controls.Button>(FindFluentButtonByContent(window, "Icon Left"), exactMatch: false);
                    Controls.Button iconRightButton = Assert.IsType<Controls.Button>(FindFluentButtonByContent(window, "Icon Right"), exactMatch: false);

                    AssertGlyphWithinButtonBounds(window, iconLeftButton, "\uE774");
                    AssertGlyphWithinButtonBounds(window, iconRightButton, "\uE8D6");
                }
                finally
                {
                    window?.Close();
                }
            });
        }

        /// <summary>
        /// Choosing the second entry in the three-item combo updates its selected index.
        /// </summary>
        [Fact]
        public Task MainWindow_SelectionDemoCombo_SelectionUpdatesIndexAsync()
        {
            return WpfTestSta.RunOnStaAsync(async static () =>
            {
                MainWindow? window = null;

                try
                {
                    window = new MainWindow();
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    await SelectMainWindowNavPageAsync(window, window.Dispatcher, "Selection").ConfigureAwait(true);

                    Controls.ComboBox combo = Assert.IsType<Controls.ComboBox>(FindVisualChildByName<Controls.ComboBox>(window, "SelectionDemoCombo"), exactMatch: false);
                    Assert.Equal(3, combo.Items.Count);

                    combo.SelectedIndex = 1;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    Assert.Equal(1, combo.SelectedIndex);
                }
                finally
                {
                    window?.Close();
                }
            });
        }

        /// <summary>
        /// The unbound combo boxes start without a selection, while the bound and editable samples select Alpha.
        /// </summary>
        [Fact]
        public Task MainWindow_ComboBoxPage_InitialComboBoxesHaveNoSelectionAsync()
        {
            return WpfTestSta.RunOnStaAsync(async static () =>
            {
                MainWindow? window = null;

                try
                {
                    window = new MainWindow();
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    await SelectMainWindowNavPageAsync(window, window.Dispatcher, "Selection").ConfigureAwait(true);
                    Controls.NavigationView nav = Assert.IsType<Controls.NavigationView>(window.FindName("DemoNav"));

                    DependencyObject selectedContent = Assert.IsType<DependencyObject>(nav.Content, exactMatch: false);

                    List<Controls.ComboBox> comboBoxes = [.. FindVisualChildren<Controls.ComboBox>(selectedContent)];
                    Controls.ComboBox bound = Assert.IsType<Controls.ComboBox>(FindVisualChildByName<Controls.ComboBox>(selectedContent, "ItemsSourceDemoCombo"), exactMatch: false);
                    Controls.ComboBox editable = Assert.IsType<Controls.ComboBox>(FindVisualChildByName<Controls.ComboBox>(selectedContent, "EditableDemoCombo"), exactMatch: false);
                    Assert.Contains(bound, comboBoxes);
                    Assert.Contains(editable, comboBoxes);
                    Assert.Equal(3, comboBoxes.Count(comboBox => !ReferenceEquals(comboBox, bound) && !ReferenceEquals(comboBox, editable)));

                    foreach (Controls.ComboBox comboBox in comboBoxes.Where(comboBox => !ReferenceEquals(comboBox, bound) && !ReferenceEquals(comboBox, editable)))
                    {
                        Assert.Equal(-1, comboBox.SelectedIndex);
                    }

                    Assert.Equal(0, bound.SelectedIndex);
                    Assert.Equal("Alpha", bound.SelectedItem);
                    Assert.Equal(0, editable.SelectedIndex);
                    Assert.Equal("Alpha", editable.SelectedItem);
                }
                finally
                {
                    window?.Close();
                }
            });
        }

        /// <summary>
        /// Selecting Buttons through the gallery's navigation view leaves an item selected.
        /// </summary>
        [Fact]
        public Task DemoMainWindow_SelectingNavPage_DoesNotThrowAsync()
        {
            return WpfTestSta.RunOnStaAsync(async static () =>
            {
                ApplicationThemeManager.Apply(ApplicationTheme.Auto, WindowBackdropType.Auto);
                ApplicationAccentColorManager.ApplySystemAccent();

                MainWindow? window = null;

                try
                {
                    window = new MainWindow();
                    window.Show();
                    window.UpdateLayout();

                    Controls.NavigationView nav = Assert.IsType<Controls.NavigationView>(window.FindName("DemoNav"));

                    await SelectMainWindowNavPageAsync(window, window.Dispatcher, "Buttons").ConfigureAwait(true);
                    Assert.NotNull(nav.SelectedItem);
                }
                finally
                {
                    window?.Close();
                }
            });
        }

        /// <summary>
        /// Both slider orientations display ticks with a positive interval.
        /// </summary>
        [Fact]
        public Task GalleryInputsPage_SliderSamplesIncludeHorizontalAndVerticalTicksAsync()
        {
            return DemoTestHost.RunDemoPageTestAsync(static () => new GalleryInputsPage(), static window =>
            {
                Controls.Slider horizontal = Assert.IsType<Controls.Slider>(FindVisualChildByName<Controls.Slider>(window, "HorizontalTickSlider"), exactMatch: false);
                Controls.Slider vertical = Assert.IsType<Controls.Slider>(FindVisualChildByName<Controls.Slider>(window, "VerticalTickSlider"), exactMatch: false);

                Assert.NotEqual(TickPlacement.None, horizontal.TickPlacement);
                Assert.NotEqual(TickPlacement.None, vertical.TickPlacement);
                Assert.True(horizontal.TickFrequency > 0);
                Assert.True(vertical.TickFrequency > 0);
            });
        }

        /// <summary>
        /// Moving a list row between hosts updates its content alignment without leaving a binding error.
        /// </summary>
        [Fact]
        public Task GalleryLists_RowAlignmentSurvivesReparentingAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                using BindingErrorListener listener = new();
                PresentationTraceSources.Refresh();
                TraceSource trace = PresentationTraceSources.DataBindingSource;
                SourceLevels level = trace.Switch.Level;
                _ = trace.Listeners.Add(listener);
                trace.Switch.Level = SourceLevels.Error;
                ListViewItem row = new() { Content = "Quarterly report" };
                Window window = DemoTestHost.CreateHostWindow(row);
                try
                {
                    Assert.Equal(HorizontalAlignment.Left, row.HorizontalContentAlignment);
                    Assert.Equal(VerticalAlignment.Center, row.VerticalContentAlignment);
                    Controls.ListView list = new();
                    Style style = new(typeof(ListViewItem));
                    style.Setters.Add(new Setter(System.Windows.Controls.Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Right));
                    style.Setters.Add(new Setter(System.Windows.Controls.Control.VerticalContentAlignmentProperty, VerticalAlignment.Top));
                    list.ItemContainerStyle = style;
                    window.Content = list;
                    _ = list.Items.Add(row);
                    window.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Equal(HorizontalAlignment.Right, row.HorizontalContentAlignment);
                    Assert.Equal(VerticalAlignment.Top, row.VerticalContentAlignment);
                    list.Items.Clear();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.DoesNotContain(listener.Messages, static message =>
                        message.Contains("ListViewItem", StringComparison.Ordinal) && message.Contains("ContentAlignment", StringComparison.Ordinal));
                }
                finally
                {
                    trace.Listeners.Remove(listener);
                    trace.Switch.Level = level;
                    DemoTestHost.CloseWindow(window);
                }
            });
        }

        /// <summary>
        /// Opening the Buttons page produces no WPF data-binding errors.
        /// </summary>
        [Fact]
        public Task GalleryButtonsPage_LoadsWithoutDataBindingErrorsAsync()
        {
            // Regression: the flyout ShadowCaster in DropDownButton, SplitButton and ToggleSplitButton bound its
            // MinWidth by ElementName from inside the Popup, which logged "Cannot find source for binding with
            // reference 'ElementName=OuterBorder'" (Data Error 4) on every page load.
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                using BindingErrorListener listener = new();
                PresentationTraceSources.Refresh();
                SourceLevels previousLevel = PresentationTraceSources.DataBindingSource.Switch.Level;
                _ = PresentationTraceSources.DataBindingSource.Listeners.Add(listener);
                PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Error;
                Window window = new()
                {
                    Width = 900,
                    Height = 700,
                    Content = new GalleryButtonsPage(),
                };

                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    Assert.True(listener.Messages.Count is 0, string.Join(Environment.NewLine, listener.Messages));
                }
                finally
                {
                    PresentationTraceSources.DataBindingSource.Listeners.Remove(listener);
                    PresentationTraceSources.DataBindingSource.Switch.Level = previousLevel;
                    CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Two radar icons share a storyboard definition but play and replay their sweeps independently.
        /// </summary>
        [Fact]
        public Task GalleryButtonsPage_RadarSweepReplaysIndependentlyAsync()
        {
            return WpfTestSta.RunOnStaAsync(static async () =>
            {
                bool? previousMotion = MotionHelper.OverrideIsMotionEnabled;
                Window window = DemoTestHost.CreateHostWindow(new GalleryButtonsPage());
                try
                {
                    MotionHelper.OverrideIsMotionEnabled = true;
                    Controls.AnimatedIcon first = Assert.IsType<Controls.AnimatedIcon>(FindVisualChildByName<Controls.AnimatedIcon>(window, "AnimatedSample"));
                    Controls.AnimatedIcon second = Assert.IsType<Controls.AnimatedIcon>(FindVisualChildByName<Controls.AnimatedIcon>(window, "SecondAnimatedSample"));
                    Assert.Same(first.Source, second.Source);
                    Assert.NotNull(first.Source);
                    Storyboard sweep = Assert.IsType<Storyboard>(Assert.Single(first.Source.Transitions).Storyboard);
                    DoubleAnimation rotation = Assert.IsType<DoubleAnimation>(Assert.Single(sweep.Children));
                    Assert.Equal(TimeSpan.FromSeconds(2), rotation.Duration.TimeSpan);
                    Assert.Equal(360.0, rotation.To);

                    first.BringIntoView();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    FrameworkElement firstHost = Assert.IsType<Border>(first.Template.FindName("PART_IconHost", first));
                    FrameworkElement secondHost = Assert.IsType<Border>(second.Template.FindName("PART_IconHost", second));
                    Controls.Button firstButton = DemoTestHost.FindVisualChildren<Controls.Button>(window).Single(button => ReferenceEquals(button.Tag, first));
                    Controls.Button secondButton = DemoTestHost.FindVisualChildren<Controls.Button>(window).Single(button => ReferenceEquals(button.Tag, second));

                    foreach ((Controls.AnimatedIcon icon, Controls.Button button) in new[] { (first, firstButton), (second, secondButton) })
                    {
                        Point iconBottom = icon.TranslatePoint(new Point(icon.ActualWidth / 2, icon.ActualHeight), window);
                        Point buttonTop = button.TranslatePoint(new Point(button.ActualWidth / 2, 0), window);
                        Assert.InRange(Math.Abs(iconBottom.X - buttonTop.X), 0, 1);
                        Assert.InRange(buttonTop.Y - iconBottom.Y, 11, 13);
                    }

                    firstButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                    Assert.True(first.IsPlaying);
                    RotateTransform firstSweep = Assert.IsType<RotateTransform>(firstHost.RenderTransform);
                    Assert.True(await DispatcherWaits.WaitUntilAsync(window.Dispatcher, 3000, () => firstSweep.Angle > 90).ConfigureAwait(true));
                    Assert.False(second.IsPlaying);
                    Assert.Equal(0, Assert.IsType<RotateTransform>(secondHost.RenderTransform).Angle);

                    firstButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                    Assert.True(first.IsPlaying);
                    Assert.NotSame(firstSweep, firstHost.RenderTransform);
                    secondButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                    Assert.True(second.IsPlaying);
                    Assert.True(await DispatcherWaits.WaitUntilAsync(window.Dispatcher, 3000, () => !first.IsPlaying && !second.IsPlaying).ConfigureAwait(true));
                    Assert.Equal(0, Assert.IsType<RotateTransform>(firstHost.RenderTransform).Angle);
                    Assert.Equal(0, Assert.IsType<RotateTransform>(secondHost.RenderTransform).Angle);
                }
                finally
                {
                    CloseWindowAndDrain(window);
                    MotionHelper.OverrideIsMotionEnabled = previousMotion;
                }
            });
        }

        /// <summary>
        /// Clicking the pie image button displays its automation name in the adjacent output.
        /// </summary>
        [Fact]
        public Task GalleryButtonsPage_GraphicalButtonClickReportsAutomationNameAsync()
        {
            return DemoTestHost.RunDemoPageTestAsync(static () => new GalleryButtonsPage(), static window =>
            {
                Controls.Button button = Assert.IsType<Controls.Button>(FindVisualChildByName<Controls.Button>(window, "GraphicalButton"), exactMatch: false);
                TextBlock output = Assert.IsType<TextBlock>(FindVisualChildByName<TextBlock>(window, "GraphicalButtonOutputText"), exactMatch: false);
                Image image = Assert.IsType<Image>(button.Content, exactMatch: false);

                Assert.NotNull(image.Source);
                Assert.Equal(50.0, button.Width, 0.1);
                Assert.Equal(50.0, button.Height, 0.1);
                Assert.True(string.IsNullOrWhiteSpace(output.Text), "The graphical sample output starts empty.");

                button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                WpfTestSta.DrainDispatcher(window.Dispatcher);

                Assert.Equal("You clicked: Pie", output.Text, StringComparer.Ordinal);
            });
        }

        /// <summary>
        /// Each click on the repeat-button sample increments the count displayed beside it.
        /// </summary>
        [Fact]
        public Task GalleryButtonsPage_RepeatButtonIncrementsNearbyCountTextAsync()
        {
            return DemoTestHost.RunDemoPageTestAsync(static () => new GalleryButtonsPage(), static window =>
            {
                Controls.RepeatButton button = Assert.IsType<Controls.RepeatButton>(FindVisualChildByName<Controls.RepeatButton>(window, "RepeatCounterButton"), exactMatch: false);
                TextBlock count = Assert.IsType<TextBlock>(FindVisualChildByName<TextBlock>(window, "RepeatButtonCountText"), exactMatch: false);
                Controls.RepeatButton? accentRepeat = FindRepeatButtonByContent(window, "Accent repeat");

                Assert.Null(accentRepeat);
                Assert.Equal("Clicks: 0", count.Text, StringComparer.Ordinal);

                button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                WpfTestSta.DrainDispatcher(window.Dispatcher);

                Assert.Equal("Clicks: 2", count.Text, StringComparer.Ordinal);
            });
        }

        /// <summary>
        /// Toggling Wrap text updates the adjacent On or Off label, and the separate three-state example supports an indeterminate value.
        /// </summary>
        [Fact]
        public Task GalleryButtonsPage_ToggleButtonSampleUpdatesStateTextAsync()
        {
            return DemoTestHost.RunDemoPageTestAsync(static () => new GalleryButtonsPage(), static window =>
            {
                Controls.ToggleButton wrapToggle = Assert.IsType<Controls.ToggleButton>(FindVisualChildByName<Controls.ToggleButton>(window, "WrapToggleButton"), exactMatch: false);
                Controls.ToggleButton threeStateToggle = Assert.IsType<Controls.ToggleButton>(FindVisualChildByName<Controls.ToggleButton>(window, "ThreeStateToggleButton"), exactMatch: false);
                TextBlock stateText = Assert.IsType<TextBlock>(FindVisualChildByName<TextBlock>(window, "ToggleButtonStateText"), exactMatch: false);

                Assert.True(threeStateToggle.IsThreeState, "The three-state sample should opt into IsThreeState.");
                Assert.Equal("Wrap text: Off", stateText.Text, StringComparer.Ordinal);

                wrapToggle.IsChecked = true;
                WpfTestSta.DrainDispatcher(window.Dispatcher);
                Assert.Equal("Wrap text: On", stateText.Text, StringComparer.Ordinal);

                wrapToggle.IsChecked = false;
                WpfTestSta.DrainDispatcher(window.Dispatcher);
                Assert.Equal("Wrap text: Off", stateText.Text, StringComparer.Ordinal);
            });
        }

        /// <summary>
        /// Clicking the primary half of the split toggle switches the list-formatting label between Off and Bulleted list.
        /// </summary>
        [Fact]
        public Task GalleryButtonsPage_ToggleSplitButtonSampleTogglesStateTextAsync()
        {
            return DemoTestHost.RunDemoPageTestAsync(static () => new GalleryButtonsPage(), static window =>
            {
                Controls.ToggleSplitButton listToggle = Assert.IsType<Controls.ToggleSplitButton>(FindVisualChildByName<Controls.ToggleSplitButton>(window, "ListToggleSplitButton"), exactMatch: false);
                TextBlock stateText = Assert.IsType<TextBlock>(FindVisualChildByName<TextBlock>(window, "ToggleSplitButtonStateText"), exactMatch: false);

                Assert.Equal("List formatting: Off", stateText.Text, StringComparer.Ordinal);

                Button primary = Assert.IsType<Button>(listToggle.Template?.FindName("PART_PrimaryButton", listToggle));

                primary.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                WpfTestSta.DrainDispatcher(window.Dispatcher);

                Assert.True(listToggle.IsChecked, "Clicking the primary half should check the sample.");
                Assert.Equal("List formatting: Bulleted list", stateText.Text, StringComparer.Ordinal);

                primary.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                WpfTestSta.DrainDispatcher(window.Dispatcher);

                Assert.False(listToggle.IsChecked, "A second primary click should uncheck the sample.");
                Assert.Equal("List formatting: Off", stateText.Text, StringComparer.Ordinal);
            });
        }

        /// <summary>
        /// The Selection page demonstrates two-state and three-state checkboxes, including Select all turning indeterminate when one option is cleared.
        /// </summary>
        [Fact]
        public Task GallerySelectionPage_CheckBoxSamplesMatchWinUIGalleryStatesAsync()
        {
            return DemoTestHost.RunDemoPageTestAsync(static () => new GallerySelectionPage(), static window =>
            {
                Controls.CheckBox twoState = Assert.IsType<Controls.CheckBox>(FindVisualChildByName<Controls.CheckBox>(window, "TwoStateCheckBox"), exactMatch: false);
                Controls.CheckBox threeState = Assert.IsType<Controls.CheckBox>(FindVisualChildByName<Controls.CheckBox>(window, "ThreeStateCheckBox"), exactMatch: false);
                Controls.CheckBox selectAll = Assert.IsType<Controls.CheckBox>(FindVisualChildByName<Controls.CheckBox>(window, "SelectAllCheckBox"), exactMatch: false);
                Controls.CheckBox optionOne = Assert.IsType<Controls.CheckBox>(FindVisualChildByName<Controls.CheckBox>(window, "OptionOneCheckBox"), exactMatch: false);
                Controls.CheckBox optionTwo = Assert.IsType<Controls.CheckBox>(FindVisualChildByName<Controls.CheckBox>(window, "OptionTwoCheckBox"), exactMatch: false);
                Controls.CheckBox optionThree = Assert.IsType<Controls.CheckBox>(FindVisualChildByName<Controls.CheckBox>(window, "OptionThreeCheckBox"), exactMatch: false);

                Assert.False(twoState.IsThreeState);
                Assert.True(threeState.IsThreeState);

                selectAll.IsChecked = true;
                WpfTestSta.DrainDispatcher(window.Dispatcher);

                Assert.True(optionOne.IsChecked.GetValueOrDefault());
                Assert.True(optionTwo.IsChecked.GetValueOrDefault());
                Assert.True(optionThree.IsChecked.GetValueOrDefault());

                optionTwo.IsChecked = false;
                WpfTestSta.DrainDispatcher(window.Dispatcher);

                Assert.Null(selectAll.IsChecked);
            });
        }

        /// <summary>
        /// The Selection page includes both rating samples and a work toggle that starts and stops the indeterminate progress ring.
        /// </summary>
        [Fact]
        public Task GallerySelectionPage_RatingAndRequestedToggleSamplesArePresentAsync()
        {
            return DemoTestHost.RunDemoPageTestAsync(static () => new GallerySelectionPage(), static window =>
            {
                Controls.RatingControl rating = Assert.IsType<Controls.RatingControl>(FindVisualChildByName<Controls.RatingControl>(window, "RatingSample"), exactMatch: false);
                Controls.RatingControl readOnlyRating = Assert.IsType<Controls.RatingControl>(FindVisualChildByName<Controls.RatingControl>(window, "ReadOnlyRatingSample"), exactMatch: false);
                TextBlock workHeader = Assert.IsType<TextBlock>(FindVisualChildByName<TextBlock>(window, "WorkToggleHeaderText"), exactMatch: false);
                Controls.ToggleSwitch workToggle = Assert.IsType<Controls.ToggleSwitch>(FindVisualChildByName<Controls.ToggleSwitch>(window, "WorkToggleSwitch"), exactMatch: false);
                TextBlock workLabel = Assert.IsType<TextBlock>(FindVisualChildByName<TextBlock>(window, "WorkToggleStateText"), exactMatch: false);
                Controls.ProgressRing ring = Assert.IsType<Controls.ProgressRing>(FindVisualChildByName<Controls.ProgressRing>(window, "WorkToggleProgressRing"), exactMatch: false);

                Assert.Equal(1, CountVisualChildren<Controls.ToggleSwitch>(window));
                Assert.Null(FindVisualChildByName<Controls.ToggleSwitch>(window, "SimpleToggleSwitch"));
                Assert.Null(FindVisualChildByName<TextBlock>(window, "SimpleToggleStateText"));
                Assert.Equal("Toggle work", workHeader.Text, StringComparer.Ordinal);
                Assert.True(workToggle.IsChecked.GetValueOrDefault());
                Assert.Equal("On", workLabel.Text, StringComparer.Ordinal);
                Assert.True(ring.IsIndeterminate);
                Assert.Equal(new Thickness(24, 0, 0, 0), ring.Margin);

                workToggle.IsChecked = false;
                WpfTestSta.DrainDispatcher(window.Dispatcher);
                Assert.False(ring.IsActive);

                workToggle.IsChecked = true;
                WpfTestSta.DrainDispatcher(window.Dispatcher);
                Assert.True(ring.IsActive);
            });
        }

        /// <summary>
        /// The Trees page includes a tree that allows multiple selection.
        /// </summary>
        [Fact]
        public Task GalleryTreesPage_IncludesMultipleSelectionTreeViewAsync()
        {
            return DemoTestHost.RunDemoPageTestAsync(static () => new GalleryTreesPage(), static window =>
            {
                Controls.TreeView treeView = Assert.IsType<Controls.TreeView>(FindVisualChildByName<Controls.TreeView>(window, "MultiSelectTreeView"), exactMatch: false);

                Assert.Equal(TreeViewSelectionMode.Multiple, treeView.SelectionMode);
            });
        }

        /// <summary>
        /// The Layout page's expander starts collapsed.
        /// </summary>
        [Fact]
        public Task GalleryLayoutPage_ExpanderStartsCollapsedAsync()
        {
            return DemoTestHost.RunDemoPageTestAsync(static () => new GalleryLayoutPage(), static window =>
            {
                Controls.Expander expander = Assert.IsType<Controls.Expander>(FindVisualChildByName<Controls.Expander>(window, "AdvancedOptionsExpander"), exactMatch: false);

                Assert.False(expander.IsExpanded, "Layout page Expander sample should be collapsed by default.");
            });
        }

        /// <summary>
        /// The list box switches among single, multiple and extended selection, and reports five selected items after Select all.
        /// </summary>
        [Fact]
        public Task GalleryDataPage_ListBoxSamplesExposeSelectionModesAsync()
        {
            return DemoTestHost.RunDemoPageTestAsync(static () => new GalleryDataPage(), static window =>
            {
                Controls.ListBox list = Assert.IsType<Controls.ListBox>(FindVisualChildByName<Controls.ListBox>(window, "SelectionListBox"), exactMatch: false);
                Controls.ComboBox mode = Assert.IsType<Controls.ComboBox>(FindVisualChildByName<Controls.ComboBox>(window, "ListBoxSelectionModeOption"), exactMatch: false);
                TextBlock count = Assert.IsType<TextBlock>(FindVisualChildByName<TextBlock>(window, "ListBoxSelectionCountLabel"), exactMatch: false);

                Assert.Equal(SelectionMode.Single, list.SelectionMode);
                Assert.Equal(5, list.Items.Count);
                mode.SelectedIndex = 1;
                Assert.Equal(SelectionMode.Multiple, list.SelectionMode);
                mode.SelectedIndex = 2;
                Assert.Equal(SelectionMode.Extended, list.SelectionMode);
                list.SelectAll();
                Assert.Equal(5, list.SelectedItems.Count);
                Assert.Contains("5", count.Text, StringComparison.Ordinal);
            });
        }

        /// <summary>
        /// The Data samples use themed list borders while the Trees samples display borderless tree controls.
        /// </summary>
        [Fact]
        public async Task GalleryDataAndTreeSamplesExposeThemedBordersAsync()
        {
            await DemoTestHost.RunDemoPageTestAsync(static () => new GalleryDataPage(), static window =>
            {
                AssertControlHasThemedBorder(Assert.IsType<Controls.ListView>(FindVisualChildByName<Controls.ListView>(window, "BoundListView"), exactMatch: false));
                AssertControlHasThemedBorder(Assert.IsType<Controls.ListBox>(FindVisualChildByName<Controls.ListBox>(window, "SelectionListBox"), exactMatch: false));
            }).ConfigureAwait(true);

            // The tree samples carry no card of their own: the WinUI 3 Gallery's TreeView page
            // shows the control directly on the sample surface, and the library default is a
            // transparent, borderless TreeView. Collection samples on the Data pages above keep
            // their themed border, which is what the Gallery's own list samples show.
            await DemoTestHost.RunDemoPageTestAsync(static () => new GalleryTreesPage(), static window =>
            {
                foreach (string name in BorderlessTreeSampleNames)
                {
                    Controls.TreeView tree = Assert.IsType<Controls.TreeView>(FindVisualChildByName<Controls.TreeView>(window, name), exactMatch: false);
                    Assert.Equal(new Thickness(0), tree.BorderThickness);
                }
            }).ConfigureAwait(true);
        }

        /// <summary>
        /// The enable checkbox changes the standard sample button independently of the other button examples.
        /// </summary>
        [Fact]
        public Task GalleryButtonsPage_EnableCheckBoxControlsOnlyTheStandardButtonAsync()
        {
            return DemoTestHost.RunDemoPageTestAsync(static () => new GalleryButtonsPage(), static window =>
            {
                Controls.CheckBox enable = Assert.IsType<Controls.CheckBox>(FindVisualChildByName<Controls.CheckBox>(window, "ButtonEnableCheckBox"), exactMatch: false);
                Controls.Button standard = Assert.IsType<Controls.Button>(FindFluentButtonByContent(window, "Standard XAML button"), exactMatch: false);
                Controls.Button accent = Assert.IsType<Controls.Button>(FindFluentButtonByContent(window, "Accent style button"), exactMatch: false);
                Controls.Button subtle = Assert.IsType<Controls.Button>(FindFluentButtonByContent(window, "Subtle style button"), exactMatch: false);
                Controls.Button? disabled = FindFluentButtonByContent(window, "Disabled");

                Assert.Null(disabled);

                Assert.True(standard.IsEnabled);
                Assert.True(accent.IsEnabled);
                Assert.True(subtle.IsEnabled);

                enable.IsChecked = false;
                WpfTestSta.DrainDispatcher(window.Dispatcher);
                window.UpdateLayout();

                Assert.False(standard.IsEnabled, "Enable toggle should disable the Standard button.");
                Assert.True(accent.IsEnabled, "The Accent button lives in its own sample and must not follow the Standard sample's toggle.");
                Assert.True(subtle.IsEnabled, "The Subtle button lives in its own sample and must not follow the Standard sample's toggle.");
            });
        }

        /// <summary>
        /// Subtle buttons have transparent borders at rest, and the old Bold and Pinned toggle examples are absent.
        /// </summary>
        [Fact]
        public Task GalleryButtonsPage_SubtleButtonsUseWinUiTransparentRestBorderAndToggleButtonSampleIsRemovedAsync()
        {
            return DemoTestHost.RunDemoPageTestAsync(static () => new GalleryButtonsPage(), static window =>
            {
                Controls.Button subtle = Assert.IsType<Controls.Button>(FindFluentButtonByContent(window, "Subtle style button"), exactMatch: false);
                Controls.Button refresh = Assert.IsType<Controls.Button>(FindFluentButtonByContent(window, "Refresh"), exactMatch: false);

                AssertBrushIsTransparent(subtle.BorderBrush);
                AssertBrushIsTransparent(refresh.BorderBrush);
                Assert.Null(FindToggleButtonByContent(window, "Bold"));
                Assert.Null(FindToggleButtonByContent(window, "Pinned"));
            });
        }

        /// <summary>
        /// Each button sample's content presenter stretches horizontally and centers its content area vertically.
        /// </summary>
        [Fact]
        public Task GalleryButtonsPage_DemoContentPresenterCentersButtonGroupsAsync()
        {
            return DemoTestHost.RunDemoPageTestAsync(static () => new GalleryButtonsPage(), static window =>
            {
                List<DemoSampleControl> samples = [.. FindVisualChildren<DemoSampleControl>(window)];
                Assert.True(samples.Count > 0, "Buttons page should render DemoSampleControl samples.");

                foreach (DemoSampleControl sample in samples)
                {
                    ContentPresenter presenter = Assert.IsType<ContentPresenter>(sample.FindName("DemoContentPresenter"));
                    Assert.Equal(VerticalAlignment.Center, presenter.VerticalAlignment);
                    Assert.Equal(HorizontalAlignment.Stretch, presenter.HorizontalAlignment);
                }
            });
        }

        /// <summary>
        /// The first radio option sits flush with the group's left edge, and selecting another option clears the first.
        /// </summary>
        [Fact]
        public Task GallerySelectionPage_BasicRadioGroupStartsAtGroupLeftEdgeAsync()
        {
            return DemoTestHost.RunDemoPageTestAsync(static () => new GallerySelectionPage(), static window =>
            {
                Controls.RadioButtons group = Assert.Single(DemoTestHost.FindVisualChildren<Controls.RadioButtons>(window));
                Assert.Equal(3, group.Items.Count);
                Controls.RadioButton standard = Assert.IsType<Controls.RadioButton>(FindRadioButtonByContent(window, "Standard"));
                Assert.Equal(0, standard.Margin.Left);
                Assert.Same(standard, group.SelectedItem);
                Controls.RadioButton custom = Assert.IsType<Controls.RadioButton>(FindRadioButtonByContent(window, "Custom"));
                custom.IsChecked = true;
                Assert.Same(custom, group.SelectedItem);
                Assert.False(standard.IsChecked);
            });
        }

        /// <summary>
        /// The bound list sample supports adding and removing items, switching selection and layout modes, and equally wide editing controls.
        /// </summary>
        [Fact]
        public Task GalleryDataPage_ListViewSupportsCollectionEditsSelectionAndLayoutAsync()
        {
            return DemoTestHost.RunDemoPageTestAsync(static () => new GalleryDataPage(), static window =>
            {
                Controls.TextBox newItemBox = Assert.IsType<Controls.TextBox>(FindVisualChildByName<Controls.TextBox>(window, "NewItemBox"), exactMatch: false);
                StackPanel rightRailStack = Assert.IsType<StackPanel>(newItemBox.Parent);
                Controls.ListView list = Assert.IsType<Controls.ListView>(FindVisualChildByName<Controls.ListView>(window, "BoundListView"), exactMatch: false);
                Controls.ComboBox mode = Assert.IsType<Controls.ComboBox>(FindVisualChildByName<Controls.ComboBox>(window, "SelectionModeOption"), exactMatch: false);
                Controls.ComboBox layout = Assert.IsType<Controls.ComboBox>(FindVisualChildByName<Controls.ComboBox>(window, "ListLayoutOption"), exactMatch: false);
                Controls.Button add = Assert.IsType<Controls.Button>(FindVisualChildByName<Controls.Button>(window, "AddItemButton"), exactMatch: false);
                Controls.Button remove = Assert.IsType<Controls.Button>(FindVisualChildByName<Controls.Button>(window, "RemoveSelectedButton"), exactMatch: false);

                Assert.Equal(320.0, rightRailStack.MinWidth, 0.1);
                Assert.True(newItemBox.ActualWidth >= 320.0);
                Assert.Equal(newItemBox.ActualWidth, add.ActualWidth, 0.1);
                Assert.Equal(add.ActualWidth, remove.ActualWidth, 0.1);
                Assert.Equal("Example item 4", newItemBox.Text);
                Assert.NotNull(list.ItemTemplate);
                _ = Assert.IsType<TextBlock>(list.EmptyContent);

                int initialCount = list.Items.Count;
                newItemBox.Text = "Test item";
                add.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Assert.Equal(initialCount + 1, list.Items.Count);
                Assert.Equal("Test item", Assert.IsType<DemoItem>(list.Items[^1]).Name);
                Assert.Equal("Example item 5", newItemBox.Text);
                add.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Assert.Equal("Example item 5", Assert.IsType<DemoItem>(list.Items[^1]).Name);
                Assert.Equal("Example item 6", newItemBox.Text);

                layout.SelectedIndex = 1;
                Assert.Equal(ListViewItemsLayout.Grid, list.ItemsLayout);
                layout.SelectedIndex = 0;
                Assert.Equal(ListViewItemsLayout.List, list.ItemsLayout);
                mode.SelectedIndex = 2;
                Assert.Equal(SelectionMode.Extended, list.SelectionMode);
                mode.SelectedIndex = 1;
                Assert.Equal(SelectionMode.Multiple, list.SelectionMode);

                list.ItemAnimationsEnabled = false;
                list.SelectAll();
                remove.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Assert.Empty(list.Items);
                add.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Assert.Equal("Example item 6", Assert.IsType<DemoItem>(Assert.Single(list.Items)).Name);
                Assert.Equal("Example item 7", newItemBox.Text);
            });
        }

        /// <summary>
        /// The Forms page gives the time, date, calendar date, color and color-button pickers separate sample cards.
        /// </summary>
        [Fact]
        public Task GalleryFormsPage_ShowsOneCardForEachPickerAsync()
        {
            return DemoTestHost.RunDemoPageTestAsync(static () => new GalleryFormsPage(), static window =>
            {
                DemoSampleControl[] cards = [.. FindVisualChildren<DemoSampleControl>(window)];
                Assert.Equal(["time-picker", "date-picker", "calendar-date-picker", "color-picker", "color-picker-button"],
                    cards.Select(static card => card.SampleId), StringComparer.Ordinal);
                Controls.TimePicker time = Assert.Single(FindVisualChildren<Controls.TimePicker>(cards[0]));
                _ = Assert.Single(FindVisualChildren<Controls.DatePicker>(window));
                _ = Assert.Single(FindVisualChildren<Controls.ColorPicker>(window));
                DatePicker calendar = Assert.Single(FindVisualChildren<DatePicker>(cards[2]));
                Assert.Equal(time.TranslatePoint(default, window).X, calendar.TranslatePoint(default, window).X, 1.0);
                _ = Assert.Single(FindVisualChildren<Controls.ColorPickerButton>(window));
            });
        }

        /// <summary>
        /// The Inputs, Data, Trees and Navigation examples omit the retired count, selection and compact-navigation output labels.
        /// </summary>
        [Fact]
        public async Task GalleryPages_RemoveRequestedOutputRegionsAsync()
        {
            await DemoTestHost.RunDemoPageTestAsync(static () => new GalleryInputsPage(), static window =>
                Assert.Null(FindVisualChildByName<TextBlock>(window, "CharCountLabel"))).ConfigureAwait(true);

            await DemoTestHost.RunDemoPageTestAsync(static () => new GalleryDataPage(), static window =>
                Assert.Null(FindVisualChildByName<TextBlock>(window, "ItemCountLabel"))).ConfigureAwait(true);

            await DemoTestHost.RunDemoPageTestAsync(static () => new GalleryTreesPage(), static window =>
                Assert.Null(FindVisualChildByName<TextBlock>(window, "TreeSelectionLabel"))).ConfigureAwait(true);

            await DemoTestHost.RunDemoPageTestAsync(static () => new GalleryNavigationPage(), static window =>
                Assert.Null(FindVisualChildByName<TextBlock>(window, "CompactNavigationOutputText"))).ConfigureAwait(true);
        }

        /// <summary>
        /// The time and date picker samples retain accessible names even with empty placeholder text.
        /// </summary>
        [Fact]
        public Task GalleryFormsPage_DateAndTimePickersKeepTheirAccessibleNamesAsync()
        {
            return DemoTestHost.RunDemoPageTestAsync(static () => new GalleryFormsPage(), static window =>
            {
                Controls.TimePicker time = Assert.Single(FindVisualChildren<Controls.TimePicker>(window));
                Controls.DatePicker date = Assert.Single(FindVisualChildren<Controls.DatePicker>(window));
                Assert.False(string.IsNullOrWhiteSpace(System.Windows.Automation.AutomationProperties.GetName(time)));
                Assert.False(string.IsNullOrWhiteSpace(System.Windows.Automation.AutomationProperties.GetName(date)));
                Assert.Null(time.Header);
                Assert.Equal(string.Empty, time.PlaceholderText, StringComparer.Ordinal);
                Assert.Equal("Pick a date", Assert.IsType<string>(date.Header));
                Assert.Equal(string.Empty, date.PlaceholderText, StringComparer.Ordinal);
                Assert.Equal("en-US", date.Language.IetfLanguageTag, StringComparer.OrdinalIgnoreCase);
            });
        }

        /// <summary>
        /// Changing the metadata separator from a bullet to a slash updates the displayed report labels.
        /// </summary>
        [Fact]
        public Task GalleryDataPage_MetadataSeparatorChangesTheDisplayedLabelsAsync()
        {
            return DemoTestHost.RunDemoPageTestAsync(static () => new GalleryDataPage(), static window =>
            {
                Controls.MetadataControl metadata = Assert.Single(FindVisualChildren<Controls.MetadataControl>(window));
                Controls.ComboBox separator = Assert.IsType<Controls.ComboBox>(FindVisualChildByName<Controls.ComboBox>(window, "MetadataSeparator"));
                TextBlock line = Assert.IsType<TextBlock>(metadata.Template.FindName("PART_Text", metadata));
                Assert.Equal("Quarterly report • PDF • 4 min", ReadLabels(), StringComparer.Ordinal);
                separator.SelectedIndex = 1;
                WpfTestSta.DrainDispatcher(window.Dispatcher);
                Assert.Equal("Quarterly report / PDF / 4 min", ReadLabels(), StringComparer.Ordinal);

                string ReadLabels()
                {
                    return string.Concat(line.Inlines.Cast<System.Windows.Documents.Run>().Select(static run => run.Text));
                }
            });
        }

        /// <summary>
        /// The centered person-picture sample loads five portrait assets, including the Madison Butler image.
        /// </summary>
        [Fact]
        public Task GalleryDataPage_PersonPicturesUseExpectedAssetsAsync()
        {
            return DemoTestHost.RunDemoPageTestAsync(static () => new GalleryDataPage(), static window =>
            {
                List<Controls.PersonPicture> personPictures = [.. FindVisualChildren<Controls.PersonPicture>(window)];
                WrapPanel personPicturePanel = Assert.IsType<WrapPanel>(personPictures.FirstOrDefault()?.Parent);
                Assert.Equal(5, personPictures.Count);
                Assert.Equal(5, personPictures.Count(static picture => picture.ProfilePicture is not null));
                Assert.Equal(HorizontalAlignment.Center, personPicturePanel.HorizontalAlignment);
                Assert.Equal(VerticalAlignment.Center, personPicturePanel.VerticalAlignment);
                Assert.True(personPictures.Exists(static picture => picture.ProfilePicture?.ToString(CultureInfo.InvariantCulture).IndexOf("PersonPictureMadisonButler.png", StringComparison.Ordinal) >= 0),
                    "PersonPicture sample should include the Madison Butler portrait asset.");
                Assert.False(personPictures.Exists(static picture => picture.ProfilePicture?.ToString(CultureInfo.InvariantCulture).IndexOf("PersonPictureOscarWard.png", StringComparison.Ordinal) >= 0),
                    "PersonPicture sample should remove the extra Oscar Ward portrait.");
                Assert.False(personPictures.Exists(static picture => !string.IsNullOrWhiteSpace(picture.Initials)),
                    "PersonPicture sample should remove the initials fallback entry.");
                Assert.False(personPictures.Exists(static picture => picture.IsGroup),
                    "PersonPicture sample should remove the invalid group glyph entry.");
            });
        }

        /// <summary>
        /// The list selection rail is vertically centered, and the tree expansion buttons are centered with room for their labels.
        /// </summary>
        [Fact]
        public async Task GalleryPages_RightRailControlsUseRequestedAlignmentAsync()
        {
            await DemoTestHost.RunDemoPageTestAsync(static () => new GalleryDataPage(), static window =>
            {
                StackPanel selectionRail = Assert.IsType<StackPanel>(FindVisualChildByName<StackPanel>(window, "SelectionModeRail"), exactMatch: false);
                Assert.Equal(VerticalAlignment.Center, selectionRail.VerticalAlignment);
            }).ConfigureAwait(true);

            await DemoTestHost.RunDemoPageTestAsync(static () => new GalleryTreesPage(), static window =>
            {
                StackPanel treeExpansionActions = Assert.IsType<StackPanel>(FindVisualChildByName<StackPanel>(window, "TreeExpansionActionsPanel"), exactMatch: false);
                Assert.Equal(HorizontalAlignment.Center, treeExpansionActions.HorizontalAlignment);
                Assert.Equal(VerticalAlignment.Center, treeExpansionActions.VerticalAlignment);
                Assert.True(treeExpansionActions.Children.OfType<Controls.Button>().All(static button => button.MinWidth >= 140.0),
                    "Tree expansion buttons should be wider than the default compact command width.");
            }).ConfigureAwait(true);
        }

        /// <summary>
        /// The Layout page gives the separator, dock panel and expander separate samples and hosts the virtualizing grid example.
        /// </summary>
        [Fact]
        public Task GalleryLayoutPage_SeparatesStructuralPrimitiveSamplesAsync()
        {
            return DemoTestHost.RunDemoPageTestAsync(static () => new GalleryLayoutPage(), static window =>
            {
                List<string> descriptions = [.. FindVisualChildren<DemoSampleControl>(window).Select(static sample => sample.SampleDescription)];

                Assert.True(descriptions.Exists(static description => description.Contains("Separator", StringComparison.OrdinalIgnoreCase)),
                    "Layout page should have a dedicated Separator DemoSampleControl.");
                Assert.True(descriptions.Exists(static description => description.Contains("DockPanel", StringComparison.OrdinalIgnoreCase)),
                    "Layout page should have a dedicated DockPanel DemoSampleControl.");
                Assert.True(descriptions.Exists(static description => description.Contains("Expander", StringComparison.OrdinalIgnoreCase)),
                    "Layout page should have a dedicated Expander DemoSampleControl.");

                Assert.Equal(11, descriptions.Count);
                Controls.ListView virtualGrid = Assert.IsType<Controls.ListView>(FindVisualChildByName<Controls.ListView>(window, "VirtualGridSample"));
                Assert.Equal(10000, virtualGrid.Items.Count);
                Assert.Null(virtualGrid.ItemContainerGenerator.ContainerFromIndex(9999));
                Controls.StaggeredPanel staggered = Assert.Single(FindVisualChildren<Controls.StaggeredPanel>(window));
                Controls.SpacedWrapPanel wrapped = Assert.Single(FindVisualChildren<Controls.SpacedWrapPanel>(window));
                Controls.RelativePanel relative = Assert.Single(FindVisualChildren<Controls.RelativePanel>(window));
                Assert.Equal(12, staggered.Children.Count);
                Assert.Equal(8, wrapped.Children.Count);
                Assert.Equal(4, relative.Children.Count);
            });
        }

        /// <summary>
        /// Navigating directly to each catalog route loads its registered concrete page type.
        /// </summary>
        [Fact]
        public Task MainWindow_DirectNavigation_LoadsConcretePagesAsync()
        {
            return WpfTestSta.RunOnStaAsync(static delegate
            {
                MainWindow window = DemoTestHost.CreateShownMainWindow();
                try
                {
                    foreach (DemoNavigationItem item in GalleryPageCatalog.NavigationItems)
                    {
                        window.NavigateTo(item.Route);
                        WpfTestSta.DrainDispatcher(window.Dispatcher);
                        window.UpdateLayout();
                        WpfTestSta.DrainDispatcher(window.Dispatcher);

                        object content = Assert.IsType<object>(GetSelectedPageContent(window), exactMatch: false);
                        Assert.Equal(item.PageType, content.GetType());
                        Assert.NotEqual("GalleryControlPage", content.GetType().Name, StringComparer.Ordinal);
                        Assert.NotEqual("GalleryCategoryPage", content.GetType().Name, StringComparer.Ordinal);
                    }
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// The gallery starts with the Home page displayed in the navigation frame.
        /// </summary>
        [Fact]
        public Task MainWindow_InitialSelection_LoadsHomePageContentAsync()
        {
            return WpfTestSta.RunOnStaAsync(static delegate
            {
                MainWindow window = DemoTestHost.CreateShownMainWindow();
                try
                {
                    object content = Assert.IsType<object>(GetSelectedPageContent(window), exactMatch: false);
                    Assert.Equal(typeof(GalleryHomePage), content.GetType());

                    Controls.NavigationView nav = Assert.IsType<Controls.NavigationView>(DemoTestHost.FindByName<Controls.NavigationView>(window, "DemoNav"), exactMatch: false);
                    Frame frame = Assert.IsType<Frame>(nav.Content, exactMatch: false);
                    Assert.Same(content, frame.Content);
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// The library supplies XAML brand drawings and the demos select their application icons in their project files.
        /// </summary>
        [Fact]
        public async Task Library_EmbedsXamlBrandIcons_AndDemosSetBrandApplicationIconAsync()
        {
            // The Fluence brand icon ships as resolution-independent vector DrawingImages in
            // Fluence.Wpf\Themes\Icons\FluenceIcons.xaml (merged into Generic.xaml), replacing the
            // multi-resolution assets\Fluence.ico that previously dominated the library binary.
            // The demo windows explicitly opt in to the embedded square brand icon. The demo
            // executables also set ApplicationIcon to the brand .ico so Explorer uses the same mark.
            string libraryProject = await DemoTestHost.ReadRepositoryFileAsync("Fluence.Wpf", "Fluence.Wpf.csproj").ConfigureAwait(true);
            Assert.False(libraryProject.Contains("Fluence.ico", StringComparison.Ordinal),
                "The library should no longer embed assets\\Fluence.ico now that the brand icon is a XAML vector.");
            Assert.Contains("<PackageIcon>Fluence_Icon_128.png</PackageIcon>", libraryProject, StringComparison.Ordinal);

            // Brand DrawingImages live in a dedicated icon dictionary that is merged into
            // Generic.xaml so the keys resolve from application resources.
            Assert.True(File.Exists(DemoTestHost.GetRepositoryFilePath("Fluence.Wpf", "Themes", "Icons", "FluenceIcons.xaml")),
                "The brand icon dictionary should exist at Fluence.Wpf\\Themes\\Icons\\FluenceIcons.xaml.");
            string iconDictionary = await DemoTestHost.ReadRepositoryFileAsync("Fluence.Wpf", "Themes", "Icons", "FluenceIcons.xaml").ConfigureAwait(true);
            Assert.Contains("FluenceIconBrandDrawingImage", iconDictionary, StringComparison.Ordinal);
            Assert.Contains("FluenceIconLightDrawingImage", iconDictionary, StringComparison.Ordinal);
            Assert.Contains("FluenceIconDarkDrawingImage", iconDictionary, StringComparison.Ordinal);
            Assert.Contains("FluenceLockupHorizontalLightDrawingImage", iconDictionary, StringComparison.Ordinal);
            Assert.Contains("FluenceLockupHorizontalDarkDrawingImage", iconDictionary, StringComparison.Ordinal);
            Assert.Contains("Converted from assets/Fluence_Lockup_Horizontal_Light.svg", iconDictionary, StringComparison.Ordinal);
            Assert.Contains("Converted from assets/Fluence_Lockup_Horizontal_Dark.svg", iconDictionary, StringComparison.Ordinal);
            foreach (string lockupPart in new[]
            {
                "Fluence_Lockup_Horizontal_Mark.png",
                "Fluence_Lockup_Horizontal_Wordmark_Light.png",
                "Fluence_Lockup_Horizontal_Wordmark_Dark.png",
            })
            {
                Assert.True(File.Exists(DemoTestHost.GetRepositoryFilePath("Fluence.Wpf", "Themes", "Icons", lockupPart)),
                    $"The gallery lockup image {lockupPart} extracted from the horizontal lockup SVGs should ship beside the icon dictionary.");
                Assert.Contains(lockupPart, libraryProject, StringComparison.Ordinal);
            }

            Assert.True(File.Exists(DemoTestHost.GetRepositoryFilePath("assets", "Fluence_Lockup_Horizontal_Light.svg")),
                "assets\\Fluence_Lockup_Horizontal_Light.svg is the editable source for the light gallery lockup.");
            Assert.True(File.Exists(DemoTestHost.GetRepositoryFilePath("assets", "Fluence_Lockup_Horizontal_Dark.svg")),
                "assets\\Fluence_Lockup_Horizontal_Dark.svg is the editable source for the dark gallery lockup.");
            Assert.Contains("Themes/Icons/FluenceIcons.xaml", await DemoTestHost.ReadRepositoryFileAsync("Fluence.Wpf", "Themes", "Generic.xaml").ConfigureAwait(true), StringComparison.Ordinal);

            // Both demo executables set their ApplicationIcon to the Fluence brand .ico so the .exe
            // shows the brand mark in Explorer and on a pre-launch taskbar pin.
            string galleryProject = await DemoTestHost.ReadRepositoryFileAsync("Fluence.Wpf.Demo", "Fluence.Wpf.Demo.csproj").ConfigureAwait(true);
            Assert.Contains("<ApplicationIcon>", galleryProject, StringComparison.Ordinal);
            Assert.Contains("Fluence_Icon.ico", galleryProject, StringComparison.Ordinal);
            string mvvmProject = await DemoTestHost.ReadRepositoryFileAsync("Fluence.Wpf.Demo.Mvvm", "Fluence.Wpf.Demo.Mvvm.csproj").ConfigureAwait(true);
            Assert.Contains("<ApplicationIcon>", mvvmProject, StringComparison.Ordinal);
            Assert.Contains("Fluence_Icon.ico", mvvmProject, StringComparison.Ordinal);

            string galleryWindow = await DemoTestHost.ReadRepositoryFileAsync("Fluence.Wpf.Demo", "MainWindow.xaml").ConfigureAwait(true);
            Assert.Contains("Icon=\"{x:Static fluence:FluenceWindow.DefaultIcon}\"", galleryWindow, StringComparison.Ordinal);
            string mvvmWindow = await DemoTestHost.ReadRepositoryFileAsync("Fluence.Wpf.Demo.Mvvm", "MainWindow.xaml").ConfigureAwait(true);
            Assert.Contains("Icon=\"{x:Static fluence:FluenceWindow.DefaultIcon}\"", mvvmWindow, StringComparison.Ordinal);

            // The retired .ico is gone from the tree.
            Assert.False(File.Exists(DemoTestHost.GetRepositoryFilePath("assets", "Fluence.ico")),
                "assets\\Fluence.ico should be deleted once the XAML vector icons replace it.");
        }

        /// <summary>
        /// Submitting a search for progress ring opens the Status page.
        /// </summary>
        [Fact]
        public Task MainWindow_Search_NavigatesToGroupedConcretePageAsync()
        {
            return WpfTestSta.RunOnStaAsync(static delegate
            {
                MainWindow window = DemoTestHost.CreateShownMainWindow();
                try
                {
                    Controls.NavigationView nav = Assert.IsType<Controls.NavigationView>(DemoTestHost.FindByName<Controls.NavigationView>(window, "DemoNav"), exactMatch: false);
                    nav.PaneDisplayMode = NavigationViewPaneDisplayMode.Left;
                    nav.IsPaneToggleButtonVisible = true;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    Controls.AutoSuggestBox search = Assert.IsType<Controls.AutoSuggestBox>(DemoTestHost.FindByName<Controls.AutoSuggestBox>(window, "NavSearchBox"), exactMatch: false);

                    search.Text = "progress ring";
                    search.RaiseEvent(new KeyEventArgs(
                        Keyboard.PrimaryDevice,
                        PresentationSource.FromVisual(window),
                        0,
                        Key.Enter)
                    {
                        RoutedEvent = UIElement.PreviewKeyDownEvent,
                    });
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    object content = GetSelectedPageContent(window);
                    Assert.Equal(typeof(GalleryStatusPage), content.GetType());
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Back requests retrace visited pages through the shell's history, with the frame journal kept empty.
        /// </summary>
        [Fact]
        public Task MainWindow_BackRequested_WalksVisitedPagesInOrderAsync()
        {
            return WpfTestSta.RunOnStaAsync(static delegate
            {
                MainWindow window = DemoTestHost.CreateShownMainWindow();
                try
                {
                    Controls.TitleBar shellTitleBar = Assert.IsType<Controls.TitleBar>(DemoTestHost.FindByName<Controls.TitleBar>(window, "ShellTitleBar"), exactMatch: false);

                    window.NavigateTo("buttons");
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.NavigateTo("trees");
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.NavigateTo("status");
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    Assert.Equal(typeof(GalleryStatusPage), GetSelectedPageContent(window).GetType());
                    Frame frame = Assert.IsType<Frame>(DemoTestHost.FindByName<Frame>(window, "PageFrame"), exactMatch: false);
                    Assert.False(frame.CanGoBack, "The Gallery shell owns history after the page finishes navigating.");

                    InvokeTitleBarBack(shellTitleBar);
                    Assert.Equal(typeof(GalleryTreesPage), GetSelectedPageContent(window).GetType());

                    InvokeTitleBarBack(shellTitleBar);
                    Assert.Equal(typeof(GalleryButtonsPage), GetSelectedPageContent(window).GetType());

                    InvokeTitleBarBack(shellTitleBar);
                    Assert.Equal(typeof(GalleryHomePage), GetSelectedPageContent(window).GetType());

                    Controls.NavigationView nav = Assert.IsType<Controls.NavigationView>(DemoTestHost.FindByName<Controls.NavigationView>(window, "DemoNav"), exactMatch: false);
                    Assert.False(nav.IsBackEnabled,
                        "Back should become disabled when the demo history is empty.");

                    InvokeTitleBarBack(shellTitleBar);
                    Assert.Equal(typeof(GalleryHomePage), GetSelectedPageContent(window).GetType());
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Rapid route changes settle on the final requested page, and Back unwinds only the recorded visits.
        /// </summary>
        /// <param name="finalRoute">The last route requested before navigation settles.</param>
        /// <param name="finalPageType">The page type registered for the final route.</param>
        [Theory]
        [InlineData("home", typeof(GalleryHomePage))]
        [InlineData("menus", typeof(GalleryMenusPage))]
        public Task MainWindow_RapidNavigation_UsesTheFinalPageAndSettledHistoryAsync(string finalRoute, Type finalPageType)
        {
            return WpfTestSta.RunOnStaAsync(() =>
            {
                MainWindow window = DemoTestHost.CreateShownMainWindow();
                try
                {
                    Controls.NavigationView nav = Assert.IsType<Controls.NavigationView>(DemoTestHost.FindByName<Controls.NavigationView>(window, "DemoNav"), exactMatch: false);
                    Controls.TitleBar titleBar = Assert.IsType<Controls.TitleBar>(DemoTestHost.FindByName<Controls.TitleBar>(window, "ShellTitleBar"), exactMatch: false);
                    object home = GetSelectedPageContent(window);

                    window.NavigateTo("colors");
                    window.NavigateTo(finalRoute);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    Assert.Equal(finalPageType, GetSelectedPageContent(window).GetType());
                    if (finalPageType != typeof(GalleryHomePage))
                    {
                        Assert.True(nav.IsBackEnabled);
                        InvokeTitleBarBack(titleBar);
                    }

                    Assert.Same(home, GetSelectedPageContent(window));
                    Assert.False(nav.IsBackEnabled);
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// When a later navigation supersedes a Back request, the shell retains its visited pages for subsequent Back commands.
        /// </summary>
        [Fact]
        public Task MainWindow_BrowseBack_PreservesHistoryWhenARequestIsSupersededAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                MainWindow window = DemoTestHost.CreateShownMainWindow();
                try
                {
                    Frame frame = Assert.IsType<Frame>(DemoTestHost.FindByName<Frame>(window, "PageFrame"), exactMatch: false);
                    object home = frame.Content;
                    window.NavigateTo("menus");
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    object menus = frame.Content;

                    Assert.True(NavigationCommands.BrowseBack.CanExecute(parameter: null, frame));
                    NavigationCommands.BrowseBack.Execute(parameter: null, frame);
                    Controls.NavigationView nav = Assert.IsType<Controls.NavigationView>(DemoTestHost.FindByName<Controls.NavigationView>(window, "DemoNav"), exactMatch: false);
                    Assert.Equal("Home", Assert.IsType<Controls.NavigationViewItem>(nav.SelectedItem, exactMatch: false).Content);
                    Assert.Same(menus, frame.Content);
                    window.NavigateTo("settings");
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    AssertSettingsFooterSelected(window);

                    NavigationCommands.BrowseBack.Execute(parameter: null, frame);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Same(menus, frame.Content);
                    Assert.True(NavigationCommands.BrowseBack.CanExecute(parameter: null, frame));

                    NavigationCommands.BrowseBack.Execute(parameter: null, frame);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Same(home, frame.Content);
                    Assert.False(NavigationCommands.BrowseBack.CanExecute(parameter: null, frame));
                    Assert.False(frame.CanGoBack);
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// The navigation catalog includes Accessibility and Settings controls and omits the retired Windowing and Data binding routes.
        /// </summary>
        [Fact]
        public void MainWindow_NavigationCatalog_RemovesWindowingPage()
        {
            List<DemoNavigationItem> items = [.. DemoNavigationCatalog.Items];
            Assert.True(items.Count >= 1, "Navigation catalog should contain at least one entry.");
            Assert.Equal("Accessibility", Assert.Single(items, static item => string.Equals(item.Route, "accessibility", StringComparison.Ordinal)).Title, StringComparer.Ordinal);
            Assert.Equal("Settings controls", Assert.Single(items, static item => string.Equals(item.Route, "upstream", StringComparison.Ordinal)).Title, StringComparer.Ordinal);
            Assert.DoesNotContain(items, static item => string.Equals(item.Route, "data binding", StringComparison.Ordinal));
            Assert.False(items.Exists(static item => string.Equals(item.Title, "Windowing", StringComparison.Ordinal)),
                "Windowing should not remain as a regular NavigationView item.");
            Assert.False(items.Exists(static item => string.Equals(item.Route, "window", StringComparison.Ordinal)),
                "The old Windowing route should be removed from the regular navigation catalog.");
        }

        /// <summary>
        /// Gallery pages share the header, scroll and content-grid conventions, with catalog-specific layout checks for Icons and Colors.
        /// </summary>
        [Fact]
        public Task GalleryPages_UseSharedWinUiGalleryPageLayoutAsync()
        {
            return WpfTestSta.RunOnStaAsync(static delegate
            {
                Style scrollStyle = Assert.IsType<Style>(WpfTestSta.CurrentApplication?.TryFindResource("GalleryPageScrollViewerStyle"));
                Style fluentScrollStyle = Assert.IsType<Style>(WpfTestSta.CurrentApplication?.TryFindResource("ScrollViewerStyle"));
                Style contentStyle = Assert.IsType<Style>(WpfTestSta.CurrentApplication?.TryFindResource("GalleryPageContentStackStyle"));
                Style contentGridStyle = Assert.IsType<Style>(WpfTestSta.CurrentApplication?.TryFindResource("GalleryPageContentGridStyle"));
                Assert.Same(fluentScrollStyle, scrollStyle.BasedOn);
                Thickness scrollHostMargin = new(-45, 0, -44, 0);
                Thickness scrollContentMargin = new(45, 0, 44, 48);

                foreach (DemoNavigationItem item in GalleryPageCatalog.AllItems)
                {
                    FrameworkElement page = GalleryPageCatalog.CreatePage(item);
                    Window window = DemoTestHost.CreateHostWindow(page);
                    try
                    {
                        // The WinUI Gallery's own pages are Pages, not UserControls, and these
                        // mirror them.
                        _ = Assert.IsType<Page>(page, exactMatch: false);

                        // Home mirrors the WinUI Gallery home page, which has no page title
                        // header; every other gallery page carries exactly one.
                        if (page is not GalleryHomePage)
                        {
                            GalleryPageHeader header = Assert.Single(DemoTestHost.FindVisualChildren<GalleryPageHeader>(page));
                            Assert.False(string.IsNullOrWhiteSpace(header.Title),
                                page.GetType().Name + " should expose exactly one GalleryPageHeader with a non-empty Title.");
                        }

                        if (page is GalleryIconsPage)
                        {
                            Grid pageRoot = Assert.IsType<Grid>(DemoTestHost.FindByName<Grid>(page, "PageRoot"), exactMatch: false);
                            Assert.Null(pageRoot.Background);

                            Grid pageContent = Assert.IsType<Grid>(DemoTestHost.FindByName<Grid>(page, "PageContent"), exactMatch: false);
                            Assert.Same(contentGridStyle, pageContent.Style);
                            Assert.Equal(new Thickness(45, 24, 44, 0), pageContent.Margin);
                            Assert.True(double.IsPositiveInfinity(pageContent.MaxWidth),
                                "Icons should stretch instead of keeping the old max content width.");
                            Assert.Equal(HorizontalAlignment.Stretch, pageContent.HorizontalAlignment);
                            continue;
                        }

                        if (page is GalleryColorsPage)
                        {
                            // Colors follows the Gallery's own Color page: a Grid whose header,
                            // intro, snippet and SelectorBar rows are locked, with only the last
                            // star row scrolling.
                            Grid colorsRoot = Assert.IsType<Grid>(DemoTestHost.FindByName<Grid>(page, "PageRoot"), exactMatch: false);
                            Assert.Null(colorsRoot.Background);

                            Grid colorsContent = Assert.IsType<Grid>(DemoTestHost.FindByName<Grid>(page, "PageContent"), exactMatch: false);
                            Assert.Same(contentGridStyle, colorsContent.Style);
                            Assert.Equal(new Thickness(45, 24, 44, 0), colorsContent.Margin);
                            Assert.Equal(5, colorsContent.RowDefinitions.Count);
                            Assert.Equal(GridLength.Auto, colorsContent.RowDefinitions[0].Height);
                            Assert.Equal(new GridLength(1, GridUnitType.Star), colorsContent.RowDefinitions[4].Height);

                            Controls.SlideNavigationPresenter sectionPresenter = Assert.IsType<Controls.SlideNavigationPresenter>(DemoTestHost.FindByName<Controls.SlideNavigationPresenter>(page, "ColorSectionPresenter"), exactMatch: false);
                            Assert.Equal(4, Grid.GetRow(sectionPresenter));
                            Assert.Equal(scrollHostMargin, sectionPresenter.Margin);

                            // The scroll host lives inside the presenter, one per section, so the
                            // scrollbar belongs to the section and travels with it.
                            Controls.SmoothScrollViewer sectionScroll = Assert.IsType<Controls.SmoothScrollViewer>(sectionPresenter.Content, exactMatch: false);
                            Assert.Same(scrollStyle, sectionScroll.Style);
                            Assert.Equal(default, sectionScroll.Margin);
                            Controls.StackPanel sectionContent = Assert.IsType<Controls.StackPanel>(sectionScroll.Content);
                            Assert.Equal(scrollContentMargin, sectionContent.Margin);
                            Assert.True(sectionScroll.Focusable, "The section scroll host takes focus so it answers Home, End and the page keys.");

                            // Only the section content scrolls: the locked rows sit outside it.
                            Assert.Empty(DemoTestHost.FindVisualChildren<GalleryPageHeader>(sectionScroll));
                            Assert.Empty(DemoTestHost.FindVisualChildren<Controls.SelectorBar>(sectionScroll));
                            continue;
                        }

                        if (page is GalleryHomePage)
                        {
                            // Home scrolls its full-width artwork with its inset content.
                            // The content stack still owns the page margin and trailing inset.
                            Controls.SmoothScrollViewer homeScroll = Assert.IsType<Controls.SmoothScrollViewer>(DemoTestHost.FindVisualChildren<Controls.SmoothScrollViewer>(page).FirstOrDefault(), exactMatch: false);
                            Assert.Same(scrollStyle, homeScroll.Style);

                            Grid homeLayers = Assert.IsType<Grid>(homeScroll.Content);
                            StackPanel homeContent = Assert.Single(homeLayers.Children.OfType<StackPanel>());
                            Assert.Equal("PageContent", homeContent.Name);
                            Assert.Same(contentStyle, homeContent.Style);
                            Assert.Equal(new Thickness(45, 24, 44, 48), homeContent.Margin);
                            Assert.Equal(HorizontalAlignment.Stretch, homeContent.HorizontalAlignment);
                            continue;
                        }

                        // Every other page follows the WinUI Gallery shape: a content Grid whose
                        // header (and description, where there is one) rows are locked, with the
                        // scroll host in the trailing star row.
                        Grid pageContentGrid = Assert.IsType<Grid>(
                            DemoTestHost.FindVisualChildren<Grid>(page).FirstOrDefault(grid => ReferenceEquals(grid.Style, contentGridStyle)),
                            exactMatch: false);
                        Assert.Equal(new Thickness(45, 24, 44, 0), pageContentGrid.Margin);
                        Assert.True(double.IsPositiveInfinity(pageContentGrid.MaxWidth),
                            page.GetType().Name + " should stretch instead of keeping the old max content width.");
                        Assert.Equal(HorizontalAlignment.Stretch, pageContentGrid.HorizontalAlignment);
                        Assert.Equal(
                            new GridLength(1, GridUnitType.Star),
                            pageContentGrid.RowDefinitions[^1].Height);

                        Controls.SmoothScrollViewer scrollViewer = Assert.IsType<Controls.SmoothScrollViewer>(DemoTestHost.FindVisualChildren<Controls.SmoothScrollViewer>(page).FirstOrDefault(), exactMatch: false);
                        Assert.Same(scrollStyle, scrollViewer.Style);
                        Assert.Equal(pageContentGrid.RowDefinitions.Count - 1, Grid.GetRow(scrollViewer));

                        // The locking invariant: the page header never scrolls with the samples.
                        Assert.Empty(DemoTestHost.FindVisualChildren<GalleryPageHeader>(scrollViewer));

                        // Both page gutters sit inside the scroll host. The matching content
                        // insets align the samples with the heading and keep the rail at the edge.
                        Assert.Equal(scrollHostMargin, scrollViewer.Margin);

                        StackPanel content = Assert.IsType<StackPanel>(scrollViewer.Content);
                        Assert.Equal(scrollContentMargin, content.Margin);
                    }
                    finally
                    {
                        window.Close();
                    }
                }
            });
        }

        /// <summary>
        /// The search box stays visible when the window extends its content into the title bar.
        /// </summary>
        [Fact]
        public Task MainWindow_TitleBarSearch_StaysVisibleWhenContentExtendsIntoTitleBarAsync()
        {
            return WpfTestSta.RunOnStaAsync(static delegate
            {
                MainWindow window = DemoTestHost.CreateShownMainWindow();
                try
                {
                    Controls.AutoSuggestBox search = Assert.IsType<Controls.AutoSuggestBox>(DemoTestHost.FindByName<Controls.AutoSuggestBox>(window, "NavSearchBox"), exactMatch: false);
                    Assert.Equal(Visibility.Visible, search.Visibility);

                    window.ExtendsContentIntoTitleBar = true;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    Assert.Equal(Visibility.Visible, search.Visibility);
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// The title bar gives the search box its measured height without clipping the bottom edge.
        /// </summary>
        [Fact]
        public Task MainWindow_TitleBarSearch_IsNotClippedAsync()
        {
            // Reported from the shell: the search box was cut off along its bottom edge. A fixed
            // Height under what the box measures arranges its chrome short, and WPF clips at the
            // layout boundary, taking the bottom border with it.
            return WpfTestSta.RunOnStaAsync(static delegate
            {
                MainWindow window = DemoTestHost.CreateShownMainWindow();
                try
                {
                    Controls.AutoSuggestBox search = Assert.IsType<Controls.AutoSuggestBox>(DemoTestHost.FindByName<Controls.AutoSuggestBox>(window, "NavSearchBox"), exactMatch: false);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    Assert.True(
                        search.ActualHeight >= search.DesiredSize.Height - 0.5,
                        "The search box is arranged shorter than it measured, so its bottom edge is clipped.");

                    // And it sits inside the title bar it lives in, rather than overhanging it.
                    Controls.TitleBar titleBar = Assert.IsType<Controls.TitleBar>(DemoTestHost.FindByName<Controls.TitleBar>(window, "ShellTitleBar"), exactMatch: false);
                    Point searchBottom = search.TransformToAncestor(titleBar).Transform(new Point(0, search.ActualHeight));
                    Assert.True(
                        searchBottom.Y <= titleBar.ActualHeight + 0.5,
                        "The search box overhangs the bottom of the title bar.");
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Search centers when space permits, then keeps its left edge beside the full title while shrinking.
        /// </summary>
        [Fact]
        public Task MainWindow_TitleBarSearch_IsCenteredInWindowAsync()
        {
            return WpfTestSta.RunOnStaAsync(static delegate
            {
                MainWindow window = DemoTestHost.CreateShownMainWindow();
                try
                {
                    Controls.NavigationView nav = Assert.IsType<Controls.NavigationView>(DemoTestHost.FindByName<Controls.NavigationView>(window, "DemoNav"), exactMatch: false);
                    nav.PaneDisplayMode = NavigationViewPaneDisplayMode.Left;
                    nav.IsPaneToggleButtonVisible = true;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    window.ExtendsContentIntoTitleBar = true;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    Controls.TitleBar shellTitleBar = Assert.IsType<Controls.TitleBar>(DemoTestHost.FindByName<Controls.TitleBar>(window, "ShellTitleBar"), exactMatch: false);
                    Controls.AutoSuggestBox search = Assert.IsType<Controls.AutoSuggestBox>(DemoTestHost.FindByName<Controls.AutoSuggestBox>(window, "NavSearchBox"), exactMatch: false);
                    Assert.Equal(480.0, search.MaxWidth, 0.01);
                    Assert.Equal(480.0, search.ActualWidth, 0.5);
                    Assert.Equal(window.ActualWidth / 2.0, GetVisualCenterX(search, window), 1.0);
                    Assert.Equal(GetVisualCenterY(shellTitleBar, window) + 0.5, GetVisualCenterY(search, window), 1.0);

                    // AutoSuggestBox forwards keyboard focus to its inner PART_TextBox, so
                    // Focus() reports false while focus genuinely lands within the control.
                    _ = search.Focus();
                    Assert.True(search.IsKeyboardFocusWithin, "Search should accept keyboard focus.");
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    Assert.Equal(480.0, search.ActualWidth, 0.5);
                    Assert.Equal(window.ActualWidth / 2.0, GetVisualCenterX(search, window), 1.0);

                    window.Width = 900;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    TextBlock titleText = Assert.IsType<TextBlock>(DemoTestHost.FindByName<TextBlock>(shellTitleBar, "PART_TitleText"), exactMatch: false);
                    Assert.True(titleText.IsVisible, "The full title should remain visible before the compact transition.");
                    double leftAt900 = GetVisualX(search, window);
                    double rightAt900 = leftAt900 + search.ActualWidth;
                    Assert.True(GetVisualX(titleText, window) + titleText.ActualWidth + 11.0 <= leftAt900);

                    window.Width = 800;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.True(titleText.IsVisible, "The title should stay whole while search can shrink.");
                    double leftAt800 = GetVisualX(search, window);
                    Assert.Equal(leftAt900, leftAt800, 2.0);
                    Assert.True(leftAt800 + search.ActualWidth < rightAt900 - 50.0,
                        "The search field should shrink from its right edge while its left edge is pinned.");

                    window.Width = 560;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.False(titleText.IsVisible, "The full title should collapse at compact widths.");
                    Button backButton = Assert.IsType<Button>(DemoTestHost.FindByName<Button>(shellTitleBar, "PART_BackButton"), exactMatch: false);
                    ContentPresenter icon = Assert.IsType<ContentPresenter>(DemoTestHost.FindByName<ContentPresenter>(shellTitleBar, "PART_IconPresenter"), exactMatch: false);
                    Assert.Equal(Visibility.Collapsed, backButton.Visibility);
                    Assert.True(icon.IsVisible, "The compact Home title bar must retain its app icon.");
                    Assert.Equal(window.Title, shellTitleBar.Title);
                    Assert.True(GetVisualX(search, window) < leftAt800);
                    Assert.True(search.TranslatePoint(new Point(search.ActualWidth, 0), shellTitleBar).X <= shellTitleBar.ActualWidth);

                    window.Width = 900;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.True(titleText.IsVisible, "Expanding should restore the complete title.");
                    Assert.Equal(leftAt900, GetVisualX(search, window), 2.0);
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// The extended title bar lays out Back, the pane toggle and the app icon in a horizontal row.
        /// </summary>
        [Fact]
        public Task MainWindow_ExtendedTitleBar_UsesHorizontalNavigationChromeAsync()
        {
            return WpfTestSta.RunOnStaAsync(static delegate
            {
                MainWindow window = DemoTestHost.CreateShownMainWindow();
                try
                {
                    Controls.NavigationView nav = Assert.IsType<Controls.NavigationView>(DemoTestHost.FindByName<Controls.NavigationView>(window, "DemoNav"), exactMatch: false);
                    window.NavigateTo("buttons");
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    nav.PaneDisplayMode = NavigationViewPaneDisplayMode.Left;
                    nav.IsPaneToggleButtonVisible = true;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    window.ExtendsContentIntoTitleBar = true;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    Controls.TitleBar shellTitleBar = Assert.IsType<Controls.TitleBar>(DemoTestHost.FindByName<Controls.TitleBar>(window, "ShellTitleBar"), exactMatch: false);

                    Button titleBarToggle = Assert.IsType<Button>(DemoTestHost.FindByName<Button>(shellTitleBar, "PART_PaneToggleButton"), exactMatch: false);
                    Assert.Equal(Visibility.Visible, titleBarToggle.Visibility);
                    Assert.Equal(40.0, titleBarToggle.ActualWidth, 0.5);

                    TextBlock titleBarGlyph = Assert.IsType<TextBlock>(DemoTestHost.FindVisualChildren<TextBlock>(titleBarToggle).FirstOrDefault(), exactMatch: false);
                    Assert.Equal(16.0, titleBarGlyph.FontSize, 0.01);

                    Button titleBarBack = Assert.IsType<Button>(DemoTestHost.FindByName<Button>(shellTitleBar, "PART_BackButton"), exactMatch: false);
                    Assert.Equal(Visibility.Visible, titleBarBack.Visibility);
                    Assert.True(GetVisualX(titleBarBack, window) < GetVisualX(titleBarToggle, window), "Back should occupy the first title-bar navigation slot.");
                    TextBlock titleBarBackGlyph = Assert.IsType<TextBlock>(DemoTestHost.FindVisualChildren<TextBlock>(titleBarBack).FirstOrDefault(), exactMatch: false);

                    Controls.NavigationViewItem firstItem = Assert.IsType<Controls.NavigationViewItem>(nav.Items.Count > 0 ? nav.Items[0] as Controls.NavigationViewItem : null);
                    Controls.FontIcon itemGlyph = Assert.IsType<Controls.FontIcon>(DemoTestHost.FindVisualChildren<Controls.FontIcon>(firstItem).FirstOrDefault(), exactMatch: false);
                    Assert.Equal(GetVisualCenterX(itemGlyph, window), GetVisualCenterX(titleBarBackGlyph, window), 2.5);

                    ContentPresenter titleIcon = Assert.IsType<ContentPresenter>(DemoTestHost.FindByName<ContentPresenter>(shellTitleBar, "PART_IconPresenter"), exactMatch: false);
                    Assert.Equal(Visibility.Visible, titleIcon.Visibility);
                    Image titleIconImage = Assert.IsType<Image>(DemoTestHost.FindVisualChildren<Image>(titleIcon).FirstOrDefault(), exactMatch: false);
                    Assert.Equal(20.0, titleIconImage.ActualWidth, 0.5);
                    Assert.Equal(20.0, titleIconImage.ActualHeight, 0.5);
                    Assert.True(GetVisualX(titleIcon, window) >= GetVisualX(titleBarToggle, window) + titleBarToggle.ActualWidth - 0.5,
                        "Title identity should start after the title-bar navigation slot.");

                    _ = nav.ApplyTemplate();
                    Button internalToggle = Assert.IsType<Button>(nav.Template.FindName(Controls.NavigationView.PART_PaneToggleButton, nav));
                    Assert.Equal(Visibility.Collapsed, internalToggle.Visibility);
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Back occupies the first title-bar slot when available, and the app icon moves left when Back disappears.
        /// </summary>
        [Fact]
        public Task MainWindow_ExtendedTitleBar_FirstGlyphTracksBackAvailabilityAsync()
        {
            return WpfTestSta.RunOnStaAsync(static delegate
            {
                MainWindow window = DemoTestHost.CreateShownMainWindow();
                try
                {
                    Controls.NavigationView nav = Assert.IsType<Controls.NavigationView>(DemoTestHost.FindByName<Controls.NavigationView>(window, "DemoNav"), exactMatch: false);
                    nav.PaneDisplayMode = NavigationViewPaneDisplayMode.Left;
                    nav.IsPaneToggleButtonVisible = true;
                    nav.IsBackButtonVisible = true;
                    nav.IsBackEnabled = true;

                    window.ExtendsContentIntoTitleBar = true;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    Controls.TitleBar shellTitleBar = Assert.IsType<Controls.TitleBar>(DemoTestHost.FindByName<Controls.TitleBar>(window, "ShellTitleBar"), exactMatch: false);
                    Button titleBarBack = Assert.IsType<Button>(DemoTestHost.FindByName<Button>(shellTitleBar, "PART_BackButton"), exactMatch: false);
                    Button titleBarToggle = Assert.IsType<Button>(DemoTestHost.FindByName<Button>(shellTitleBar, "PART_PaneToggleButton"), exactMatch: false);
                    Assert.Equal(Visibility.Visible, titleBarBack.Visibility);
                    Assert.Equal(Visibility.Visible, titleBarToggle.Visibility);
                    Assert.True(GetVisualX(titleBarBack, window) < GetVisualX(titleBarToggle, window), "Back should occupy the first title-bar navigation slot.");
                    Assert.Equal(GetVisualCenterY(titleBarBack, window), GetVisualCenterY(titleBarToggle, window), 1.0);

                    ContentPresenter titleIcon = Assert.IsType<ContentPresenter>(DemoTestHost.FindByName<ContentPresenter>(shellTitleBar, "PART_IconPresenter"), exactMatch: false);
                    Assert.Equal(Visibility.Visible, titleIcon.Visibility);
                    double titleIconWithBackX = GetVisualX(titleIcon, window);

                    nav.IsBackEnabled = false;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    Assert.Equal(Visibility.Collapsed, titleBarBack.Visibility);
                    Assert.Equal(titleIconWithBackX - 42.0, GetVisualX(titleIcon, window), 1.5);
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Navigation items start just below the extended title bar.
        /// </summary>
        [Fact]
        public Task MainWindow_ExtendedTitleBar_KeepsNavigationItemsBelowTitleBarAsync()
        {
            return WpfTestSta.RunOnStaAsync(static delegate
            {
                MainWindow window = DemoTestHost.CreateShownMainWindow();
                try
                {
                    Controls.NavigationView nav = Assert.IsType<Controls.NavigationView>(DemoTestHost.FindByName<Controls.NavigationView>(window, "DemoNav"), exactMatch: false);
                    nav.PaneDisplayMode = NavigationViewPaneDisplayMode.Left;
                    nav.IsPaneToggleButtonVisible = true;

                    window.ExtendsContentIntoTitleBar = true;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    // FluenceWindow.DefaultTitleBarHeight, the WinUI 3 canonical expanded title bar.
                    Assert.Equal(48.0, window.TitleBarHeight, 0.01);

                    Controls.NavigationViewItem firstItem = Assert.IsType<Controls.NavigationViewItem>(nav.Items.Count > 0 ? nav.Items[0] as Controls.NavigationViewItem : null);
                    double? itemY = GetVisualY(firstItem, window);
                    Assert.True(itemY >= window.TitleBarHeight - 0.5,
                        "The first navigation item should be below the extended title bar. itemY=" + itemY.Value.ToString(format: null, CultureInfo.InvariantCulture) + ", titleBarHeight=" + window.TitleBarHeight.ToString(CultureInfo.InvariantCulture));
                    Assert.True(itemY <= window.TitleBarHeight + 14.0,
                        "The first navigation item should not keep the old extra title-bar spacer. itemY=" + itemY.Value.ToString(format: null, CultureInfo.InvariantCulture) + ", titleBarHeight=" + window.TitleBarHeight.ToString(CultureInfo.InvariantCulture));
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Top navigation keeps the pane open, hides the pane toggle and uses a nonextended title bar.
        /// </summary>
        [Fact]
        public Task MainWindow_TopPane_UsesNonExtendedTitleBarWithoutPaneToggleChromeAsync()
        {
            return WpfTestSta.RunOnStaAsync(static delegate
            {
                MainWindow window = DemoTestHost.CreateShownMainWindow();
                try
                {
                    Controls.NavigationView nav = Assert.IsType<Controls.NavigationView>(DemoTestHost.FindByName<Controls.NavigationView>(window, "DemoNav"), exactMatch: false);
                    window.ExtendsContentIntoTitleBar = false;
                    nav.PaneDisplayMode = NavigationViewPaneDisplayMode.Top;
                    nav.IsPaneOpen = false;
                    nav.IsPaneToggleButtonVisible = true;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    nav.IsBackEnabled = true;
                    nav.IsBackButtonVisible = true;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    Assert.False(window.ExtendsContentIntoTitleBar,
                        "Top NavigationView mode should keep the FluenceWindow title bar non-extended.");
                    Assert.True(nav.IsPaneOpen, "Top NavigationView mode should coerce IsPaneOpen=True.");
                    Assert.False(nav.IsPaneToggleButtonVisible,
                        "Top NavigationView mode should coerce the pane toggle hidden.");

                    Controls.TitleBar shellTitleBar = Assert.IsType<Controls.TitleBar>(DemoTestHost.FindByName<Controls.TitleBar>(window, "ShellTitleBar"), exactMatch: false);
                    Button titleBarToggle = Assert.IsType<Button>(DemoTestHost.FindByName<Button>(shellTitleBar, "PART_PaneToggleButton"), exactMatch: false);
                    Assert.Equal(Visibility.Collapsed, titleBarToggle.Visibility);
                    Button titleBarBack = Assert.IsType<Button>(DemoTestHost.FindByName<Button>(shellTitleBar, "PART_BackButton"), exactMatch: false);
                    Assert.Equal(Visibility.Visible, titleBarBack.Visibility);
                    TextBlock titleBarBackGlyph = Assert.IsType<TextBlock>(DemoTestHost.FindVisualChildren<TextBlock>(titleBarBack).FirstOrDefault(), exactMatch: false);
                    Assert.Equal(16.0, titleBarBackGlyph.FontSize, 0.01);
                    ContentPresenter titleIcon = Assert.IsType<ContentPresenter>(DemoTestHost.FindByName<ContentPresenter>(shellTitleBar, "PART_IconPresenter"), exactMatch: false);
                    Controls.AutoSuggestBox search = Assert.IsType<Controls.AutoSuggestBox>(DemoTestHost.FindByName<Controls.AutoSuggestBox>(window, "NavSearchBox"), exactMatch: false);
                    Assert.Equal(Visibility.Visible, titleIcon.Visibility);
                    Assert.True(GetVisualX(titleBarBack, window) < GetVisualX(titleIcon, window), "Top mode back should be the first visible title-bar item.");
                    Assert.True(GetVisualX(titleBarBack, window) < GetVisualX(search, window), "Top mode back should appear before centered title-bar content.");

                    _ = nav.ApplyTemplate();
                    Button internalBack = Assert.IsType<Button>(nav.Template.FindName(Controls.NavigationView.PART_BackButton, nav));
                    Button? internalToggle = nav.Template.FindName(Controls.NavigationView.PART_PaneToggleButton, nav) as Button;
                    Assert.Equal(Visibility.Collapsed, internalBack.Visibility);
                    Assert.Null(internalToggle);

                    Controls.NavigationViewItem firstItem = Assert.IsType<Controls.NavigationViewItem>(nav.Items.Count > 0 ? nav.Items[0] as Controls.NavigationViewItem : null);
                    Assert.Equal(Visibility.Visible, firstItem.Visibility);
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Selecting Settings in the footer opens its page and marks the footer item as selected.
        /// </summary>
        [Fact]
        public Task MainWindow_SettingsFooter_NavigatesToSelectableSettingsPageAsync()
        {
            return WpfTestSta.RunOnStaAsync(static delegate
            {
                MainWindow window = DemoTestHost.CreateShownMainWindow();
                try
                {
                    Controls.NavigationView nav = Assert.IsType<Controls.NavigationView>(DemoTestHost.FindByName<Controls.NavigationView>(window, "DemoNav"), exactMatch: false);
                    Controls.NavigationViewItem settings = Assert.IsType<Controls.NavigationViewItem>(DemoTestHost.FindByName<Controls.NavigationViewItem>(window, "SettingsNavigationItem"), exactMatch: false);
                    Assert.Null(DemoTestHost.FindByName<FrameworkElement>(window, "PaneModeToggle"));

                    InvokeSettingsItem(settings);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    // A footer invocation clears the main selection, so read the hosting frame
                    // directly rather than through the selected-item helper.
                    Frame settingsFrame = Assert.IsType<Frame>(nav.Content, exactMatch: false);
                    _ = Assert.IsType<GallerySettingsPage>(settingsFrame.Content, exactMatch: false);
                    Assert.True(settings.IsSelected,
                        "The footer Settings item should show the same selected state as navigation list items.");
                    Assert.True(nav.FooterMenuItems.Contains(settings),
                        "Settings should live in the FooterMenuItems region.");
                    Assert.Same(settings, nav.SelectedFooterItem);
                    Assert.Null(nav.SelectedItem);
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Closing the left pane hides the Settings label while the footer item remains visible.
        /// </summary>
        [Fact]
        public Task MainWindow_SettingsFooter_CollapsesLabelWhenPaneClosedAsync()
        {
            return WpfTestSta.RunOnStaAsync(static delegate
            {
                MainWindow window = DemoTestHost.CreateShownMainWindow();
                try
                {
                    Controls.NavigationView nav = Assert.IsType<Controls.NavigationView>(DemoTestHost.FindByName<Controls.NavigationView>(window, "DemoNav"), exactMatch: false);
                    Controls.NavigationViewItem settings = Assert.IsType<Controls.NavigationViewItem>(DemoTestHost.FindByName<Controls.NavigationViewItem>(window, "SettingsNavigationItem"), exactMatch: false);

                    Assert.Equal(NavigationViewPaneDisplayMode.Left, nav.PaneDisplayMode);
                    // As a FooterMenuItems entry, Settings uses the standard NavigationViewItem template:
                    // the label is collapsed/shown by the template (it is not emptied), exactly like the
                    // main menu items. Content stays "Settings" throughout.
                    Assert.Equal("Settings", settings.Content as string, StringComparer.Ordinal);
                    ContentPresenter label = Assert.IsType<ContentPresenter>(DemoTestHost.FindByName<ContentPresenter>(settings, "ContentPresenter"), exactMatch: false);
                    Assert.Equal(Visibility.Visible, label.Visibility);

                    nav.PaneDisplayMode = NavigationViewPaneDisplayMode.LeftCompact;
                    nav.IsPaneOpen = false;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    label = Assert.IsType<ContentPresenter>(DemoTestHost.FindByName<ContentPresenter>(settings, "ContentPresenter"), exactMatch: false);
                    Assert.Equal(Visibility.Collapsed, label.Visibility);
                    Assert.Equal(Visibility.Visible, settings.Visibility);
                    Controls.FontIcon settingsIcon = Assert.IsType<Controls.FontIcon>(settings.Icon);
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Automatic navigation adapts to the window width, and an explicit choice in Settings takes precedence.
        /// </summary>
        [Fact]
        public Task MainWindow_AutomaticPaneAdaptsToWidthAndRespectsSettingsAsync()
        {
            return WpfTestSta.RunOnStaAsync(async static () =>
            {
                bool? previousMotion = MotionHelper.OverrideIsMotionEnabled;
                MainWindow window = DemoTestHost.CreateShownMainWindow();
                try
                {
                    MotionHelper.OverrideIsMotionEnabled = true;
                    Controls.NavigationView nav = Assert.IsType<Controls.NavigationView>(DemoTestHost.FindByName<Controls.NavigationView>(window, "DemoNav"), exactMatch: false);
                    window.NavigateTo("settings");
                    window.Width = 1100;
                    window.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.Width = 700;
                    window.UpdateLayout();
                    Assert.True(nav.GetPaneColumnWidthForTesting() > 48.0,
                        "Automatic collapse should animate from the expanded pane width.");
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    Assert.True(window.IsDemoNavigationAutomatic);
                    Assert.Equal(NavigationViewPaneDisplayMode.LeftCompact, window.GetDemoNavigationPaneDisplayMode());
                    Assert.False(window.IsDemoNavigationPaneOpen());
                    Assert.True(await DispatcherWaits.WaitUntilAsync(window.Dispatcher, 3000,
                        () => Math.Abs(nav.GetPaneColumnWidthForTesting() - 48.0) <= 0.5).ConfigureAwait(true));
                    Controls.NavigationViewItem settings = Assert.IsType<Controls.NavigationViewItem>(DemoTestHost.FindByName<Controls.NavigationViewItem>(window, "SettingsNavigationItem"), exactMatch: false);
                    ContentPresenter label = Assert.IsType<ContentPresenter>(DemoTestHost.FindByName<ContentPresenter>(settings, "ContentPresenter"), exactMatch: false);
                    Assert.Equal(Visibility.Collapsed, label.Visibility);
                    Assert.Equal(Visibility.Visible, settings.Visibility);

                    window.Width = 1100;
                    window.UpdateLayout();
                    Assert.True(nav.GetPaneColumnWidthForTesting() < 320.0,
                        "Automatic expansion should begin at the compact pane width.");
                    Assert.True(await DispatcherWaits.WaitUntilAsync(window.Dispatcher, 3000,
                        () => Math.Abs(nav.GetPaneColumnWidthForTesting() - 320.0) <= 0.5).ConfigureAwait(true));
                    Assert.Equal(NavigationViewPaneDisplayMode.Left, nav.PaneDisplayMode);
                    Assert.True(nav.IsPaneOpen);

                    Controls.ComboBox navigationStyle = Assert.IsType<Controls.ComboBox>(
                        FindVisualChildByName<Controls.ComboBox>(window, "NavigationStyleComboBox"), exactMatch: false);
                    Assert.Equal(SettingsNavigationOption.Automatic, Assert.IsType<ComboBoxItem>(navigationStyle.SelectedItem).Tag);
                    navigationStyle.SelectedIndex = 0;
                    window.Width = 1100;
                    window.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    Assert.False(window.IsDemoNavigationAutomatic);
                    Assert.Equal(NavigationViewPaneDisplayMode.Top, window.GetDemoNavigationPaneDisplayMode());

                    navigationStyle.SelectedIndex = 3;
                    Assert.True(window.IsDemoNavigationAutomatic);
                    Assert.Equal(NavigationViewPaneDisplayMode.Left, window.GetDemoNavigationPaneDisplayMode());
                }
                finally
                {
                    CloseWindowAndDrain(window);
                    MotionHelper.OverrideIsMotionEnabled = previousMotion;
                }
            });
        }

        /// <summary>
        /// Opening Settings from a closed compact pane preserves the pane mode and its collapsed state.
        /// </summary>
        [Fact]
        public Task MainWindow_SettingsFooter_DoesNotForceTopPaneModeWhenOpenedAsync()
        {
            return WpfTestSta.RunOnStaAsync(static delegate
            {
                MainWindow window = DemoTestHost.CreateShownMainWindow();
                try
                {
                    Controls.NavigationView nav = Assert.IsType<Controls.NavigationView>(DemoTestHost.FindByName<Controls.NavigationView>(window, "DemoNav"), exactMatch: false);
                    Controls.NavigationViewItem settings = Assert.IsType<Controls.NavigationViewItem>(DemoTestHost.FindByName<Controls.NavigationViewItem>(window, "SettingsNavigationItem"), exactMatch: false);

                    window.SetDemoNavigationPaneDisplayMode(NavigationViewPaneDisplayMode.LeftCompact);
                    nav.IsPaneOpen = false;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    InvokeSettingsItem(settings);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    Assert.Equal(NavigationViewPaneDisplayMode.LeftCompact, nav.PaneDisplayMode);
                    Assert.False(nav.IsPaneOpen,
                        "Opening Settings must preserve the real collapsed pane state.");

                    Controls.ComboBox navigationStyle = Assert.IsType<Controls.ComboBox>(DemoTestHost.FindByName<Controls.ComboBox>(nav.Content as DependencyObject, "NavigationStyleComboBox"), exactMatch: false);
                    Assert.Equal(2, navigationStyle.SelectedIndex);
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// At minimum width, the top navigation leaves space between Trees, the overflow button and Settings.
        /// </summary>
        [Fact]
        public Task MainWindow_TopPane_OverflowButtonDoesNotOverlapTreesAtMinimumWidthAsync()
        {
            return WpfTestSta.RunOnStaAsync(static delegate
            {
                MainWindow window = DemoTestHost.CreateShownMainWindow();
                try
                {
                    window.Width = 698;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    Controls.NavigationView nav = Assert.IsType<Controls.NavigationView>(DemoTestHost.FindByName<Controls.NavigationView>(window, "DemoNav"), exactMatch: false);
                    nav.PaneDisplayMode = NavigationViewPaneDisplayMode.Top;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    FrameworkElement overflowButton = Assert.IsType<FrameworkElement>(DemoTestHost.FindByName<FrameworkElement>(nav, Controls.NavigationView.PART_TopOverflowButton), exactMatch: false);
                    Assert.Equal(Visibility.Visible, overflowButton.Visibility);
                    int visibleNavigationItems = nav.Items.OfType<Controls.NavigationViewItem>().Count(static item => item.Visibility is Visibility.Visible);
                    Assert.True(visibleNavigationItems > 1,
                        "Top pane should show every navigation item that fits before the overflow button would overlap the Top toggle status.");
                    Controls.NavigationViewItem settings = Assert.IsType<Controls.NavigationViewItem>(DemoTestHost.FindByName<Controls.NavigationViewItem>(window, "SettingsNavigationItem"), exactMatch: false);
                    double overflowRight = GetVisualX(overflowButton, nav) + overflowButton.ActualWidth;
                    double settingsLeft = GetVisualX(settings, nav);
                    Assert.True(overflowRight <= settingsLeft - 4.0 + 1.5, "The three-dot overflow entry should stop before it overlaps the Settings item.");

                    Controls.NavigationViewItem trees = Assert.IsType<Controls.NavigationViewItem>(nav.Items.OfType<Controls.NavigationViewItem>().FirstOrDefault(static navItem => string.Equals(navItem.Content as string, "Trees", StringComparison.Ordinal)));
                    if (trees.Visibility is Visibility.Visible)
                    {
                        double treesRight = GetVisualX(trees, nav) + trees.ActualWidth;
                        double overflowLeft = GetVisualX(overflowButton, nav);
                        Assert.True(treesRight <= overflowLeft - 4.0 + 1.5, "Trees must not overlap the three-dot overflow entry.");
                    }
                }
                finally
                {
                    window.Close();
                }
            });
        }

        // This test drives the shell's title-bar pane toggle to observe the sidebar-width
        // animation, so it is a shell test even though its name carries the GallerySettingsPage
        // prefix. See Task 26's method-to-class mapping for the reconciliation.
        /// <summary>
        /// The navigation style selector follows the title-bar pane toggle as the left pane animates between expanded and compact widths.
        /// </summary>
        [Fact]
        public Task GallerySettingsPage_NavigationStyleCombo_FollowsShellPaneToggleAsync()
        {
            return WpfTestSta.RunOnStaAsync(async static delegate
            {
                MainWindow window = DemoTestHost.CreateShownMainWindow();
                try
                {
                    Controls.NavigationView nav = Assert.IsType<Controls.NavigationView>(DemoTestHost.FindByName<Controls.NavigationView>(window, "DemoNav"), exactMatch: false);

                    window.NavigateTo("settings");
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    object settingsPage = nav.Content
                        ?? throw new InvalidOperationException("Settings navigation should create a live Settings page.");
                    Controls.ComboBox navigationStyle = Assert.IsType<Controls.ComboBox>(DemoTestHost.FindByName<Controls.ComboBox>(settingsPage as DependencyObject, "NavigationStyleComboBox"), exactMatch: false);

                    navigationStyle.SelectedIndex = 1;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    Assert.Equal(NavigationViewPaneDisplayMode.Left, nav.PaneDisplayMode);
                    Assert.True(nav.IsPaneOpen, "Left navigation should be expanded before the pane toggle is clicked.");
                    Assert.Equal(1, navigationStyle.SelectedIndex);

                    Controls.TitleBar shellTitleBar = Assert.IsType<Controls.TitleBar>(DemoTestHost.FindByName<Controls.TitleBar>(window, "ShellTitleBar"), exactMatch: false);
                    Button titleBarToggle = Assert.IsType<Button>(DemoTestHost.FindByName<Button>(shellTitleBar, "PART_PaneToggleButton"), exactMatch: false);
                    Assert.Equal(Visibility.Visible, titleBarToggle.Visibility);

                    titleBarToggle.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, titleBarToggle));
                    Assert.True(nav.GetPaneColumnWidthForTesting() > 48.0,
                        "Collapsing Left navigation should start the sidebar width animation instead of snapping to compact width.");
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    Assert.Equal(NavigationViewPaneDisplayMode.Left, nav.PaneDisplayMode);
                    Assert.False(nav.IsPaneOpen,
                        "Clicking the shell pane toggle should collapse the Left pane.");
                    Assert.Equal(2, navigationStyle.SelectedIndex);

                    Assert.True(await DispatcherWaits.WaitUntilAsync(window.Dispatcher, 3000,
                        () => Math.Abs(nav.GetPaneColumnWidthForTesting() - 48.0) <= 0.5).ConfigureAwait(true),
                        "Collapsed Left navigation must reach compact width before the pane toggles open again.");
                    window.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    titleBarToggle.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, titleBarToggle));
                    Assert.True(nav.GetPaneColumnWidthForTesting() < 280.0, "Expanding Left navigation should start from the current compact width instead of snapping open.");
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    Assert.Equal(NavigationViewPaneDisplayMode.Left, nav.PaneDisplayMode);
                    Assert.True(nav.IsPaneOpen,
                        "Expanded Left should keep the pane open after the second pane-toggle click.");
                    Assert.Equal(1, navigationStyle.SelectedIndex);
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// A long window title is kept whole with a gap before the search box.
        /// </summary>
        [Fact]
        public Task MainWindow_ExtendedTitleBar_TrimsTitleToSearchClearanceAsync()
        {
            return WpfTestSta.RunOnStaAsync(static delegate
            {
                MainWindow window = DemoTestHost.CreateShownMainWindow();
                try
                {
                    Controls.NavigationView nav = Assert.IsType<Controls.NavigationView>(DemoTestHost.FindByName<Controls.NavigationView>(window, "DemoNav"), exactMatch: false);
                    nav.PaneDisplayMode = NavigationViewPaneDisplayMode.Left;
                    nav.IsPaneToggleButtonVisible = true;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    window.Width = 1200;
                    window.SetUserShowIcon(show: true, window.Icon);
                    window.SetUserShowTitle(show: true, "Fluence.Wpf Control Gallery Extended Title That Should Trim Before Search");
                    window.ExtendsContentIntoTitleBar = true;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    Controls.TitleBar shellTitleBar = Assert.IsType<Controls.TitleBar>(DemoTestHost.FindByName<Controls.TitleBar>(window, "ShellTitleBar"), exactMatch: false);
                    TextBlock titleText = Assert.IsType<TextBlock>(DemoTestHost.FindByName<TextBlock>(shellTitleBar, "PART_TitleText"), exactMatch: false);
                    Controls.AutoSuggestBox search = Assert.IsType<Controls.AutoSuggestBox>(DemoTestHost.FindByName<Controls.AutoSuggestBox>(window, "NavSearchBox"), exactMatch: false);
                    Assert.Equal(Visibility.Visible, titleText.Visibility);
                    double titleRight = GetVisualX(titleText, window) + titleText.ActualWidth;
                    double searchLeft = GetVisualX(search, window);
                    double titleClearanceRight = searchLeft - 12.0;
                    Assert.InRange(titleRight, 0.0, titleClearanceRight + 0.5);
                    Assert.Equal(double.PositiveInfinity, titleText.MaxWidth);
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// At a narrow width the title leaves space for search while the app icon remains visible.
        /// </summary>
        [Fact]
        public Task MainWindow_ExtendedTitleBar_HidesTitleTextWhenItOverlapsSearchAsync()
        {
            return WpfTestSta.RunOnStaAsync(static delegate
            {
                MainWindow window = DemoTestHost.CreateShownMainWindow();
                try
                {
                    Controls.NavigationView nav = Assert.IsType<Controls.NavigationView>(DemoTestHost.FindByName<Controls.NavigationView>(window, "DemoNav"), exactMatch: false);
                    nav.PaneDisplayMode = NavigationViewPaneDisplayMode.Left;
                    nav.IsPaneToggleButtonVisible = true;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    window.Width = 760;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    window.SetUserShowIcon(show: true, window.Icon);
                    window.SetUserShowTitle(show: true, "Fluence.Wpf Control Gallery Extended Title That Should Not Overlap The Search Box");
                    window.ExtendsContentIntoTitleBar = true;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    Controls.TitleBar shellTitleBar = Assert.IsType<Controls.TitleBar>(DemoTestHost.FindByName<Controls.TitleBar>(window, "ShellTitleBar"), exactMatch: false);
                    ContentPresenter titleIcon = Assert.IsType<ContentPresenter>(DemoTestHost.FindByName<ContentPresenter>(shellTitleBar, "PART_IconPresenter"), exactMatch: false);
                    TextBlock titleText = Assert.IsType<TextBlock>(DemoTestHost.FindByName<TextBlock>(shellTitleBar, "PART_TitleText"), exactMatch: false);
                    Assert.Equal(Visibility.Visible, titleIcon.Visibility);
                    if (titleText.Visibility is Visibility.Visible)
                    {
                        Controls.AutoSuggestBox search = Assert.IsType<Controls.AutoSuggestBox>(DemoTestHost.FindByName<Controls.AutoSuggestBox>(window, "NavSearchBox"), exactMatch: false);
                        double titleRight = GetVisualX(titleText, window) + titleText.ActualWidth;
                        double searchLeft = GetVisualX(search, window);
                        Assert.True(titleRight <= searchLeft - 12.0, "Visible title text must keep a 12px clearance before the search box.");
                    }
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// At minimum window width the search box stays clear of the caption and title.
        /// </summary>
        [Fact]
        public Task MainWindow_ExtendedTitleBar_DoesNotLetTitleOverlapSearchAtMinimumWidthAsync()
        {
            return WpfTestSta.RunOnStaAsync(static delegate
            {
                MainWindow window = DemoTestHost.CreateShownMainWindow();
                try
                {
                    Controls.NavigationView nav = Assert.IsType<Controls.NavigationView>(DemoTestHost.FindByName<Controls.NavigationView>(window, "DemoNav"), exactMatch: false);
                    nav.PaneDisplayMode = NavigationViewPaneDisplayMode.Left;
                    nav.IsPaneToggleButtonVisible = true;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    window.Width = 698;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    window.SetUserShowIcon(show: true, window.Icon);
                    window.SetUserShowTitle(show: true, "Fluence.Wpf Control Gallery Extended Title That Must Never Overlap Search");
                    window.ExtendsContentIntoTitleBar = true;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    Controls.TitleBar shellTitleBar = Assert.IsType<Controls.TitleBar>(DemoTestHost.FindByName<Controls.TitleBar>(window, "ShellTitleBar"), exactMatch: false);
                    Controls.AutoSuggestBox search = Assert.IsType<Controls.AutoSuggestBox>(DemoTestHost.FindByName<Controls.AutoSuggestBox>(window, "NavSearchBox"), exactMatch: false);
                    Assert.True(search.TranslatePoint(new Point(search.ActualWidth, 0), shellTitleBar).X <= shellTitleBar.ActualWidth);

                    TextBlock titleText = Assert.IsType<TextBlock>(DemoTestHost.FindByName<TextBlock>(shellTitleBar, "PART_TitleText"), exactMatch: false);
                    if (titleText.Visibility is Visibility.Visible)
                    {
                        double titleRight = GetVisualX(titleText, window) + titleText.ActualWidth;
                        double searchLeft = GetVisualX(search, window);
                        Assert.True(titleRight <= searchLeft - 12.0, "Visible title text must keep a 12px clearance before the centered search box.");
                    }
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Widening the window restores space for the title text beside search.
        /// </summary>
        [Fact]
        public Task MainWindow_ExtendedTitleBar_RestoresTitleTextWhenSearchHasRoomAsync()
        {
            return WpfTestSta.RunOnStaAsync(static delegate
            {
                MainWindow window = DemoTestHost.CreateShownMainWindow();
                try
                {
                    Controls.NavigationView nav = Assert.IsType<Controls.NavigationView>(DemoTestHost.FindByName<Controls.NavigationView>(window, "DemoNav"), exactMatch: false);
                    nav.PaneDisplayMode = NavigationViewPaneDisplayMode.Left;
                    nav.IsPaneToggleButtonVisible = true;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    window.Width = 760;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    window.SetUserShowIcon(show: true, window.Icon);
                    window.SetUserShowTitle(show: true, "Fluence.Wpf Control Gallery Extended Title That Should Not Overlap The Search Box");
                    window.ExtendsContentIntoTitleBar = true;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    Controls.TitleBar shellTitleBar = Assert.IsType<Controls.TitleBar>(DemoTestHost.FindByName<Controls.TitleBar>(window, "ShellTitleBar"), exactMatch: false);
                    TextBlock titleText = Assert.IsType<TextBlock>(DemoTestHost.FindByName<TextBlock>(shellTitleBar, "PART_TitleText"), exactMatch: false);
                    if (titleText.Visibility is Visibility.Visible)
                    {
                        Controls.AutoSuggestBox setupSearch = Assert.IsType<Controls.AutoSuggestBox>(DemoTestHost.FindByName<Controls.AutoSuggestBox>(window, "NavSearchBox"), exactMatch: false);
                        double titleRight = GetVisualX(titleText, window) + titleText.ActualWidth;
                        double searchLeft = GetVisualX(setupSearch, window);
                        Assert.True(titleRight <= searchLeft - 12.0, "Setup should hide or trim title text before it crosses the 12px search clearance.");
                    }

                    window.Width = 1200;
                    window.SetUserShowTitle(show: true, "Fluence.Wpf");
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    titleText = Assert.IsType<TextBlock>(DemoTestHost.FindByName<TextBlock>(shellTitleBar, "PART_TitleText"));
                    Controls.AutoSuggestBox search = Assert.IsType<Controls.AutoSuggestBox>(DemoTestHost.FindByName<Controls.AutoSuggestBox>(window, "NavSearchBox"), exactMatch: false);
                    Assert.Equal(Visibility.Visible, titleText.Visibility);
                    Assert.Equal("Fluence.Wpf", titleText.Text, StringComparer.Ordinal);
                    Assert.True(GetVisualX(titleText, window) + titleText.ActualWidth + 12.0 <= GetVisualX(search, window),
                        "Visible title text should keep the search clearance gap.");
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Hiding the app icon, title or caption buttons leaves the horizontal search position unchanged.
        /// </summary>
        [Fact]
        public Task MainWindow_TitleBarSearch_DoesNotShiftWhenChromeOptionsChangeAsync()
        {
            return WpfTestSta.RunOnStaAsync(static delegate
            {
                MainWindow window = DemoTestHost.CreateShownMainWindow();
                try
                {
                    Controls.AutoSuggestBox search = Assert.IsType<Controls.AutoSuggestBox>(DemoTestHost.FindByName<Controls.AutoSuggestBox>(window, "NavSearchBox"), exactMatch: false);

                    double? initialX = GetVisualX(search, window);

                    window.SetUserShowIcon(show: false, window.Icon);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    Assert.Equal(initialX ?? double.MaxValue, GetVisualX(search, window), 1.0);

                    window.SetUserShowTitle(show: false, window.Title);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    Assert.Equal(initialX ?? double.MaxValue, GetVisualX(search, window), 1.0);

                    window.IsMinimizeButtonVisible = Visibility.Collapsed;
                    window.IsMaximizeButtonVisible = Visibility.Collapsed;
                    window.IsCloseButtonVisible = Visibility.Collapsed;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    Assert.Equal(initialX ?? double.MaxValue, GetVisualX(search, window), 1.0);
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Every catalog page registered for inline samples exposes at least one nonempty XAML example.
        /// </summary>
        [Fact]
        public Task MainWindow_NonHomePagesExposeInlineSourceSamplesAsync()
        {
            return WpfTestSta.RunOnStaAsync(static delegate
            {
                MainWindow window = DemoTestHost.CreateShownMainWindow();
                try
                {
                    // Home, Icons, and Colors render directly without DemoSampleControl source
                    // samples, so the sample page list excludes them.
                    foreach (DemoNavigationItem item in GalleryPageCatalog.SampleItems)
                    {
                        window.NavigateTo(item.Route);
                        WpfTestSta.DrainDispatcher(window.Dispatcher);
                        window.UpdateLayout();
                        WpfTestSta.DrainDispatcher(window.Dispatcher);

                        object content = GetSelectedPageContent(window);
                        DependencyObject root = Assert.IsType<DependencyObject>(content, exactMatch: false);

                        bool found = DemoTestHost.FindVisualChildren<DemoSampleControl>(root).Any(static sample => !string.IsNullOrWhiteSpace(sample.XamlSource));
                        Assert.True(found, "Page must expose at least one inline XAML source sample: " + item.PageType.Name);
                    }
                }
                finally
                {
                    window.Close();
                }
            });
        }

        private static async Task SelectMainWindowNavPageAsync(MainWindow window, Dispatcher dispatcher, string itemContent)
        {
            Controls.NavigationView nav = Assert.IsType<Controls.NavigationView>(window.FindName("DemoNav"));

            window.NavigateTo(itemContent);
            WpfTestSta.DrainDispatcher(dispatcher);
            await WpfTestSta.WaitForDispatcherPriorityAsync(dispatcher, DispatcherPriority.Loaded).ConfigureAwait(true);
            await WpfTestSta.WaitForDispatcherPriorityAsync(dispatcher, DispatcherPriority.ContextIdle).ConfigureAwait(true);
            window.UpdateLayout();
            WpfTestSta.DrainDispatcher(dispatcher);

            Controls.NavigationViewItem? selected = nav.SelectedItem as Controls.NavigationViewItem;
            string? selectedLabel = selected is null ? null : selected.Content as string;
            string? selectedTag = selected is null ? null : selected.Tag as string;
            bool matchesRequest = string.Equals(selectedLabel, itemContent, StringComparison.OrdinalIgnoreCase) ||
                (selectedTag?.IndexOf(itemContent, StringComparison.OrdinalIgnoreCase) >= 0);
            if (selected is null || nav.Content is null || !matchesRequest)
            {
                Assert.Fail(string.Format("Navigation item '{0}' should exist.", itemContent));
            }
        }

        /// <summary>
        /// Returns the gallery page the shell is showing. The pages are Page objects, so the shell
        /// hosts them in a Frame rather than assigning the navigation view's content directly.
        /// </summary>
        /// <param name="window">The shell window.</param>
        /// <returns>The hosted page.</returns>
        private static object GetSelectedPageContent(MainWindow window)
        {
            Controls.NavigationView nav = Assert.IsType<Controls.NavigationView>(DemoTestHost.FindByName<Controls.NavigationView>(window, "DemoNav"), exactMatch: false);

            Assert.NotNull(nav.SelectedItem as Controls.NavigationViewItem);
            Frame frame = Assert.IsType<Frame>(nav.Content, exactMatch: false);
            return frame.Content;
        }

        private static void InvokeTitleBarBack(Controls.TitleBar titleBar)
        {
            Button backButton = Assert.IsType<Button>(DemoTestHost.FindByName<Button>(titleBar, "PART_BackButton"), exactMatch: false);
            backButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, backButton));
            WpfTestSta.DrainDispatcher(titleBar.Dispatcher);
        }

        private static void InvokeSettingsItem(Controls.NavigationViewItem settingsItem)
        {
            // Settings is a FooterMenuItems entry; drive selection through the same control path a
            // click/keyboard invocation uses (raises ItemInvoked and shows the footer indicator).
            Controls.NavigationView.FromItemContainer(settingsItem)?.SelectFooterMenuItem(settingsItem);
            WpfTestSta.DrainDispatcher(settingsItem.Dispatcher);
        }

        private static void AssertButtonShowsGlyph(Controls.Button button, string glyph)
        {
            TextBlock glyphTextBlock = Assert.IsType<TextBlock>(FindButtonGlyphTextBlock(button, glyph), exactMatch: false);
            Assert.True(glyphTextBlock.IsVisible, "Expected button glyph should be visible.");
            Assert.True(glyphTextBlock.ActualWidth > 0, "Expected button glyph should occupy layout space.");
        }

        private static TextBlock? FindButtonIconTextBlock(Controls.Button button)
        {
            return FindVisualChildren<TextBlock>(button).FirstOrDefault(static textBlock => textBlock.FontFamily is FontFamily fontFamily && fontFamily.Source?.IndexOf("Segoe Fluent Icons", StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static void AssertGlyphWithinButtonBounds(Window window, Controls.Button button, string glyph)
        {
            TextBlock glyphTextBlock = Assert.IsType<TextBlock>(FindButtonGlyphTextBlock(button, glyph), exactMatch: false);

            Assert.True(glyphTextBlock.IsVisible, "Expected button glyph should be visible.");
            Assert.True(glyphTextBlock.ActualWidth > 0, "Expected button glyph should occupy layout space.");

            Point buttonOrigin = button.TransformToAncestor(window).Transform(new Point(0, 0));
            Point glyphOrigin = glyphTextBlock.TransformToAncestor(window).Transform(new Point(0, 0));
            double buttonRight = buttonOrigin.X + button.ActualWidth;
            double buttonBottom = buttonOrigin.Y + button.ActualHeight;
            double glyphRight = glyphOrigin.X + glyphTextBlock.ActualWidth;
            double glyphBottom = glyphOrigin.Y + glyphTextBlock.ActualHeight;

            Assert.True(glyphOrigin.X >= buttonOrigin.X - 0.5, "Expected button glyph should not render left of the button.");
            Assert.True(glyphOrigin.Y >= buttonOrigin.Y - 0.5, "Expected button glyph should not render above the button.");
            Assert.True(glyphRight <= buttonRight + 0.5, "Expected button glyph should not render right of the button.");
            Assert.True(glyphBottom <= buttonBottom + 0.5, "Expected button glyph should not render below the button.");
        }

        private static void AssertControlHasThemedBorder(System.Windows.Controls.Control control)
        {
            Assert.Equal(new Thickness(1), control.BorderThickness);
            Assert.NotNull(control.BorderBrush);
        }

        // Visual-tree-only walker, distinct from GalleryIconsPageTests' logical-plus-visual
        // CountVisualChildren: this one counts the ToggleSwitch sample on the Selection page,
        // which is always realized in the visual tree.
        private static int CountVisualChildren<T>(DependencyObject root) where T : DependencyObject
        {
            int count = 0;
            foreach (T child in FindVisualChildren<T>(root))
            {
                count++;
            }

            return count;
        }

        private static Controls.RepeatButton? FindRepeatButtonByContent(DependencyObject root, string content)
        {
            return FindVisualChildren<Controls.RepeatButton>(root).FirstOrDefault(repeatButton => string.Equals(repeatButton.Content as string, content, StringComparison.Ordinal));
        }

        private static void AssertBrushIsTransparent(Brush brush)
        {
            if (brush is SolidColorBrush solid)
            {
                Assert.Equal(0, solid.Color.A);
            }
        }

        private static Controls.ToggleButton? FindToggleButtonByContent(DependencyObject root, string content)
        {
            return FindVisualChildren<Controls.ToggleButton>(root).FirstOrDefault(button => string.Equals(button.Content as string, content, StringComparison.Ordinal));
        }

        private static Controls.RadioButton? FindRadioButtonByContent(DependencyObject root, string content)
        {
            return FindVisualChildren<Controls.RadioButton>(root).FirstOrDefault(radioButton => string.Equals(radioButton.Content as string, content, StringComparison.Ordinal));
        }

        private sealed class BindingErrorListener : TraceListener
        {
            public List<string> Messages { get; } = [];

            public override void Write(string? message)
            {
                // WPF writes the trace header through Write; only the message line matters.
            }

            public override void WriteLine(string? message)
            {
                if (message is not null && !string.IsNullOrWhiteSpace(message))
                {
                    Messages.Add(message);
                }
            }
        }
    }
}
