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

using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Navigation;

namespace Fluence.Wpf.Demo.Pages
{
    /// <summary>
    /// Demonstrates default in-app acrylic and the effect of tint and luminosity settings.
    /// </summary>
    internal sealed partial class GalleryAcrylicPage : Page
    {
        /// <summary>
        /// Initializes the acrylic previews and their copyable source.
        /// </summary>
        public GalleryAcrylicPage()
        {
            InitializeComponent();
            DemoSamplePageWiring.Apply(
                PageRoot,
                new DemoSampleSource(1, DefaultAcrylicXaml, DefaultAcrylicCSharp),
                new DemoSampleSource(2, CustomAcrylicXaml, CustomAcrylicCSharp),
                new DemoSampleSource(3, LuminosityAcrylicXaml, LuminosityAcrylicCSharp));

            CustomRecipeChanged(this, new RoutedEventArgs());
            LuminosityRecipeChanged(this, new RoutedEventArgs());
        }

        private static string DefaultAcrylicXaml => DemoSampleXaml.UserControl(
            "Fluence.Wpf.Samples.DefaultAcrylic",
            "    <Grid MaxWidth=\"400\" Height=\"252\">\n" +
            "        <Grid x:Name=\"BackdropSource\" ClipToBounds=\"True\" Background=\"{DynamicResource SolidBackgroundFillColorBaseBrush}\">\n" +
            "            <Rectangle Width=\"100\" Height=\"200\" HorizontalAlignment=\"Left\" VerticalAlignment=\"Top\" Fill=\"Aqua\" />\n" +
            "            <Ellipse Width=\"152\" Height=\"152\" HorizontalAlignment=\"Center\" VerticalAlignment=\"Center\" Fill=\"Magenta\" />\n" +
            "            <Rectangle Width=\"80\" Height=\"100\" HorizontalAlignment=\"Right\" VerticalAlignment=\"Bottom\" Fill=\"Yellow\" />\n" +
            "        </Grid>\n" +
            "        <Border Margin=\"12\">\n" +
            "            <fluence:AcrylicElement BackdropSource=\"{Binding ElementName=BackdropSource}\" Recipe=\"{DynamicResource AcrylicInAppDefaultRecipe}\" />\n" +
            "        </Border>\n" +
            "    </Grid>\n");

        private const string DefaultAcrylicCSharp =
            "using System.Windows;\n" +
            "using System.Windows.Controls;\n" +
            "using System.Windows.Media;\n" +
            "using Fluence.Wpf;\n" +
            "\n" +
            "namespace Fluence.Wpf.Samples;\n" +
            "\n" +
            "public partial class DefaultAcrylic : UserControl\n" +
            "{\n" +
            "    public DefaultAcrylic()\n" +
            "    {\n" +
            "        InitializeComponent();\n" +
            "    }\n" +
            "}\n";

        private static string CustomAcrylicXaml => DemoSampleXaml.UserControl(
            "Fluence.Wpf.Samples.CustomAcrylic",
            "    <fluence:StackPanel Spacing=\"12\">\n" +
            "        <Grid MaxWidth=\"400\" Height=\"252\">\n" +
            "            <Grid x:Name=\"TintBackdropSource\" ClipToBounds=\"True\" Background=\"{DynamicResource SolidBackgroundFillColorBaseBrush}\">\n" +
            "                <Rectangle Width=\"100\" Height=\"200\" HorizontalAlignment=\"Left\" VerticalAlignment=\"Top\" Fill=\"Aqua\" />\n" +
            "                <Ellipse Width=\"152\" Height=\"152\" HorizontalAlignment=\"Center\" VerticalAlignment=\"Center\" Fill=\"Magenta\" />\n" +
            "                <Rectangle Width=\"80\" Height=\"100\" HorizontalAlignment=\"Right\" VerticalAlignment=\"Bottom\" Fill=\"Yellow\" />\n" +
            "            </Grid>\n" +
            "            <fluence:AcrylicElement x:Name=\"DynamicAcrylicHost\" Margin=\"12\" BackdropSource=\"{Binding ElementName=TintBackdropSource}\" />\n" +
            "        </Grid>\n" +
            "        <fluence:StackPanel MaxWidth=\"252\" Spacing=\"8\">\n" +
            "            <TextBlock Text=\"Tint opacity\" />\n" +
            "            <fluence:Slider x:Name=\"CustomTintOpacity\" Width=\"200\" HorizontalAlignment=\"Left\" Minimum=\"0\" Maximum=\"1\" Value=\"0.8\"\n" +
            "                    SmallChange=\"0.001\" TickFrequency=\"0.001\" IsSnapToTickEnabled=\"True\" ValueChanged=\"CustomRecipeChanged\" AutomationProperties.Name=\"Tint opacity\" />\n" +
            "            <TextBlock Text=\"Tint color\" />\n" +
            "            <fluence:ComboBox x:Name=\"TintChoice\" SelectedIndex=\"0\" SelectionChanged=\"CustomRecipeChanged\" AutomationProperties.Name=\"Tint color\">\n" +
            "                <ComboBoxItem Tag=\"{x:Static Colors.Black}\" AutomationProperties.Name=\"Black\"><fluence:StackPanel Orientation=\"Horizontal\" Spacing=\"4\"><Rectangle Width=\"20\" Height=\"20\" Fill=\"Black\" /><TextBlock Text=\"Black\" VerticalAlignment=\"Center\" /></fluence:StackPanel></ComboBoxItem>\n" +
            "                <ComboBoxItem Tag=\"{x:Static Colors.Red}\" AutomationProperties.Name=\"Red\"><fluence:StackPanel Orientation=\"Horizontal\" Spacing=\"4\"><Rectangle Width=\"20\" Height=\"20\" Fill=\"Red\" /><TextBlock Text=\"Red\" VerticalAlignment=\"Center\" /></fluence:StackPanel></ComboBoxItem>\n" +
            "                <ComboBoxItem Tag=\"{x:Static Colors.Blue}\" AutomationProperties.Name=\"Blue\"><fluence:StackPanel Orientation=\"Horizontal\" Spacing=\"4\"><Rectangle Width=\"20\" Height=\"20\" Fill=\"Blue\" /><TextBlock Text=\"Blue\" VerticalAlignment=\"Center\" /></fluence:StackPanel></ComboBoxItem>\n" +
            "            </fluence:ComboBox>\n" +
            "            <TextBlock Text=\"Fallback color\" />\n" +
            "            <fluence:ComboBox x:Name=\"FallbackChoice\" SelectedIndex=\"0\" SelectionChanged=\"CustomRecipeChanged\" AutomationProperties.Name=\"Fallback color\">\n" +
            "                <ComboBoxItem Tag=\"{x:Static Colors.Green}\" AutomationProperties.Name=\"Green\"><fluence:StackPanel Orientation=\"Horizontal\" Spacing=\"4\"><Rectangle Width=\"20\" Height=\"20\" Fill=\"Green\" /><TextBlock Text=\"Green\" VerticalAlignment=\"Center\" /></fluence:StackPanel></ComboBoxItem>\n" +
            "                <ComboBoxItem Tag=\"{x:Static Colors.Yellow}\" AutomationProperties.Name=\"Yellow\"><fluence:StackPanel Orientation=\"Horizontal\" Spacing=\"4\"><Rectangle Width=\"20\" Height=\"20\" Fill=\"Yellow\" /><TextBlock Text=\"Yellow\" VerticalAlignment=\"Center\" /></fluence:StackPanel></ComboBoxItem>\n" +
            "            </fluence:ComboBox>\n" +
            "            <fluence:CheckBox x:Name=\"FallbackCheckBox\" Content=\"Preview solid fallback\" Checked=\"CustomRecipeChanged\" Unchecked=\"CustomRecipeChanged\" />\n" +
            "        </fluence:StackPanel>\n" +
            "    </fluence:StackPanel>\n");

        private const string CustomAcrylicCSharp =
            "using System.Windows;\n" +
            "using System.Windows.Controls;\n" +
            "using System.Windows.Media;\n" +
            "using Fluence.Wpf;\n" +
            "\n" +
            "namespace Fluence.Wpf.Samples;\n" +
            "\n" +
            "public partial class CustomAcrylic : UserControl\n" +
            "{\n" +
            "    public CustomAcrylic()\n" +
            "    {\n" +
            "        InitializeComponent();\n" +
            "        CustomRecipeChanged(this, new RoutedEventArgs());\n" +
            "    }\n" +
            "\n" +
            "    private void CustomRecipeChanged(object sender, RoutedEventArgs e)\n" +
            "    {\n" +
            "        if (DynamicAcrylicHost is not null && CustomTintOpacity is not null &&\n" +
            "            TintChoice?.SelectedItem is ComboBoxItem { Tag: Color tint } &&\n" +
            "            FallbackChoice?.SelectedItem is ComboBoxItem { Tag: Color fallback })\n" +
            "        {\n" +
            "            DynamicAcrylicHost.Recipe = new AcrylicMaterialRecipe\n" +
            "            {\n" +
            "                TintColor = tint,\n" +
            "                TintOpacity = CustomTintOpacity.Value,\n" +
            "                FallbackColor = fallback,\n" +
            "                AlwaysUseFallback = (FallbackCheckBox?.IsChecked).GetValueOrDefault(),\n" +
            "            };\n" +
            "        }\n" +
            "    }\n" +
            "}\n";

        private static string LuminosityAcrylicXaml => DemoSampleXaml.UserControl(
            "Fluence.Wpf.Samples.LuminosityAcrylic",
            "    <fluence:StackPanel Spacing=\"12\">\n" +
            "        <Grid MaxWidth=\"400\" Height=\"252\">\n" +
            "            <Grid x:Name=\"LuminosityBackdropSource\" ClipToBounds=\"True\" Background=\"{DynamicResource SolidBackgroundFillColorBaseBrush}\">\n" +
            "                <Rectangle Width=\"100\" Height=\"200\" HorizontalAlignment=\"Left\" VerticalAlignment=\"Top\" Fill=\"Aqua\" />\n" +
            "                <Ellipse Width=\"152\" Height=\"152\" HorizontalAlignment=\"Center\" VerticalAlignment=\"Center\" Fill=\"Magenta\" />\n" +
            "                <Rectangle Width=\"80\" Height=\"100\" HorizontalAlignment=\"Right\" VerticalAlignment=\"Bottom\" Fill=\"Yellow\" />\n" +
            "            </Grid>\n" +
            "            <fluence:AcrylicElement x:Name=\"LuminosityAcrylicHost\" Margin=\"12\" BackdropSource=\"{Binding ElementName=LuminosityBackdropSource}\" />\n" +
            "        </Grid>\n" +
            "        <fluence:StackPanel MaxWidth=\"252\" Spacing=\"8\">\n" +
            "            <TextBlock Text=\"Tint opacity\" />\n" +
            "            <fluence:Slider x:Name=\"LuminosityTintOpacity\" Width=\"200\" HorizontalAlignment=\"Left\" Minimum=\"0\" Maximum=\"1\" Value=\"0.8\"\n" +
            "                    SmallChange=\"0.001\" TickFrequency=\"0.001\" IsSnapToTickEnabled=\"True\" ValueChanged=\"LuminosityRecipeChanged\" AutomationProperties.Name=\"Tint opacity\" />\n" +
            "            <TextBlock Text=\"Luminosity opacity\" />\n" +
            "            <fluence:Slider x:Name=\"LuminosityOpacity\" Width=\"200\" HorizontalAlignment=\"Left\" Minimum=\"0\" Maximum=\"1\" Value=\"0.8\"\n" +
            "                    SmallChange=\"0.001\" TickFrequency=\"0.001\" IsSnapToTickEnabled=\"True\" ValueChanged=\"LuminosityRecipeChanged\" AutomationProperties.Name=\"Luminosity opacity\" />\n" +
            "        </fluence:StackPanel>\n" +
            "    </fluence:StackPanel>\n");

        private const string LuminosityAcrylicCSharp =
            "using System.Windows;\n" +
            "using System.Windows.Controls;\n" +
            "using System.Windows.Media;\n" +
            "using Fluence.Wpf;\n" +
            "\n" +
            "namespace Fluence.Wpf.Samples;\n" +
            "\n" +
            "public partial class LuminosityAcrylic : UserControl\n" +
            "{\n" +
            "    public LuminosityAcrylic()\n" +
            "    {\n" +
            "        InitializeComponent();\n" +
            "        LuminosityRecipeChanged(this, new RoutedEventArgs());\n" +
            "    }\n" +
            "\n" +
            "    private void LuminosityRecipeChanged(object sender, RoutedEventArgs e)\n" +
            "    {\n" +
            "        if (LuminosityAcrylicHost is not null && LuminosityTintOpacity is not null && LuminosityOpacity is not null)\n" +
            "        {\n" +
            "            LuminosityAcrylicHost.Recipe = new AcrylicMaterialRecipe\n" +
            "            {\n" +
            "                TintColor = Colors.SkyBlue,\n" +
            "                FallbackColor = Colors.SkyBlue,\n" +
            "                TintOpacity = LuminosityTintOpacity.Value,\n" +
            "                TintLuminosityOpacity = LuminosityOpacity.Value,\n" +
            "            };\n" +
            "        }\n" +
            "    }\n" +
            "}\n";

        private void PageContent_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            // Keep the options usable when the card cannot fit both the preview and its rail.
            bool below = e.NewSize.Width < 600;
            CustomSample?.SetRightRailBelow(below);
            LuminositySample?.SetRightRailBelow(below);
        }

        private void DocumentationLink_RequestNavigate(object sender, RequestNavigateEventArgs e)
        {
            _ = Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
            e.Handled = true;
        }

        private void CustomRecipeChanged(object sender, RoutedEventArgs e)
        {
            if (DynamicAcrylicHost is not null && CustomTintOpacity is not null &&
                TintChoice?.SelectedItem is ComboBoxItem { Tag: Color tint } &&
                FallbackChoice?.SelectedItem is ComboBoxItem { Tag: Color fallback })
            {
                DynamicAcrylicHost.Recipe = new AcrylicMaterialRecipe
                {
                    TintColor = tint,
                    TintOpacity = CustomTintOpacity.Value,
                    FallbackColor = fallback,
                    AlwaysUseFallback = (FallbackCheckBox?.IsChecked).GetValueOrDefault(),
                };
            }
        }

        private void LuminosityRecipeChanged(object sender, RoutedEventArgs e)
        {
            if (LuminosityAcrylicHost is not null && LuminosityTintOpacity is not null && LuminosityOpacity is not null)
            {
                LuminosityAcrylicHost.Recipe = new AcrylicMaterialRecipe
                {
                    TintColor = Colors.SkyBlue,
                    FallbackColor = Colors.SkyBlue,
                    TintOpacity = LuminosityTintOpacity.Value,
                    TintLuminosityOpacity = LuminosityOpacity.Value,
                };
            }
        }
    }
}
