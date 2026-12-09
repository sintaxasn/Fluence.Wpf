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
 * ARISING IN ANY WAY OUT OF THE USE OF THIS SOFTWARE, EVEN IF ADVISED OF THE
 * POSSIBILITY OF SUCH DAMAGE.
 */

using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Xml.Linq;
using Fluence.Wpf.Demo;
using Fluence.Wpf.Demo.Pages;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Gallery.Pages
{
    /// <summary>
    /// Tests the live acrylic gallery samples and their fallback behavior.
    /// </summary>
    public sealed class GalleryAcrylicPageTests : IAsyncLifetime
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
        /// The gallery catalog registers the Acrylic page with backdrop search terms.
        /// </summary>
        [Fact]
        public void DemoNavigationCatalog_RegistersAcrylicRoute()
        {
            DemoNavigationItem item = Assert.Single(DemoNavigationCatalog.Items, static entry => string.Equals(entry.Route, "acrylic", System.StringComparison.Ordinal));
            Assert.Equal("Acrylic", item.Title);
            Assert.Equal(typeof(GalleryAcrylicPage), item.PageType);
            Assert.Contains("backdrop", item.Keywords, System.StringComparison.Ordinal);
            Assert.False(string.IsNullOrWhiteSpace(item.Glyph));
        }

        /// <summary>
        /// The Acrylic page presents three material examples with source and links to the material documentation.
        /// </summary>
        [Fact]
        public Task GalleryAcrylicPage_ShowsThreeMaterialSamplesAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                GalleryAcrylicPage page = new();
                Window window = DemoTestHost.CreateHostWindow(page);
                try
                {
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    GalleryPageHeader header = Assert.Single(DemoTestHost.FindVisualChildren<GalleryPageHeader>(page));
                    Assert.Equal("acrylic-materials", header.DocsAnchor);
                    List<DemoSampleControl> samples = [.. DemoTestHost.FindVisualChildren<DemoSampleControl>(page)];
                    Assert.Equal(3, samples.Count);
                    Assert.All(samples, static sample =>
                    {
                        Assert.False(string.IsNullOrWhiteSpace(sample.XamlSource));
                        Assert.False(string.IsNullOrWhiteSpace(sample.CSharpSource));
                    });
                    Assert.Contains("AcrylicInAppDefaultRecipe", samples[0].XamlSource, System.StringComparison.Ordinal);

                    Grid source = Assert.IsType<Grid>(page.FindName("BackdropSource"));
                    Rectangle sourceRectangle = Assert.IsType<Rectangle>(source.Children[0]);
                    Ellipse sourceEllipse = Assert.IsType<Ellipse>(source.Children[1]);
                    Rectangle sourceLastRectangle = Assert.IsType<Rectangle>(source.Children[2]);
                    Assert.Equal(Colors.Aqua, Assert.IsType<SolidColorBrush>(sourceRectangle.Fill).Color);
                    Assert.Equal(Colors.Magenta, Assert.IsType<SolidColorBrush>(sourceEllipse.Fill).Color);
                    Assert.Equal(152.0, sourceEllipse.Width);
                    Assert.Equal(Colors.Yellow, Assert.IsType<SolidColorBrush>(sourceLastRectangle.Fill).Color);
                    Border defaultBorder = Assert.IsType<Border>(page.FindName("DefaultAcrylicBorder"));
                    Assert.Same(source.Parent, defaultBorder.Parent);
                    Controls.AcrylicElement defaultHost = Assert.IsType<Controls.AcrylicElement>(page.FindName("DefaultAcrylicHost"));
                    Assert.Same(defaultHost, defaultBorder.Child);
                    Assert.Same(source, defaultHost.BackdropSource);
                    ApplicationThemeManager.Apply(ApplicationTheme.Light);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    AcrylicMaterialRecipe lightRecipe = Assert.IsType<AcrylicMaterialRecipe>(defaultHost.Recipe);
                    ApplicationThemeManager.Apply(ApplicationTheme.Dark);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    AcrylicMaterialRecipe darkRecipe = Assert.IsType<AcrylicMaterialRecipe>(defaultHost.Recipe);
                    Assert.NotEqual(lightRecipe.TintColor, darkRecipe.TintColor);

                    Controls.AcrylicElement tint = Assert.IsType<Controls.AcrylicElement>(page.FindName("DynamicAcrylicHost"));
                    Controls.AcrylicElement luminosity = Assert.IsType<Controls.AcrylicElement>(page.FindName("LuminosityAcrylicHost"));
                    Assert.Same(page.FindName("TintBackdropSource"), tint.BackdropSource);
                    Assert.Same(page.FindName("LuminosityBackdropSource"), luminosity.BackdropSource);
                    Assert.Same(tint.Parent, tint.BackdropSource!.Parent);
                    Assert.Same(luminosity.Parent, luminosity.BackdropSource!.Parent);

                    ApplicationThemeManager.Apply(ApplicationTheme.HighContrast);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Equal(Helpers.AcrylicFallbackReason.HighContrast, defaultHost.FallbackReason);
                }
                finally
                {
                    DemoTestHost.CloseWindow(window);
                    _ = TestApp.EnsureDemoTheme();
                }
            });
        }

        /// <summary>
        /// Changing tint, fallback and luminosity options updates the acrylic recipes shown by the samples.
        /// </summary>
        [Fact]
        public Task GalleryAcrylicPage_OptionsUpdateTheSampleRecipesAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                GalleryAcrylicPage page = new();
                Window window = DemoTestHost.CreateHostWindow(page);
                try
                {
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Controls.AcrylicElement tint = Assert.IsType<Controls.AcrylicElement>(page.FindName("DynamicAcrylicHost"));
                    Controls.Slider tintOpacity = Assert.IsType<Controls.Slider>(page.FindName("CustomTintOpacity"));
                    Controls.ComboBox tintChoice = Assert.IsType<Controls.ComboBox>(page.FindName("TintChoice"));
                    Controls.ComboBox fallbackChoice = Assert.IsType<Controls.ComboBox>(page.FindName("FallbackChoice"));
                    Controls.CheckBox forceFallback = Assert.IsType<Controls.CheckBox>(page.FindName("FallbackCheckBox"));
                    Assert.Equal(200.0, tintOpacity.Width);
                    Assert.Equal(0.001, tintOpacity.SmallChange);
                    Assert.Equal(0.001, tintOpacity.TickFrequency);
                    Assert.True(tintOpacity.IsSnapToTickEnabled);
                    ComboBoxItem red = Assert.IsType<ComboBoxItem>(tintChoice.Items[1]);
                    Controls.StackPanel redContent = Assert.IsType<Controls.StackPanel>(red.Content);
                    Rectangle redSwatch = Assert.IsType<Rectangle>(redContent.Children[0]);
                    Assert.Equal(20.0, redSwatch.Width);
                    Assert.Equal(20.0, redSwatch.Height);
                    Assert.Equal(Colors.Red, Assert.IsType<SolidColorBrush>(redSwatch.Fill).Color);

                    tintOpacity.Value = 0.4;
                    tintChoice.SelectedIndex = 1;
                    fallbackChoice.SelectedIndex = 1;
                    forceFallback.IsChecked = true;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    AcrylicMaterialRecipe recipe = Assert.IsType<AcrylicMaterialRecipe>(tint.Recipe);
                    Assert.Equal(Colors.Red, recipe.TintColor);
                    Assert.Equal(Colors.Yellow, recipe.FallbackColor);
                    Assert.Equal(0.4, recipe.TintOpacity);
                    Assert.Equal(Helpers.AcrylicFallbackReason.Always, tint.FallbackReason);
                    Assert.Same(red, tintChoice.SelectedItem);
                    Assert.Equal("Red", Assert.IsType<TextBlock>(redContent.Children[1]).Text);

                    DemoSampleControl sample = Assert.IsType<DemoSampleControl>(page.FindName("CustomSample"));
                    Border rail = Assert.IsType<Border>(sample.FindName("RightRailBorder"));
                    Grid preview = Assert.IsType<Grid>(sample.DemoContent);
                    window.Width = 650;
                    window.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Equal(1, Grid.GetRow(rail));
                    Point previewTop = preview.TranslatePoint(new Point(0, 0), sample);
                    Point railTop = rail.TranslatePoint(new Point(0, 0), sample);
                    Assert.True(preview.ActualWidth > 200.0);
                    Assert.True(railTop.Y >= previewTop.Y + preview.ActualHeight - 0.5);

                    window.Width = 750;
                    window.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Equal(0, Grid.GetRow(rail));
                    previewTop = preview.TranslatePoint(new Point(0, 0), sample);
                    railTop = rail.TranslatePoint(new Point(0, 0), sample);
                    Assert.True(preview.ActualWidth > 200.0);
                    Assert.True(railTop.X >= previewTop.X + preview.ActualWidth - 0.5);

                    Controls.AcrylicElement luminosity = Assert.IsType<Controls.AcrylicElement>(page.FindName("LuminosityAcrylicHost"));
                    Assert.IsType<Controls.Slider>(page.FindName("LuminosityTintOpacity")).Value = 0.6;
                    Assert.IsType<Controls.Slider>(page.FindName("LuminosityOpacity")).Value = 0.25;
                    AcrylicMaterialRecipe luminosityRecipe = Assert.IsType<AcrylicMaterialRecipe>(luminosity.Recipe);
                    Assert.Equal(0.6, luminosityRecipe.TintOpacity);
                    Assert.Equal(0.25, luminosityRecipe.TintLuminosityOpacity);
                }
                finally
                {
                    DemoTestHost.CloseWindow(window);
                }
            });
        }

        /// <summary>
        /// Each copied Acrylic example has a single content root inside its UserControl.
        /// </summary>
        [Fact]
        public Task DisplayedAcrylicSamplesHaveOneUserControlContentRootAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                GalleryAcrylicPage page = new();
                Window window = DemoTestHost.CreateHostWindow(page);
                try
                {
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    List<DemoSampleControl> samples = [.. DemoTestHost.FindVisualChildren<DemoSampleControl>(page)];
                    Assert.Equal(3, samples.Count);
                    foreach (DemoSampleControl sample in samples)
                    {
                        XElement root = Assert.IsType<XElement>(XDocument.Parse(sample.XamlSource).Root);
                        Assert.Equal("UserControl", root.Name.LocalName);
                        XElement content = Assert.Single(root.Elements(), static element =>
                            !element.Name.LocalName.Contains(".", System.StringComparison.Ordinal));
                        Assert.Contains(content.Name.LocalName, ["Grid", "StackPanel"], System.StringComparer.Ordinal);
                    }

                    Assert.Contains("FallbackColor", samples[1].CSharpSource, System.StringComparison.Ordinal);
                    Assert.Contains("TintLuminosityOpacity", samples[2].CSharpSource, System.StringComparison.Ordinal);
                }
                finally
                {
                    DemoTestHost.CloseWindow(window);
                }
            });
        }
    }
}
