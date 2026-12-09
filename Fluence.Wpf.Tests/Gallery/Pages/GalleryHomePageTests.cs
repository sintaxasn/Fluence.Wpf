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
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Fluence.Wpf.Demo;
using Fluence.Wpf.Demo.Helpers;
using Fluence.Wpf.Demo.Pages;
using Fluence.Wpf.Helpers;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;
using static Fluence.Wpf.Tests.Infrastructure.InputSimulation;

namespace Fluence.Wpf.Tests.Gallery.Pages
{
    /// <summary>
    /// Covers <see cref="GalleryHomePage"/>.
    /// </summary>
    public sealed class GalleryHomePageTests : IAsyncLifetime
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

        /// <summary>
        /// The home hero uses its theme material and switches to a legible fallback in High Contrast.
        /// </summary>
        [Fact]
        public Task GalleryHomePage_HeroUsesThemeAcrylicWithHighContrastFallbackAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                GalleryHomePage page = new();
                Window window = DemoTestHost.CreateHostWindow(page);
                try
                {
                    Image mark = Find<Image>(page, "BrandHeroImage");
                    Image banner = Find<Image>(page, "HeroBanner");
                    FrameworkElement textLockup = Find<FrameworkElement>(page, "HeroTextLockup");
                    Rectangle lockupMark = Find<Rectangle>(page, "HeroLockupMark");
                    DrawingImage iconDrawing = Assert.IsType<DrawingImage>(
                        WpfTestSta.CurrentApplication.TryFindResource("FluenceIconBrandDrawingImage"));
                    DrawingImage lightLockup = Assert.IsType<DrawingImage>(
                        WpfTestSta.CurrentApplication.TryFindResource("FluenceLockupHorizontalLightDrawingImage"));
                    DrawingImage darkLockup = Assert.IsType<DrawingImage>(
                        WpfTestSta.CurrentApplication.TryFindResource("FluenceLockupHorizontalDarkDrawingImage"));
                    FrameworkElement source = Find<FrameworkElement>(page, "HeroBackdropSource");
                    FrameworkElement artwork = Find<FrameworkElement>(page, "HeroArtwork");
                    UniformGrid featured = Find<UniformGrid>(page, "FeaturedControlsGrid");
                    StackPanel lowerCatalog = Find<StackPanel>(page, "ControlsCatalogGrid");
                    TextBlock title = Find<TextBlock>(page, "HeroTitle");
                    TextBlock description = Find<TextBlock>(page, "HeroDescription");
                    TextBlock compatibility = Find<TextBlock>(page, "HeroCompatibility");

                    foreach (ApplicationTheme theme in new[] { ApplicationTheme.Light, ApplicationTheme.Dark, ApplicationTheme.HighContrast, ApplicationTheme.Light })
                    {
                        ApplicationThemeManager.Apply(theme, WindowBackdropType.None);
                        Settle(window);

                        Assert.Same(iconDrawing, mark.Source);
                        DrawingImage expectedLockup = theme is ApplicationTheme.Dark ? darkLockup : lightLockup;
                        Assert.Same(expectedLockup, banner.Source);
                        Rect lockupBounds = expectedLockup.Drawing.Bounds;
                        Assert.Equal(0, lockupBounds.X);
                        Assert.Equal(0, lockupBounds.Y);
                        Assert.Equal(653, lockupBounds.Height);
                        Assert.InRange(lockupBounds.Width, theme is ApplicationTheme.Dark ? 3544.90 : 3544.901, 3544.903);
                        Assert.Equal(2, Assert.IsType<DrawingGroup>(expectedLockup.Drawing).Children.OfType<ImageDrawing>().Count());
                        bool highContrast = theme is ApplicationTheme.HighContrast;
                        Assert.Equal(!highContrast, banner.IsVisible);
                        Assert.Equal(highContrast, textLockup.IsVisible);
                        Assert.Equal(!highContrast, artwork.IsVisible);
                        if (highContrast)
                        {
                            ImageBrush lockup = Assert.IsType<ImageBrush>(lockupMark.Fill);
                            Assert.Same(iconDrawing, lockup.ImageSource);
                            Assert.True(lockup.Viewbox.Height < 1);
                            Assert.True(lockupMark.IsVisible);
                            Assert.False(lockupMark.IsHitTestVisible);
                            Assert.True(title.IsVisible);
                        }
                        Color expected = Assert.IsType<SolidColorBrush>(
                            page.TryFindResource("TextFillColorPrimaryBrush"), exactMatch: false).Color;
                        foreach (TextBlock text in new[] { description, compatibility })
                        {
                            Assert.Equal(expected, Assert.IsType<SolidColorBrush>(text.Foreground, exactMatch: false).Color);
                        }
                        if (highContrast)
                        {
                            Assert.Equal(expected, Assert.IsType<SolidColorBrush>(title.Foreground, exactMatch: false).Color);
                        }

                        AssertHomeCardHoverStroke(page, Assert.IsType<Controls.Card>(featured.Children[0]),
                            "HomeFeaturedHoverStrokeBrush", "ControlStrokeColorSecondary", SystemColors.ControlTextColor);
                        foreach (Controls.Card card in GetRouteActions(lowerCatalog).OfType<Controls.Card>())
                        {
                            AssertOpaqueBackground(Assert.IsType<Border>(card.SurfaceBorder));
                        }
                        AcrylicMaterialRecipe recipe = Assert.IsType<AcrylicMaterialRecipe>(
                            page.TryFindResource("AcrylicInAppDefaultRecipe"));
                        for (int index = 0; index < featured.Children.Count; index++)
                        {
                            Controls.Card card = Assert.IsType<Controls.Card>(featured.Children[index]);
                            Border surface = Assert.IsType<Border>(card.SurfaceBorder);
                            if (index >= featured.Columns)
                            {
                                AssertOpaqueBackground(surface);
                                continue;
                            }

                            AcrylicMaterialController material = AssertTileSurface(card, source);
                            Assert.Same(recipe, GalleryAcrylicSurface.GetRecipe(surface));
                            if (theme is ApplicationTheme.HighContrast)
                            {
                                Assert.Equal(AcrylicFallbackReason.HighContrast, material.Reason);
                                Assert.True(material.IsUsingFallback);
                                Canvas rendered = Assert.IsType<Canvas>(material.OutputVisual);
                                SolidColorBrush fill = Assert.IsType<SolidColorBrush>(rendered.Background);
                                Assert.Equal(byte.MaxValue, fill.Color.A);
                            }
                            else
                            {
                                Assert.Contains(material.Reason, new[]
                                {
                                    AcrylicFallbackReason.None,
                                    AcrylicFallbackReason.UnsupportedGraphics,
                                    AcrylicFallbackReason.TransparencyOff,
                                    AcrylicFallbackReason.PowerSaving,
                                    AcrylicFallbackReason.HighContrast,
                                });
                            }
                        }
                    }
                }
                finally
                {
                    DemoTestHost.CloseWindow(window);
                }
            });
        }

        /// <summary>
        /// The home hero displays the brand artwork prominently and retains accessible labeling.
        /// </summary>
        [Fact]
        public Task GalleryHomePage_UsesProminentAccessibleBrandAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                MainWindow window = DemoTestHost.CreateShownMainWindow();
                try
                {
                    GalleryHomePage page = Assert.IsType<GalleryHomePage>(window.PageFrame.Content);
                    Image banner = Find<Image>(page, "HeroBanner");
                    DrawingImage bannerDrawing = Assert.IsType<DrawingImage>(banner.Source);
                    Assert.Same(WpfTestSta.CurrentApplication.TryFindResource("FluenceLockupHorizontalLightDrawingImage"), bannerDrawing);
                    Assert.Equal(new Rect(0, 0, 3544.902, 653), bannerDrawing.Drawing.Bounds);
                    Assert.Equal(2, Assert.IsType<DrawingGroup>(bannerDrawing.Drawing).Children.OfType<ImageDrawing>().Count());
                    Assert.Equal(Stretch.Uniform, banner.Stretch);
                    Assert.True(banner.IsVisible);
                    Assert.False(banner.IsHitTestVisible);
                    Assert.Equal("Fluence.WPF", AutomationProperties.GetName(banner), StringComparer.Ordinal);
#if NET10_0_OR_GREATER
                    Assert.Equal(AutomationHeadingLevel.Level1, AutomationProperties.GetHeadingLevel(banner));
#endif

                    Image brand = Find<Image>(page, "BrandHeroImage");
                    DrawingImage drawing = Assert.IsType<DrawingImage>(brand.Source);
                    Assert.InRange(drawing.Drawing.Bounds.Width, 1024, 1025);
                    Assert.Equal(1024, drawing.Drawing.Bounds.Height);
                    Assert.Equal(Stretch.Uniform, brand.Stretch);
                    Assert.True(brand.IsVisible);
                    Assert.False(brand.IsHitTestVisible);

                    FrameworkElement artworkLayer = Find<FrameworkElement>(page, "HeroArtwork");
                    Assert.True(artworkLayer.ClipToBounds);
                    Assert.NotEqual(0, Assert.IsType<RotateTransform>(brand.RenderTransform).Angle);
                    Rect artworkLayerBounds = new(artworkLayer.RenderSize);
                    Rect markBounds = brand.TransformToAncestor(artworkLayer).TransformBounds(new Rect(brand.RenderSize));
                    Assert.True(artworkLayerBounds.IntersectsWith(markBounds));
                    Assert.True(markBounds.Left < artworkLayerBounds.Left);
                    Assert.True(markBounds.Right > artworkLayerBounds.Right);
                    Assert.True(markBounds.Top < artworkLayerBounds.Top);
                    Assert.True(markBounds.Width > artworkLayerBounds.Width * 2);
                    LinearGradientBrush fade = Assert.IsType<LinearGradientBrush>(artworkLayer.OpacityMask);
                    Assert.Equal(BrushMappingMode.Absolute, fade.MappingMode);
                    Assert.InRange(fade.EndPoint.Y, artworkLayer.ActualHeight - 1, artworkLayer.ActualHeight + 1);
                    Assert.Equal(fade.StartPoint.X, fade.EndPoint.X);
                    Assert.True(fade.StartPoint.Y < fade.EndPoint.Y);
                    Assert.Contains(fade.GradientStops, static stop => stop.Offset is > 0.66 and < 0.68 && stop.Color.A is 255);
                    Assert.Contains(fade.GradientStops, static stop => stop.Offset > 0.999 && stop.Color.A is 0);

                    FrameworkElement textLockup = Find<FrameworkElement>(page, "HeroTextLockup");
                    TextBlock title = Find<TextBlock>(page, "HeroTitle");
                    TextBlock description = Find<TextBlock>(page, "HeroDescription");
                    TextBlock compatibility = Find<TextBlock>(page, "HeroCompatibility");
                    Assert.False(textLockup.IsVisible);
                    Assert.Equal("Fluence.WPF", title.Text, StringComparer.Ordinal);
                    Assert.True(description.IsVisible);
                    Assert.True(compatibility.IsVisible);
                    Assert.Equal("Fluent design controls and theming for WPF and PowerShell.", description.Text);
                    Assert.Equal("Built for and supported on .NET Framework 4.7.2 / .NET 10+ and PowerShell 5.1 / 7.6+", compatibility.Text);
                    UniformGrid featured = Find<UniformGrid>(page, "FeaturedControlsGrid");
                    Assert.True(featured.TranslatePoint(default, page).Y >= compatibility.TranslatePoint(default, page).Y + compatibility.ActualHeight);

                    Assert.Null(DemoTestHost.FindByName<FrameworkElement>(page, "HeroPreviewCard"));
                    AssertArtworkFollowsShellCorner(window);
                }
                finally
                {
                    DemoTestHost.CloseWindow(window);
                }
            });
        }

        /// <summary>
        /// Each home-page action navigates to the same control destination listed in the sidebar.
        /// </summary>
        [Fact]
        public Task HomeActions_NavigateToTheirControlPagesAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                MainWindow window = DemoTestHost.CreateShownMainWindow();
                try
                {
                    Controls.NavigationView navigation = Find<Controls.NavigationView>(window, "DemoNav");
                    Frame frame = Assert.IsType<Frame>(navigation.Content, exactMatch: false);
                    GalleryHomePage home = Assert.IsType<GalleryHomePage>(frame.Content);
                    Dictionary<string, DemoNavigationItem> destinations = DemoNavigationCatalog.Items
                        .Where(static item => !item.IsDefault)
                        .Concat([DemoNavigationCatalog.SettingsItem])
                        .ToDictionary(static item => item.Route, StringComparer.Ordinal);
                    System.Windows.Controls.Control[] actions = [.. GetRouteActions(home)];
                    Assert.Equal(destinations.Count, actions.Length);
                    Assert.Equal(actions.Length, actions.Select(static action => (string)action.Tag).Distinct(StringComparer.Ordinal).Count());
                    AssertDirectoryMatchesSidebar(home, navigation, destinations);

                    foreach (System.Windows.Controls.Control action in actions)
                    {
                        DemoNavigationItem destination = destinations[(string)action.Tag];
                        Assert.True(action.IsEnabled && action.Focusable && action.IsTabStop, destination.Title);
                        AutomationPeer peer = UIElementAutomationPeer.CreatePeerForElement(action);
                        Assert.Contains(destination.Title, peer.GetName(), StringComparison.OrdinalIgnoreCase);

                        Invoke(action);
                        Settle(window);
                        Assert.Equal(destination.PageType, frame.Content.GetType());
                        Assert.True(navigation.IsBackEnabled);
                        Assert.True(NavigationCommands.BrowseBack.CanExecute(parameter: null, frame));
                        NavigationCommands.BrowseBack.Execute(parameter: null, frame);
                        Settle(window);
                        Assert.Same(home, frame.Content);
                        Assert.False(navigation.IsBackEnabled);
                    }
                }
                finally
                {
                    DemoTestHost.CloseWindow(window);
                }
            });
        }

        /// <summary>
        /// The home page changes its column count as the window resizes without introducing horizontal overflow.
        /// </summary>
        [Fact]
        public Task HomeLayout_ReflowsWithoutHorizontalOverflowAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                GalleryHomePage page = new();
                Window window = DemoTestHost.CreateHostWindow(page);
                try
                {
                    FrameworkElement source = Find<FrameworkElement>(page, "HeroBackdropSource");
                    FrameworkElement artwork = Find<FrameworkElement>(page, "HeroArtwork");
                    Image banner = Find<Image>(page, "HeroBanner");
                    TextBlock description = Find<TextBlock>(page, "HeroDescription");
                    TextBlock compatibility = Find<TextBlock>(page, "HeroCompatibility");
                    UniformGrid featured = Find<UniformGrid>(page, "FeaturedControlsGrid");
                    StackPanel catalog = Find<StackPanel>(page, "ControlsCatalogGrid");
                    TextBlock catalogHeading = Find<TextBlock>(page, "ControlsCatalogHeading");
                    Controls.SmoothScrollViewer scroll = Assert.Single(DemoTestHost.FindVisualChildren<Controls.SmoothScrollViewer>(page));
                    window.Height = 700;
                    (double Width, int Columns)[] sizes = [(1100, 4), (640, 2), (410, 1), (1100, 4)];
                    foreach ((double width, int columns) in sizes)
                    {
                        window.Width = width;
                        Settle(window);
                        Assert.Equal(columns, featured.Columns);
                        Assert.InRange(source.ActualWidth, scroll.ViewportWidth - 1, scroll.ViewportWidth + 1);
                        Assert.Empty(DemoTestHost.FindVisualChildren<Controls.AcrylicElement>(page));
                        Controls.Card firstCard = Assert.IsType<Controls.Card>(featured.Children[0]);
                        Assert.True(catalogHeading.TranslatePoint(default, source).Y + catalogHeading.ActualHeight
                            <= featured.TranslatePoint(default, source).Y + 1);
                        Assert.True(catalog.TranslatePoint(default, source).Y >= featured.TranslatePoint(default, source).Y + featured.ActualHeight - 1);
                        double groupTop = firstCard.TranslatePoint(default, source).Y;
                        Assert.InRange(artwork.ActualHeight, groupTop + 1, featured.TranslatePoint(default, source).Y + featured.ActualHeight);
                        for (int index = 0; index < featured.Children.Count; index++)
                        {
                            Controls.Card card = Assert.IsType<Controls.Card>(featured.Children[index]);
                            if (index < columns)
                            {
                                _ = AssertTileSurface(card, source);
                            }
                            else
                            {
                                AssertOpaqueBackground(Assert.IsType<Border>(card.SurfaceBorder));
                            }
                        }

                        AssertDirectoryLayout(featured, columns);
                        foreach (StackPanel group in catalog.Children)
                        {
                            UniformGrid tiles = Assert.Single(group.Children.OfType<UniformGrid>());
                            Assert.Equal(columns, tiles.Columns);
                            AssertDirectoryLayout(tiles, columns);
                        }
                        Assert.True(scroll.ExtentWidth <= scroll.ViewportWidth + 1,
                            "The home page must fit the viewport without horizontal clipping.");
                        Assert.Equal(TextWrapping.Wrap, description.TextWrapping);
                        Assert.Equal(TextWrapping.Wrap, compatibility.TextWrapping);
                        double cardLeft = firstCard.TranslatePoint(default, source).X;
                        Point bannerOrigin = banner.TranslatePoint(default, source);
                        Point subtitleOrigin = description.TranslatePoint(default, source);
                        Point runtimeOrigin = compatibility.TranslatePoint(default, source);

                        Assert.True(banner.IsVisible);
                        Assert.True(banner.ActualWidth > 0);
                        double expectedBannerHeight = columns is 1 ? 56 : 88;
                        Assert.InRange(banner.ActualHeight, expectedBannerHeight - 0.5, expectedBannerHeight + 0.5);
                        Assert.Equal(18, description.FontSize);
                        Assert.Equal(14, compatibility.FontSize);
                        Assert.InRange(bannerOrigin.X - cardLeft, -1, 1);
                        Assert.InRange(subtitleOrigin.X - bannerOrigin.X, -1, 1);
                        Assert.InRange(runtimeOrigin.X - bannerOrigin.X, -1, 1);
                        Assert.True(subtitleOrigin.Y >= bannerOrigin.Y + banner.ActualHeight - 1);
                        Assert.True(runtimeOrigin.Y >= subtitleOrigin.Y + description.ActualHeight - 1);

                        foreach (FrameworkElement element in new FrameworkElement[] { banner, description, compatibility })
                        {
                            Point origin = element.TranslatePoint(default, source);
                            Assert.InRange(origin.X, 0, source.ActualWidth);
                            Assert.True(origin.X + element.ActualWidth <= source.ActualWidth + 1);
                        }

                        if (columns is 1)
                        {
                            Assert.True(compatibility.ActualHeight > compatibility.LineHeight,
                                "The compatibility text must wrap at the narrow width.");
                        }

                        AssertKeyboardOrder(page, catalog, firstCard);
                        scroll.ScrollToTop();
                        Settle(window);
                    }
                }
                finally
                {
                    DemoTestHost.CloseWindow(window);
                }
            });
        }

        private static void AssertDirectoryMatchesSidebar(GalleryHomePage home, Controls.NavigationView navigation,
            IReadOnlyDictionary<string, DemoNavigationItem> destinations)
        {
            List<(bool Heading, string Title)> sidebar = [];
            foreach (object item in navigation.Items)
            {
                if (item is Controls.NavigationViewItemHeader header)
                {
                    sidebar.Add((true, Assert.IsType<string>(header.Content)));
                }
                else
                {
                    Controls.NavigationViewItem entry = Assert.IsType<Controls.NavigationViewItem>(item);
                    if (sidebar.Count > 0)
                    {
                        sidebar.Add((false, Assert.IsType<string>(entry.Content)));
                    }
                    else
                    {
                        Assert.Equal("Home", entry.Content as string, StringComparer.Ordinal);
                    }
                }
            }

            List<(bool Heading, string Title)> directory = [];
            UniformGrid firstGroup = Find<UniformGrid>(home, "FeaturedControlsGrid");
            StackPanel otherGroups = Find<StackPanel>(home, "ControlsCatalogGrid");
            TextBlock firstDescription = Find<TextBlock>(home, "ControlsCatalogDescription");
            Assert.Equal(DemoNavigationCatalog.Families[0].Description, firstDescription.Text, StringComparer.Ordinal);
            Assert.Equal(0d, Find<TextBlock>(home, "ControlsCatalogHeading").Margin.Bottom);
            AddFamily(Find<TextBlock>(home, "ControlsCatalogHeading"), firstGroup);
            foreach (StackPanel group in otherGroups.Children)
            {
                TextBlock heading = DemoTestHost.FindVisualChildren<TextBlock>(group).First();
                AddFamily(heading, group);
            }

            string[] families =
            [
                "Design", "Input and editing", "Commands and feedback", "Collections and data",
                "Navigation", "Layout and settings",
            ];
            Assert.Equal(families, directory.Where(static entry => entry.Heading).Select(static entry => entry.Title), StringComparer.Ordinal);
            Assert.Equal(sidebar, directory);

            void AddFamily(TextBlock heading, FrameworkElement group)
            {
                Assert.True(heading.IsVisible);
#if NET10_0_OR_GREATER
                Assert.Equal(AutomationHeadingLevel.Level2, AutomationProperties.GetHeadingLevel(heading));
#endif
                Assert.Equal(heading.Text, UIElementAutomationPeer.CreatePeerForElement(heading).GetName(), StringComparer.Ordinal);
                directory.Add((true, heading.Text));
                foreach (System.Windows.Controls.Control action in GetRouteActions(group))
                {
                    string title = destinations[(string)action.Tag].Title;
                    if (action is Controls.Card card)
                    {
                        Assert.Equal(title, Assert.IsType<TextBlock>(card.Header).Text, StringComparer.Ordinal);
                    }
                    directory.Add((false, title));
                }
            }
        }

        private static void AssertDirectoryLayout(UniformGrid catalog, int columns)
        {
            Assert.NotEmpty(catalog.Children);
            for (int index = 0; index < catalog.Children.Count; index++)
            {
                FrameworkElement group = Assert.IsType<FrameworkElement>(catalog.Children[index], exactMatch: false);
                Controls.Card card = Assert.IsType<Controls.Card>(group);
                string title = (string)card.Tag;

                Rect bounds = group.TransformToAncestor(catalog).TransformBounds(new Rect(group.RenderSize));
                Assert.True(bounds.Width > 0 && bounds.Height > 0, title);
                Assert.InRange(bounds.Left, -1d, catalog.ActualWidth);
                Assert.True(bounds.Right <= catalog.ActualWidth + 1, title);
                if (index % columns > 0)
                {
                    FrameworkElement previous = (FrameworkElement)catalog.Children[index - 1];
                    Point origin = previous.TranslatePoint(default, catalog);
                    Assert.InRange(bounds.Top - origin.Y, -1d, 1d);
                    Assert.True(bounds.Left >= origin.X + previous.ActualWidth - 1, title);
                }
                else if (index >= columns)
                {
                    FrameworkElement above = (FrameworkElement)catalog.Children[index - columns];
                    Point origin = above.TranslatePoint(default, catalog);
                    Assert.True(bounds.Top >= origin.Y + above.ActualHeight - 1, title);
                }

                Assert.True(card.ActualWidth > 0 && card.ActualHeight > 0, title);
                Image image = Assert.IsType<Image>(card.Icon);
                Assert.NotNull(image.Source);
                Assert.True(image.ActualWidth > 0 && image.ActualHeight > 0, title);
            }
        }

        private static void AssertKeyboardOrder(GalleryHomePage page, StackPanel catalog, Controls.Card firstCard)
        {
            System.Windows.Controls.Control settings = Assert.Single(GetRouteActions(page),
                static action => string.Equals(action.Tag as string, "settings", StringComparison.Ordinal));
            Assert.False(catalog.IsAncestorOf(settings));
            Assert.True(settings.TranslatePoint(default, page).Y >= catalog.TranslatePoint(default, page).Y + catalog.ActualHeight - 1);
            Assert.True(firstCard.Focus());
            System.Windows.Controls.Control[] actions = [.. GetRouteActions(page)];
            Assert.Same(firstCard, actions[0]);
            Assert.Same(settings, actions[^1]);
            for (int index = 1; index < actions.Length; index++)
            {
                Assert.True(actions[index - 1].MoveFocus(new TraversalRequest(FocusNavigationDirection.Next)), (string)actions[index].Tag);
                Assert.Same(actions[index], Keyboard.FocusedElement);
            }
        }

        private static IEnumerable<System.Windows.Controls.Control> GetRouteActions(DependencyObject root)
        {
            return DemoTestHost.FindVisualChildren<System.Windows.Controls.Control>(root)
                .Where(static item => item.Tag is string && item is Controls.Card or ButtonBase);
        }

        private static void AssertArtworkFollowsShellCorner(MainWindow window)
        {
            window.MinHeight = 0;
            window.Height = 500;
            Controls.NavigationView navigation = Find<Controls.NavigationView>(window, "DemoNav");
            GalleryHomePage page = Assert.IsType<GalleryHomePage>(window.PageFrame.Content);
            FrameworkElement artwork = Find<FrameworkElement>(page, "HeroArtwork");
            Controls.SmoothScrollViewer scroll = Find<Controls.SmoothScrollViewer>(page, "HomeScroll");
            TranslateTransform pageRefresh = new();
            page.RenderTransform = pageRefresh;

            (NavigationViewPaneDisplayMode Mode, FlowDirection ShellDirection)[] scenarios =
            [
                (NavigationViewPaneDisplayMode.Left, FlowDirection.LeftToRight),
                (NavigationViewPaneDisplayMode.LeftCompact, FlowDirection.LeftToRight),
                (NavigationViewPaneDisplayMode.LeftCompact, FlowDirection.RightToLeft),
            ];
            page.FlowDirection = FlowDirection.LeftToRight;
            foreach ((NavigationViewPaneDisplayMode mode, FlowDirection shellDirection) in scenarios)
            {
                navigation.FlowDirection = shellDirection;
                window.SetDemoNavigationPaneDisplayMode(mode);
                scroll.ScrollToTop();
                Settle(window);

                ContentPresenter presenter = Assert.IsType<ContentPresenter>(navigation.Template.FindName(Controls.NavigationView.PART_ContentPresenter, navigation));
                Border contentBorder = Assert.IsType<Border>(VisualTreeHelper.GetParent(presenter));
                double radius = contentBorder.CornerRadius.TopLeft;
                Assert.True(radius > 0);
                if (shellDirection is FlowDirection.LeftToRight)
                {
                    FrameworkElement source = Find<FrameworkElement>(page, "HeroBackdropSource");
                    UniformGrid featured = Find<UniformGrid>(page, "FeaturedControlsGrid");
                    _ = AssertTileSurface(Assert.IsType<Controls.Card>(featured.Children[0]), source);
                }
                else
                {
                    Assert.True(contentBorder.TranslatePoint(default, artwork).X > contentBorder.TranslatePoint(new Point(contentBorder.ActualWidth, 0), artwork).X);
                }

                foreach (double offset in new[] { 0d, 24d })
                {
                    pageRefresh.Y = offset;
                    scroll.ScrollToVerticalOffset(offset);
                    Settle(window);
                    Assert.Equal(offset, scroll.VerticalOffset);

                    // The transition can finish without running layout again.
                    pageRefresh.Y = 0;
                    Geometry clip = Assert.IsType<Geometry>(VisualTreeHelper.GetClip(artwork), exactMatch: false);
                    Assert.False(clip.FillContains(contentBorder.TranslatePoint(new Point(0.5, 0.5), artwork)));
                    Assert.True(clip.FillContains(contentBorder.TranslatePoint(new Point(radius + 1, 0.5), artwork)));
                    Assert.True(clip.FillContains(contentBorder.TranslatePoint(new Point(contentBorder.ActualWidth - 1, 0.5), artwork)));
                }
            }

            window.SetDemoNavigationPaneDisplayMode(NavigationViewPaneDisplayMode.Top);
            Settle(window);
            Assert.Null(artwork.Clip);
        }

        private static void AssertHomeCardHoverStroke(GalleryHomePage page, Controls.Card card,
            string hoverResourceKey, string normalColorKey, Color highContrastColor)
        {
            Border surface = Assert.IsType<Border>(card.SurfaceBorder);
            Brush restStroke = Assert.IsType<Brush>(page.TryFindResource("CardStrokeColorDefaultBrush"), exactMatch: false);
            SolidColorBrush hoverStroke = Assert.IsType<SolidColorBrush>(page.TryFindResource(hoverResourceKey));
            Color expectedColor = ApplicationThemeManager.ResolvedTheme is ApplicationTheme.HighContrast
                ? highContrastColor
                : Assert.IsType<Color>(page.TryFindResource(normalColorKey));
            Assert.Equal(expectedColor, hoverStroke.Color);
            SetHoverStateForTest(card, value: false);
            Assert.Equal(restStroke, surface.BorderBrush);
            Assert.Equal(new Thickness(1), surface.BorderThickness);
            Assert.Equal(card.CornerRadius, surface.CornerRadius);

            try
            {
                SetHoverStateForTest(card, value: true);
                Assert.Equal(hoverStroke, surface.BorderBrush);
                Assert.Equal(new Thickness(1), surface.BorderThickness);
                Assert.Equal(card.CornerRadius, surface.CornerRadius);
            }
            finally
            {
                SetHoverStateForTest(card, value: false);
            }

            Assert.Equal(restStroke, surface.BorderBrush);
        }

        private static AcrylicMaterialController AssertTileSurface(Controls.Card card, FrameworkElement source)
        {
            Border surface = Assert.IsType<Border>(card.SurfaceBorder);
            AcrylicMaterialController material = Assert.IsType<AcrylicMaterialController>(GalleryAcrylicSurface.GetController(surface));
            Assert.Same(material.Output, surface.Background);
            Assert.Same(material.OutputVisual, material.Output.Visual);
            Assert.Same(source, material.CurrentSource);
            Assert.Equal(card.CornerRadius, surface.CornerRadius);
            Assert.Null(surface.OpacityMask);
            Assert.Equal(AcrylicFallbackReason.None, AcrylicSourceMap.Evaluate(
                surface, source, surface.RenderSize, AcrylicMaterialRenderer.BlurRadiusDip).Reason);
            return material;
        }

        private static void AssertOpaqueBackground(Border border)
        {
            Assert.Null(GalleryAcrylicSurface.GetController(border));
            SolidColorBrush brush = Assert.IsType<SolidColorBrush>(border.Background, exactMatch: false);
            Assert.Equal(byte.MaxValue, brush.Color.A);
            Assert.Equal(1d, brush.Opacity);
        }

        private static T Find<T>(DependencyObject root, string name)
            where T : FrameworkElement
        {
            return Assert.IsType<T>(DemoTestHost.FindByName<T>(root, name), exactMatch: false);
        }

        private static void Invoke(UIElement element)
        {
            AutomationPeer peer = UIElementAutomationPeer.CreatePeerForElement(element);
            IInvokeProvider provider = Assert.IsType<IInvokeProvider>(peer.GetPattern(PatternInterface.Invoke), exactMatch: false);
            provider.Invoke();
            WpfTestSta.DrainDispatcher(element.Dispatcher);
        }

        private static void Settle(Window window)
        {
            WpfTestSta.DrainDispatcher(window.Dispatcher);
            window.UpdateLayout();
            WpfTestSta.DrainDispatcher(window.Dispatcher);
        }
    }
}
