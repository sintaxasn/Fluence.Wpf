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
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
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
                    Assert.Contains("AcrylicBrush", samples[0].XamlSource, System.StringComparison.Ordinal);

                    Grid source = Assert.IsType<Grid>(page.FindName("BackdropSource"));
                    Border direct = Assert.IsType<Border>(page.FindName("DirectAcrylicBorder"));
                    Assert.Same(source.Parent, direct.Parent);
                    FieldInfo controllerField = Assert.IsType<FieldInfo>(typeof(Helpers.AcrylicMaterialController)
                        .GetField("DirectControllerProperty", BindingFlags.Static | BindingFlags.NonPublic), exactMatch: false);
                    DependencyProperty attached = Assert.IsType<DependencyProperty>(controllerField.GetValue(obj: null));
                    Helpers.AcrylicMaterialController directController =
                        Assert.IsType<Helpers.AcrylicMaterialController>(direct.GetValue(attached));
                    Assert.Same(source, directController.CurrentSource);

                    Controls.AcrylicElement tint = Assert.IsType<Controls.AcrylicElement>(page.FindName("DynamicAcrylicHost"));
                    Controls.AcrylicElement luminosity = Assert.IsType<Controls.AcrylicElement>(page.FindName("LuminosityAcrylicHost"));
                    Assert.Same(page.FindName("TintBackdropSource"), tint.BackdropSource);
                    Assert.Same(page.FindName("LuminosityBackdropSource"), luminosity.BackdropSource);
                    Assert.Same(tint.Parent, tint.BackdropSource!.Parent);
                    Assert.Same(luminosity.Parent, luminosity.BackdropSource!.Parent);

                    ApplicationThemeManager.Apply(ApplicationTheme.HighContrast);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Equal(Helpers.AcrylicFallbackReason.HighContrast, directController.Reason);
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

                    tintOpacity.Value = 0.4;
                    tintChoice.SelectedIndex = 1;
                    fallbackChoice.SelectedIndex = 1;
                    forceFallback.IsChecked = true;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    AcrylicMaterialRecipe recipe = Assert.IsType<AcrylicMaterialRecipe>(tint.Recipe);
                    Assert.Equal(Colors.IndianRed, recipe.TintColor);
                    Assert.Equal(Colors.Gold, recipe.FallbackColor);
                    Assert.Equal(0.4, recipe.TintOpacity);
                    Assert.Equal(Helpers.AcrylicFallbackReason.Always, tint.FallbackReason);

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
