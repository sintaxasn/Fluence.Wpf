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
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Fluence.Wpf.Controls;
using Fluence.Wpf.Demo.Helpers;

namespace Fluence.Wpf.Demo.Pages
{
    internal sealed partial class GalleryHomePage : Page
    {
        // The rounded cards in the brand vector meet at this normalized coordinate.
        private static readonly Point BrandFanCenter = new(0.50, 0.713);
        private Size _artworkSize;
        private int _materialColumnCount;

        public GalleryHomePage()
        {
            InitializeComponent();
            PopulateTaskDirectory();
#if NET10_0_OR_GREATER
            AutomationProperties.SetHeadingLevel(HeroBanner, AutomationHeadingLevel.Level1);
            AutomationProperties.SetHeadingLevel(HeroTitle, AutomationHeadingLevel.Level1);
            AutomationProperties.SetHeadingLevel(ControlsCatalogHeading, AutomationHeadingLevel.Level2);
            AutomationProperties.SetHeadingLevel(GalleryPreferencesHeading, AutomationHeadingLevel.Level2);
#endif
            Loaded += GalleryHomePage_Loaded;
            Unloaded += GalleryHomePage_Unloaded;
        }

        private void GalleryHomePage_Loaded(object sender, RoutedEventArgs e)
        {
            ApplicationThemeManager.Changed += ApplicationThemeManager_Changed;
            UpdateBrandVisibility();
        }

        private void GalleryHomePage_Unloaded(object sender, RoutedEventArgs e)
        {
            ApplicationThemeManager.Changed -= ApplicationThemeManager_Changed;
        }

        private void ApplicationThemeManager_Changed(object? sender, ThemeChangedEventArgs e)
        {
            UpdateBrandVisibility();
        }

        private void UpdateBrandVisibility()
        {
            bool highContrast = ApplicationThemeManager.ResolvedTheme is ApplicationTheme.HighContrast;
            bool dark = ApplicationThemeManager.ResolvedTheme is ApplicationTheme.Dark;
            HeroArtwork.Visibility = highContrast ? Visibility.Collapsed : Visibility.Visible;
            HeroBanner.Visibility = highContrast ? Visibility.Collapsed : Visibility.Visible;
            HeroTextLockup.Visibility = highContrast ? Visibility.Visible : Visibility.Collapsed;
            HeroBanner.Source = (ImageSource)FindResource(dark
                ? "FluenceLockupHorizontalDarkDrawingImage"
                : "FluenceLockupHorizontalLightDrawingImage");
        }

        private void PageContent_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            FeaturedControlsGrid.Columns = e.NewSize.Width >= 720 ? 4 : e.NewSize.Width >= 400 ? 2 : 1;
            foreach (UniformGrid grid in ControlsCatalogGrid.Children.OfType<System.Windows.Controls.StackPanel>()
                .SelectMany(static group => group.Children.OfType<UniformGrid>()))
            {
                grid.Columns = FeaturedControlsGrid.Columns;
            }

            if (_materialColumnCount != FeaturedControlsGrid.Columns)
            {
                _materialColumnCount = FeaturedControlsGrid.Columns;
                UpdateFeaturedMaterials();
            }
        }

        private void PopulateTaskDirectory()
        {
            GalleryControlFamily firstGroup = DemoNavigationCatalog.Families[0].Family;
            foreach ((GalleryControlFamily group, string title, string description) in DemoNavigationCatalog.Families)
            {
                UniformGrid tiles = group.Equals(firstGroup) ? FeaturedControlsGrid : new UniformGrid
                {
                    Columns = FeaturedControlsGrid.Columns,
                    Margin = (Thickness)FindResource("HomeCatalogGridMargin"),
                };
                foreach (DemoNavigationItem item in DemoNavigationCatalog.Items.Where(item => item.Family == group))
                {
                    System.Windows.Controls.Image artwork = new()
                    {
                        Source = new BitmapImage(new Uri($"pack://application:,,,/Fluence.Wpf.Demo;component/Resources/ControlImages/{item.ImageAsset}", UriKind.Absolute)),
                        Stretch = Stretch.Uniform,
                        Style = (Style)FindResource("HomeTileImageStyle"),
                        CacheMode = new BitmapCache { EnableClearType = false },
                    };
                    RenderOptions.SetBitmapScalingMode(artwork, BitmapScalingMode.HighQuality);
                    Card card = new()
                    {
                        Header = new System.Windows.Controls.TextBlock { Text = item.Title, Style = (Style)FindResource("BodyStrongTextBlockStyle") },
                        Icon = artwork,
                        Content = new System.Windows.Controls.TextBlock
                        {
                            Text = item.Examples,
                            TextWrapping = TextWrapping.Wrap,
                            Style = (Style)FindResource("CaptionTextBlockStyle"),
                        },
                        Tag = item.Route,
                        Style = (Style)FindResource("HomeFeaturedCardStyle"),
                    };
                    AutomationProperties.SetName(card, item.Title);
                    AutomationProperties.SetHelpText(card, item.Examples);
                    card.Click += Card_Click;
                    _ = tiles.Children.Add(card);
                }

                if (group.Equals(firstGroup))
                {
                    ControlsCatalogHeading.Text = title;
                    ControlsCatalogDescription.Text = description;
                    continue;
                }

                System.Windows.Controls.StackPanel content = new() { Style = (Style)FindResource("HomeFamilyGroupStyle") };
                System.Windows.Controls.TextBlock heading = new()
                {
                    Text = title,
                    Style = (Style)FindResource("SubtitleTextBlockStyle"),
                };
#if NET10_0_OR_GREATER
                AutomationProperties.SetHeadingLevel(heading, AutomationHeadingLevel.Level2);
#endif
                _ = content.Children.Add(heading);
                System.Windows.Controls.TextBlock hint = new()
                {
                    Text = description,
                    TextWrapping = TextWrapping.Wrap,
                    Style = (Style)FindResource("HomeTaskGroupDescriptionStyle"),
                };
                _ = content.Children.Add(hint);

                _ = content.Children.Add(tiles);
                _ = ControlsCatalogGrid.Children.Add(content);
            }
        }

        private void UpdateArtwork(double rowTop, double rowHeight)
        {
            // Fade behind the bottom of the featured family, leaving the other families clear.
            double artworkHeight = rowTop + (rowHeight * 0.82);
            HeroBackdropSource.Height = rowTop + rowHeight;

            Size artworkSize = new(HeroBackdropCanvas.ActualWidth, artworkHeight);
            if (_artworkSize == artworkSize)
            {
                return;
            }

            _artworkSize = artworkSize;
            HeroArtwork.Height = artworkHeight;
            HeroVerticalFade.EndPoint = new Point(0, artworkHeight);

            double imageSize = Math.Max(artworkSize.Width * 2.35, artworkHeight * 4.5);
            BrandHeroImage.Width = imageSize;
            BrandHeroImage.Height = imageSize;
            BrandHeroImage.RenderTransformOrigin = BrandFanCenter;
            Canvas.SetLeft(BrandHeroImage, (artworkSize.Width * 0.56) - (imageSize * BrandFanCenter.X));
            Canvas.SetTop(BrandHeroImage, (artworkHeight * 0.90) - (imageSize * BrandFanCenter.Y));
        }

        private void FeaturedControlsGrid_LayoutUpdated(object? sender, EventArgs e)
        {
            if (!IsLoaded || !FeaturedControlsGrid.IsArrangeValid
                || FeaturedControlsGrid.Children.Count is 0
                || FeaturedControlsGrid.ActualHeight <= 0)
            {
                return;
            }

            double rowTop = FeaturedControlsGrid.TranslatePoint(default, HeroBackdropCanvas).Y;
            UpdateArtwork(rowTop, FeaturedControlsGrid.ActualHeight);
            UpdateArtworkClip();

            UpdateFeaturedMaterials();
        }

        private void UpdateFeaturedMaterials()
        {
            // Only the first visible row samples the hero. Tall or narrow layouts do not
            // create an unbounded collection of live acrylic surfaces.
            for (int index = 0; index < FeaturedControlsGrid.Children.Count; index++)
            {
                Card card = (Card)FeaturedControlsGrid.Children[index];
                if (card.SurfaceBorder is System.Windows.Controls.Border surface)
                {
                    if (index < FeaturedControlsGrid.Columns)
                    {
                        _ = GalleryAcrylicSurface.Set(surface, System.Windows.Controls.Border.BackgroundProperty,
                            HeroBackdropSource, "AcrylicInAppDefaultRecipe");
                    }
                    else if (GalleryAcrylicSurface.GetController(surface) is not null)
                    {
                        GalleryAcrylicSurface.Clear(surface);
                    }
                }
            }
        }

        private void UpdateArtworkClip()
        {
            if (Window.GetWindow(this) is MainWindow host
                && host.DemoNav.Template?.FindName(NavigationView.PART_ContentPresenter, host.DemoNav) is ContentPresenter presenter
                && VisualTreeHelper.GetParent(presenter) is System.Windows.Controls.Border { CornerRadius.TopLeft: > 0 } contentBorder
                && contentBorder.IsAncestorOf(HeroArtwork))
            {
                GeneralTransform toArtwork = contentBorder.TransformToDescendant(HeroArtwork);
                Rect viewport = toArtwork.TransformBounds(new Rect(contentBorder.RenderSize));
                if (RenderTransform is TranslateTransform pageRefresh)
                {
                    // The incoming page starts below its settled corner. The clock does
                    // not run layout, so build the clip for the position it will return to.
                    viewport.Offset(0, pageRefresh.Y);
                }

                if (viewport.Width > 0 && viewport.Height > 0 && viewport.Top < HeroArtwork.ActualHeight)
                {
                    double radiusX = Math.Min(contentBorder.CornerRadius.TopLeft, viewport.Width);
                    double radiusY = Math.Min(contentBorder.CornerRadius.TopLeft, viewport.Height);
                    bool mirrored = toArtwork.Transform(default).X > viewport.Left;
                    Rect bounds = new(viewport.Left - (mirrored ? radiusX : 0), viewport.Top,
                        viewport.Width + radiusX, viewport.Height + radiusY);

                    // Extend the other rounded corners past the shell's rectangular layout clip.
                    // Clip only the artwork, so its parent can still be sampled for the live acrylic cards.
                    if (HeroArtwork.Clip is not RectangleGeometry current || current.Rect != bounds
                        || !current.RadiusX.Equals(radiusX) || !current.RadiusY.Equals(radiusY))
                    {
                        RectangleGeometry clip = new(bounds, radiusX, radiusY);
                        clip.Freeze();
                        HeroArtwork.Clip = clip;
                    }

                    return;
                }
            }

            if (HeroArtwork.Clip is not null)
            {
                HeroArtwork.Clip = null;
            }
        }

        private void Card_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not FrameworkElement element
                || element.Tag is not string tag
                || string.IsNullOrWhiteSpace(tag))
            {
                return;
            }

            if (Window.GetWindow(this) is MainWindow host)
            {
                host.NavigateTo(tag);
            }
        }
    }
}
