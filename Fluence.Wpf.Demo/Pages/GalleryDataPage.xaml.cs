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
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Fluence.Wpf.Demo.Pages
{
    internal sealed partial class GalleryDataPage : Page
    {
        private static readonly string BoundListViewXamlSource = DemoSampleXaml.UserControl(
            "Fluence.Wpf.Demo.Pages.Data.BoundCollection",
            "    <Grid>\n" +
            "        <Grid.ColumnDefinitions><ColumnDefinition Width=\"*\" /><ColumnDefinition Width=\"Auto\" /></Grid.ColumnDefinitions>\n" +
            "        <fluence:ListView\n" +
            "            x:Name=\"BoundListView\"\n" +
            "            Height=\"220\"\n" +
            "            Background=\"{DynamicResource CardBackgroundFillColorDefaultBrush}\"\n" +
            "            BorderBrush=\"{DynamicResource CardStrokeColorDefaultBrush}\"\n" +
            "            BorderThickness=\"1\"\n" +
            "            SelectionChanged=\"BoundListView_SelectionChanged\"\n" +
            "            SelectionMode=\"Single\">\n" +
            "            <fluence:ListView.EmptyContent>\n" +
            "                <TextBlock\n" +
            "                    HorizontalAlignment=\"Center\"\n" +
            "                    VerticalAlignment=\"Center\"\n" +
            "                    Foreground=\"{DynamicResource TextFillColorSecondaryBrush}\"\n" +
            "                    Text=\"No items. Add one to begin.\" />\n" +
            "            </fluence:ListView.EmptyContent>\n" +
            "            <fluence:ListView.ItemTemplate>\n" +
            "                <DataTemplate>\n" +
            "                    <Grid>\n" +
            "                        <Grid.ColumnDefinitions>\n" +
            "                            <ColumnDefinition Width=\"Auto\" />\n" +
            "                            <ColumnDefinition Width=\"12\" />\n" +
            "                            <ColumnDefinition Width=\"*\" />\n" +
            "                        </Grid.ColumnDefinitions>\n" +
            "                        <fluence:FontIcon\n" +
            "                            Grid.Column=\"0\"\n" +
            "                            VerticalAlignment=\"Center\"\n" +
            "                            Foreground=\"{DynamicResource AccentTextFillColorPrimaryBrush}\"\n" +
            "                            Glyph=\"&#xE8A5;\"\n" +
            "                            IconFontSize=\"16\" />\n" +
            "                        <StackPanel\n" +
            "                            Grid.Column=\"2\"\n" +
            "                            VerticalAlignment=\"Center\"\n" +
            "                            Orientation=\"Horizontal\">\n" +
            "                            <TextBlock\n" +
            "                                VerticalAlignment=\"Center\"\n" +
            "                                Foreground=\"{DynamicResource TextFillColorPrimaryBrush}\"\n" +
            "                                Style=\"{StaticResource BodyTextBlockStyle}\"\n" +
            "                                Text=\"{Binding Name}\" />\n" +
            "                            <TextBlock\n" +
            "                                Margin=\"12,0,0,0\"\n" +
            "                                VerticalAlignment=\"Center\"\n" +
            "                                Foreground=\"{DynamicResource TextFillColorTertiaryBrush}\"\n" +
            "                                Style=\"{StaticResource CaptionTextBlockStyle}\"\n" +
            "                                Text=\"{Binding AddedAt}\" />\n" +
            "                        </StackPanel>\n" +
            "                    </Grid>\n" +
            "                </DataTemplate>\n" +
            "            </fluence:ListView.ItemTemplate>\n" +
            "        </fluence:ListView>\n" +
            "        <StackPanel\n" +
            "            Grid.Column=\"1\"\n" +
            "            Margin=\"24,0,0,0\"\n" +
            "            x:Name=\"SelectionModeRail\"\n" +
            "            MinWidth=\"320\"\n" +
            "            VerticalAlignment=\"Center\">\n" +
            "            <TextBlock Style=\"{StaticResource CaptionTextBlockStyle}\" Text=\"New item name\" />\n" +
            "            <fluence:TextBox\n" +
            "                x:Name=\"NewItemBox\"\n" +
            "                HorizontalAlignment=\"Stretch\"\n" +
            "                Margin=\"0,0,0,12\"\n" +
            "                AutomationProperties.Name=\"New item name\"\n" +
            "                KeyDown=\"NewItemBox_KeyDown\"\n" +
            "                PlaceholderText=\"New item name\" />\n" +
            "            <StackPanel>\n" +
            "                <fluence:Button\n" +
            "                    x:Name=\"AddItemButton\"\n" +
            "                    HorizontalAlignment=\"Stretch\"\n" +
            "                    Margin=\"0,0,0,12\"\n" +
            "                    Appearance=\"Accent\"\n" +
            "                    Click=\"AddItem_Click\"\n" +
            "                    Content=\"Add\" />\n" +
            "                <fluence:Button\n" +
            "                    x:Name=\"RemoveSelectedButton\"\n" +
            "                    HorizontalAlignment=\"Stretch\"\n" +
            "                    Click=\"RemoveItem_Click\"\n" +
            "                    Content=\"Remove selected\" />\n" +
            "            </StackPanel>\n" +
            "            <TextBlock Margin=\"0,6,0,0\" Text=\"Selection mode\" />\n" +
            "            <fluence:ComboBox\n" +
            "                x:Name=\"SelectionModeOption\"\n" +
            "                HorizontalAlignment=\"Stretch\"\n" +
            "                AutomationProperties.Name=\"Selection mode\"\n" +
            "                SelectedIndex=\"0\"\n" +
            "                SelectionChanged=\"SelectionModeOption_SelectionChanged\">\n" +
            "                <ComboBoxItem Content=\"Single\" />\n" +
            "                <ComboBoxItem Content=\"Multiple\" />\n" +
            "                <ComboBoxItem Content=\"Extended\" />\n" +
            "            </fluence:ComboBox>\n" +
            "            <TextBlock Margin=\"0,6,0,0\" Text=\"Layout\" />\n" +
            "            <fluence:ComboBox\n" +
            "                x:Name=\"ListLayoutOption\"\n" +
            "                HorizontalAlignment=\"Stretch\"\n" +
            "                AutomationProperties.Name=\"List layout\"\n" +
            "                SelectedIndex=\"0\"\n" +
            "                SelectionChanged=\"ListLayoutOption_SelectionChanged\">\n" +
            "                <ComboBoxItem Content=\"List\" />\n" +
            "                <ComboBoxItem Content=\"Grid\" />\n" +
            "            </fluence:ComboBox>\n" +
            "            <TextBlock\n" +
            "                x:Name=\"SelectionCountLabel\"\n" +
            "                Margin=\"0,6,0,0\"\n" +
            "                Foreground=\"{DynamicResource TextFillColorSecondaryBrush}\"\n" +
            "                Style=\"{StaticResource CaptionTextBlockStyle}\"\n" +
            "                Text=\"Selected: none\" />\n" +
            "        </StackPanel>\n" +
            "    </Grid>\n");

        private const string BoundListViewCSharpSource =
            "using System;\n" +
            "using System.Collections.ObjectModel;\n" +
            "using System.Globalization;\n" +
            "using System.Windows;\n" +
            "using System.Windows.Controls;\n" +
            "using System.Windows.Input;\n" +
            "using Fluence.Wpf;\n" +
            "\n" +
            "namespace Fluence.Wpf.Demo.Pages.Data\n" +
            "{\n" +
            "    public partial class BoundCollection : UserControl\n" +
            "    {\n" +
            "        private readonly ObservableCollection<DemoItem> _items = new ObservableCollection<DemoItem>();\n" +
            "        private int _nextExampleNumber = 4;\n" +
            "\n" +
            "        public BoundCollection()\n" +
            "        {\n" +
            "            InitializeComponent();\n" +
            "            BoundListView.ItemsSource = _items;\n" +
            "            AddDemoItem(\"Release notes\");\n" +
            "            AddDemoItem(\"Design tokens\");\n" +
            "            AddDemoItem(\"Control states\");\n" +
            "            NewItemBox.Text = NextExampleName();\n" +
            "        }\n" +
            "\n" +
            "        private void AddItem_Click(object sender, RoutedEventArgs e)\n" +
            "        {\n" +
            "            string text = NewItemBox.Text.Trim();\n" +
            "            if (string.IsNullOrWhiteSpace(text))\n" +
            "            {\n" +
            "                return;\n" +
            "            }\n" +
            "\n" +
            "            AddDemoItem(text);\n" +
            "            NewItemBox.Text = NextExampleName();\n" +
            "            _ = NewItemBox.Focus();\n" +
            "        }\n" +
            "\n" +
            "        private void NewItemBox_KeyDown(object sender, KeyEventArgs e)\n" +
            "        {\n" +
            "            if (e.Key is Key.Enter)\n" +
            "            {\n" +
            "                AddItem_Click(sender, e);\n" +
            "                e.Handled = true;\n" +
            "            }\n" +
            "        }\n" +
            "\n" +
            "        private void RemoveItem_Click(object sender, RoutedEventArgs e)\n" +
            "        {\n" +
            "            DemoItem[] selected = new DemoItem[BoundListView.SelectedItems.Count];\n" +
            "            BoundListView.SelectedItems.CopyTo(selected, 0);\n" +
            "            int pendingRemovals = selected.Length;\n" +
            "            if (pendingRemovals is 0)\n" +
            "            {\n" +
            "                return;\n" +
            "            }\n" +
            "\n" +
            "            RemoveSelectedButton.IsEnabled = false;\n" +
            "            foreach (DemoItem item in selected)\n" +
            "            {\n" +
            "                BoundListView.AnimateRemove(item, () =>\n" +
            "                {\n" +
            "                    if (--pendingRemovals is 0)\n" +
            "                    {\n" +
            "                        RemoveSelectedButton.IsEnabled = true;\n" +
            "                    }\n" +
            "                });\n" +
            "            }\n" +
            "        }\n" +
            "\n" +
            "        private void SelectionModeOption_SelectionChanged(object sender, SelectionChangedEventArgs e)\n" +
            "        {\n" +
            "            if (BoundListView is null)\n" +
            "            {\n" +
            "                return;\n" +
            "            }\n" +
            "\n" +
            "            BoundListView.SelectionMode = SelectionModeOption.SelectedIndex switch\n" +
            "            {\n" +
            "                1 => SelectionMode.Multiple,\n" +
            "                2 => SelectionMode.Extended,\n" +
            "                _ => SelectionMode.Single,\n" +
            "            };\n" +
            "        }\n" +
            "\n" +
            "        private void ListLayoutOption_SelectionChanged(object sender, SelectionChangedEventArgs e)\n" +
            "        {\n" +
            "            if (BoundListView is null)\n" +
            "            {\n" +
            "                return;\n" +
            "            }\n" +
            "\n" +
            "            BoundListView.ItemsLayout = ListLayoutOption.SelectedIndex is 1\n" +
            "                ? ListViewItemsLayout.Grid\n" +
            "                : ListViewItemsLayout.List;\n" +
            "        }\n" +
            "\n" +
            "        private void BoundListView_SelectionChanged(object sender, SelectionChangedEventArgs e)\n" +
            "        {\n" +
            "            if (SelectionCountLabel is null)\n" +
            "            {\n" +
            "                return;\n" +
            "            }\n" +
            "\n" +
            "            int selectedCount = BoundListView.SelectedItems.Count;\n" +
            "            SelectionCountLabel.Text = selectedCount switch\n" +
            "            {\n" +
            "                0 => \"Selected: none\",\n" +
            "                1 when BoundListView.SelectedItem is DemoItem item => string.Format(CultureInfo.CurrentCulture, \"Selected: {0}\", item.Name),\n" +
            "                _ => string.Format(CultureInfo.CurrentCulture, \"Selected: {0} items\", selectedCount),\n" +
            "            };\n" +
            "        }\n" +
            "\n" +
            "        private void AddDemoItem(string name)\n" +
            "        {\n" +
            "            _items.Add(new DemoItem\n" +
            "            {\n" +
            "                Name = name,\n" +
            "                AddedAt = DateTime.Now.ToString(\"HH:mm:ss\", CultureInfo.CurrentCulture),\n" +
            "            });\n" +
            "        }\n" +
            "\n" +
            "        private string NextExampleName()\n" +
            "        {\n" +
            "            string name = \"Example item \" + _nextExampleNumber.ToString(CultureInfo.CurrentCulture);\n" +
            "            _nextExampleNumber++;\n" +
            "            return name;\n" +
            "        }\n" +
            "    }\n" +
            "\n" +
            "    public sealed class DemoItem\n" +
            "    {\n" +
            "        public string Name { get; set; } = string.Empty;\n" +
            "        public string AddedAt { get; set; } = string.Empty;\n" +
            "    }\n" +
            "}\n";

        private static readonly string ListBoxSelectionXamlSource = DemoSampleXaml.UserControl(
            "Fluence.Wpf.Demo.Pages.Data.ListBoxSelection",
            "    <Grid>\n" +
            "        <Grid.ColumnDefinitions><ColumnDefinition Width=\"*\" /><ColumnDefinition Width=\"Auto\" /></Grid.ColumnDefinitions>\n" +
            "        <fluence:ListBox x:Name=\"SelectionListBox\" Height=\"180\" Background=\"{DynamicResource CardBackgroundFillColorDefaultBrush}\" BorderBrush=\"{DynamicResource CardStrokeColorDefaultBrush}\" BorderThickness=\"1\" SelectionChanged=\"SelectionListBox_SelectionChanged\">\n" +
            "            <fluence:ListBoxItem Content=\"Documents\" IsSelected=\"True\" />\n" +
            "            <fluence:ListBoxItem Content=\"Pictures\" />\n" +
            "            <fluence:ListBoxItem Content=\"Music\" />\n" +
            "            <fluence:ListBoxItem Content=\"Videos\" />\n" +
            "            <fluence:ListBoxItem Content=\"Downloads\" />\n" +
            "        </fluence:ListBox>\n" +
            "        <StackPanel Grid.Column=\"1\" MinWidth=\"180\" Margin=\"24,0,0,0\">\n" +
            "            <TextBlock Text=\"Selection mode\" />\n" +
            "            <fluence:ComboBox x:Name=\"ListBoxSelectionModeOption\" SelectedIndex=\"0\" SelectionChanged=\"ListBoxSelectionModeOption_SelectionChanged\">\n" +
            "                <ComboBoxItem Content=\"Single\" /><ComboBoxItem Content=\"Multiple\" /><ComboBoxItem Content=\"Extended\" />\n" +
            "            </fluence:ComboBox>\n" +
            "            <TextBlock x:Name=\"ListBoxSelectionCountLabel\" Text=\"Selected: 1 item\" />\n" +
            "        </StackPanel>\n" +
            "    </Grid>\n");

        private const string ListBoxSelectionCSharpSource = "using System.Windows.Controls;\n" +
                                                            "using System.Globalization;\n" +
                                                            "\n" +
                                                            "namespace Fluence.Wpf.Demo.Pages.Data\n" +
                                                            "{\n" +
                                                            "    public partial class ListBoxSelection : UserControl\n" +
                                                            "    {\n" +
                                                            "        public ListBoxSelection()\n" +
                                                            "        {\n" +
                                                            "            InitializeComponent();\n" +
                                                            "        }\n" +
                                                            "\n" +
                                                            "        private void ListBoxSelectionModeOption_SelectionChanged(object sender, SelectionChangedEventArgs e)\n" +
                                                            "        {\n" +
                                                            "            if (SelectionListBox is null)\n" +
                                                            "            {\n" +
                                                            "                return;\n" +
                                                            "            }\n" +
                                                            "            SelectionListBox.SelectionMode = ListBoxSelectionModeOption.SelectedIndex switch\n" +
                                                            "            {\n" +
                                                            "                1 => SelectionMode.Multiple,\n" +
                                                            "                2 => SelectionMode.Extended,\n" +
                                                            "                _ => SelectionMode.Single,\n" +
                                                            "            };\n" +
                                                            "        }\n" +
                                                            "\n" +
                                                            "        private void SelectionListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)\n" +
                                                            "        {\n" +
                                                            "            if (ListBoxSelectionCountLabel is null)\n" +
                                                            "            {\n" +
                                                            "                return;\n" +
                                                            "            }\n" +
                                                            "            ListBoxSelectionCountLabel.Text = string.Format(CultureInfo.CurrentCulture, \"Selected: {0} item(s)\", SelectionListBox.SelectedItems.Count);\n" +
                                                            "        }\n" +
                                                            "    }\n" +
                                                            "}\n";
        private static readonly string CardVariantsXamlSource = DemoSampleXaml.UserControl(
            "Fluence.Wpf.Demo.Pages.Data.CardVariants",
                                                      "    <UniformGrid Columns=\"2\">\n" +
                                                      "        <fluence:Card\n" +
                                                      "            MinHeight=\"110\"\n" +
                                                      "            Margin=\"0,0,16,16\"\n" +
                                                      "            Padding=\"18\"\n" +
                                                      "            Header=\"Default\"\n" +
                                                      "            Variant=\"{x:Static fluence:CardVariant.Default}\">\n" +
                                                      "            <TextBlock Text=\"Standard surface for grouped content.\" TextWrapping=\"Wrap\" />\n" +
                                                      "        </fluence:Card>\n" +
                                                      "        <fluence:Card\n" +
                                                      "            MinHeight=\"110\"\n" +
                                                      "            Margin=\"0,0,0,16\"\n" +
                                                      "            Padding=\"18\"\n" +
                                                      "            Header=\"Outlined\"\n" +
                                                      "            Variant=\"{x:Static fluence:CardVariant.Outlined}\">\n" +
                                                      "            <TextBlock Text=\"Emphasizes the boundary over fill.\" TextWrapping=\"Wrap\" />\n" +
                                                      "        </fluence:Card>\n" +
                                                      "        <fluence:Card\n" +
                                                      "            MinHeight=\"110\"\n" +
                                                      "            Margin=\"0,0,16,0\"\n" +
                                                      "            Padding=\"18\"\n" +
                                                      "            Header=\"Filled\"\n" +
                                                      "            Variant=\"{x:Static fluence:CardVariant.Filled}\">\n" +
                                                      "            <TextBlock Text=\"Adds stronger container presence.\" TextWrapping=\"Wrap\" />\n" +
                                                      "        </fluence:Card>\n" +
                                                      "        <fluence:Card\n" +
                                                      "            MinHeight=\"110\"\n" +
                                                      "            Padding=\"18\"\n" +
                                                      "            Header=\"Subtle\"\n" +
                                                      "            Variant=\"{x:Static fluence:CardVariant.Subtle}\">\n" +
                                                      "            <TextBlock Text=\"Keeps low-emphasis supporting content grouped.\" TextWrapping=\"Wrap\" />\n" +
                                                      "        </fluence:Card>\n" +
                                                      "    </UniformGrid>\n");

        private const string CardVariantsCSharpSource = "using System.Windows.Controls;\n" +
                                                        "\n" +
                                                        "namespace Fluence.Wpf.Demo.Pages.Data\n" +
                                                        "{\n" +
                                                        "    public partial class CardVariants : UserControl\n" +
                                                        "    {\n" +
                                                        "        public CardVariants()\n" +
                                                        "        {\n" +
                                                        "            InitializeComponent();\n" +
                                                        "        }\n" +
                                                        "    }\n" +
                                                        "}\n";
        private static readonly string ImageXamlSource = DemoSampleXaml.UserControl(
            "Fluence.Wpf.Demo.Pages.Data.ImageSample",
                                               "    <!-- Add the three PNGs to your project root with Build Action set to Resource. -->\n" +
                                               "    <WrapPanel\n" +
                                               "        HorizontalAlignment=\"Center\"\n" +
                                               "        VerticalAlignment=\"Center\">\n" +
                                               "        <fluence:Image\n" +
                                               "            Width=\"96\"\n" +
                                               "            Height=\"96\"\n" +
                                               "            Margin=\"0,0,12,12\"\n" +
                                               "            CornerRadius=\"0\"\n" +
                                               "            Source=\"ImageSampleDawnRidge.png\"\n" +
                                               "            Stretch=\"UniformToFill\" />\n" +
                                               "        <fluence:Image\n" +
                                               "            Width=\"96\"\n" +
                                               "            Height=\"96\"\n" +
                                               "            Margin=\"0,0,12,12\"\n" +
                                               "            CornerRadius=\"8\"\n" +
                                               "            Source=\"ImageSampleHarbourNight.png\"\n" +
                                               "            Stretch=\"UniformToFill\" />\n" +
                                               "        <fluence:Image\n" +
                                               "            Width=\"96\"\n" +
                                               "            Height=\"96\"\n" +
                                               "            Margin=\"0,0,12,12\"\n" +
                                               "            CornerRadius=\"48\"\n" +
                                               "            Source=\"ImageSampleAurora.png\"\n" +
                                               "            Stretch=\"UniformToFill\" />\n" +
                                               "    </WrapPanel>\n");
        private const string ImageCSharpSource = "using System.Windows.Controls;\n" +
                                                 "\n" +
                                                 "namespace Fluence.Wpf.Demo.Pages.Data\n" +
                                                 "{\n" +
                                                 "    public partial class ImageSample : UserControl\n" +
                                                 "    {\n" +
                                                 "        public ImageSample()\n" +
                                                 "        {\n" +
                                                 "            InitializeComponent();\n" +
                                                 "        }\n" +
                                                 "    }\n" +
                                                 "}\n";
        private static readonly string PersonPictureXamlSource = DemoSampleXaml.UserControl(
            "Fluence.Wpf.Demo.Pages.Data.PersonPictureSample",
                                                       "    <!-- Add these profile PNGs to your project root with Build Action set to Resource. -->\n" +
                                                       "    <WrapPanel\n" +
                                                       "        HorizontalAlignment=\"Center\"\n" +
                                                       "        VerticalAlignment=\"Center\">\n" +
                                                       "        <fluence:PersonPicture\n" +
                                                       "            Width=\"56\"\n" +
                                                       "            Height=\"56\"\n" +
                                                       "            Margin=\"0,0,12,12\"\n" +
                                                       "            DisplayName=\"Ana Bowman\"\n" +
                                                       "            ProfilePicture=\"PersonPictureAnaBowman.png\" />\n" +
                                                       "        <fluence:PersonPicture\n" +
                                                       "            Width=\"56\"\n" +
                                                       "            Height=\"56\"\n" +
                                                       "            Margin=\"0,0,12,12\"\n" +
                                                       "            DisplayName=\"Shawn Hughes\"\n" +
                                                       "            ProfilePicture=\"PersonPictureShawnHughes.png\"\n" +
                                                       "            BadgeNumber=\"3\" />\n" +
                                                       "        <fluence:PersonPicture\n" +
                                                       "            Width=\"56\"\n" +
                                                       "            Height=\"56\"\n" +
                                                       "            Margin=\"0,0,12,12\"\n" +
                                                       "            DisplayName=\"Priya Kapoor\"\n" +
                                                       "            ProfilePicture=\"PersonPicturePriyaKapoor.png\" />\n" +
                                                       "        <fluence:PersonPicture\n" +
                                                       "            Width=\"56\"\n" +
                                                       "            Height=\"56\"\n" +
                                                       "            Margin=\"0,0,12,12\"\n" +
                                                       "            DisplayName=\"Mateo Rivera\"\n" +
                                                       "            ProfilePicture=\"PersonPictureMateoRivera.png\" />\n" +
                                                       "        <fluence:PersonPicture\n" +
                                                       "            Width=\"56\"\n" +
                                                       "            Height=\"56\"\n" +
                                                       "            Margin=\"0,0,12,12\"\n" +
                                                       "            DisplayName=\"Madison Butler\"\n" +
                                                       "            ProfilePicture=\"PersonPictureMadisonButler.png\" />\n" +
                                                       "    </WrapPanel>\n");

        private const string PersonPictureCSharpSource = "using System.Windows.Controls;\n" +
                                                         "\n" +
                                                         "namespace Fluence.Wpf.Demo.Pages.Data\n" +
                                                         "{\n" +
                                                         "    public partial class PersonPictureSample : UserControl\n" +
                                                         "    {\n" +
                                                         "        public PersonPictureSample()\n" +
                                                         "        {\n" +
                                                         "            InitializeComponent();\n" +
                                                         "        }\n" +
                                                         "    }\n" +
                                                         "}\n";

        private readonly ObservableCollection<DemoItem> _items = [];
        private int _nextExampleNumber = 4;

        public GalleryDataPage()
        {
            InitializeComponent();

            DemoSamplePageWiring.Apply(
                (DependencyObject)Content,
                new DemoSampleSource(1, BoundListViewXamlSource, BoundListViewCSharpSource),
                new DemoSampleSource(2, ListBoxSelectionXamlSource, ListBoxSelectionCSharpSource),
                DemoSampleXaml.DeclarativeSource(3, "Fluence.Wpf.Samples.ItemContainerExample",
                    "<fluence:ItemContainer Width=\"245\" HorizontalAlignment=\"Left\" IsSelected=\"True\">\n" +
                    "    <fluence:ToggleButton x:Name=\"FlagForReviewToggle\" Content=\"Flag for review\" />\n" +
                    "</fluence:ItemContainer>"),
                DemoSampleXaml.DeclarativeSource(4, "Fluence.Wpf.Samples.FlipViewPagerExample",
                    "<fluence:StackPanel HorizontalAlignment=\"Left\" Spacing=\"6\">\n" +
                    "    <fluence:FlipView x:Name=\"SampleFlipView\" Width=\"310\" Height=\"90\" SelectedIndex=\"0\">\n" +
                    "        <TextBlock Text=\"Overview\" />\n" +
                    "        <TextBlock Text=\"Details\" />\n" +
                    "        <TextBlock Text=\"Summary\" />\n" +
                    "    </fluence:FlipView>\n" +
                    "    <fluence:PipsPager HorizontalAlignment=\"Center\"\n" +
                    "        NumberOfPages=\"{Binding Items.Count, ElementName=SampleFlipView}\"\n" +
                    "        SelectedPageIndex=\"{Binding SelectedIndex, ElementName=SampleFlipView, Mode=TwoWay}\" />\n" +
                    "</fluence:StackPanel>"),
                new DemoSampleSource(5, PersonPictureXamlSource, PersonPictureCSharpSource),
                new DemoSampleSource(6, CardVariantsXamlSource, CardVariantsCSharpSource),
                new DemoSampleSource(7, ImageXamlSource, ImageCSharpSource),
                DemoSampleXaml.DeclarativeSource(8, "Fluence.Wpf.Samples.MetadataExample",
                    "<fluence:StackPanel HorizontalAlignment=\"Left\" Spacing=\"8\">\n" +
                    "    <fluence:ComboBox x:Name=\"MetadataSeparator\" AutomationProperties.Name=\"Metadata separator\" SelectedIndex=\"0\" SelectedValuePath=\"Tag\">\n" +
                    "        <ComboBoxItem Content=\"Bullet separator\" Tag=\" • \" />\n" +
                    "        <ComboBoxItem Content=\"Slash separator\" Tag=\" / \" />\n" +
                    "    </fluence:ComboBox>\n" +
                    "    <fluence:MetadataControl x:Name=\"ReportMetadata\" Separator=\"{Binding SelectedValue, ElementName=MetadataSeparator}\">\n" +
                    "        <fluence:MetadataItem Label=\"Quarterly report\" />\n" +
                    "        <fluence:MetadataItem Label=\"PDF\" AccessibleLabel=\"PDF document\" />\n" +
                    "        <fluence:MetadataItem Label=\"4 min\" AccessibleLabel=\"Four minutes to read\" />\n" +
                    "    </fluence:MetadataControl>\n" +
                    "</fluence:StackPanel>"));

            BoundListView.ItemsSource = _items;
            AddDemoItem("Release notes");
            AddDemoItem("Design tokens");
            AddDemoItem("Control states");
            NewItemBox.Text = NextExampleName();
        }

        private void AddItem_Click(object sender, RoutedEventArgs e)
        {
            string text = NewItemBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            AddDemoItem(text);
            NewItemBox.Text = NextExampleName();
            _ = NewItemBox.Focus();
        }

        private void NewItemBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key is Key.Enter)
            {
                AddItem_Click(sender, e);
                e.Handled = true;
            }
        }

        private void RemoveItem_Click(object sender, RoutedEventArgs e)
        {
            DemoItem[] selected = new DemoItem[BoundListView.SelectedItems.Count];
            BoundListView.SelectedItems.CopyTo(selected, 0);
            int pendingRemovals = selected.Length;
            if (pendingRemovals is 0)
            {
                return;
            }

            RemoveSelectedButton.IsEnabled = false;
            foreach (DemoItem item in selected)
            {
                BoundListView.AnimateRemove(item, () =>
                {
                    if (--pendingRemovals is 0)
                    {
                        RemoveSelectedButton.IsEnabled = true;
                    }
                });
            }
        }

        private void SelectionModeOption_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (BoundListView is null)
            {
                return;
            }

            BoundListView.SelectionMode = SelectionModeOption.SelectedIndex switch
            {
                1 => SelectionMode.Multiple,
                2 => SelectionMode.Extended,
                _ => SelectionMode.Single,
            };
        }

        private void ListBoxSelectionModeOption_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SelectionListBox is null)
            {
                return;
            }

            SelectionListBox.SelectionMode = ListBoxSelectionModeOption.SelectedIndex switch
            {
                1 => SelectionMode.Multiple,
                2 => SelectionMode.Extended,
                _ => SelectionMode.Single,
            };
        }

        private void SelectionListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ListBoxSelectionCountLabel is null)
            {
                return;
            }

            ListBoxSelectionCountLabel.Text = string.Format(
                CultureInfo.CurrentCulture,
                "Selected: {0} item(s)",
                SelectionListBox.SelectedItems.Count);
        }

        private void ListLayoutOption_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (BoundListView is null)
            {
                return;
            }

            BoundListView.ItemsLayout = ListLayoutOption.SelectedIndex is 1
                ? ListViewItemsLayout.Grid
                : ListViewItemsLayout.List;
        }

        private void BoundListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SelectionCountLabel is null)
            {
                return;
            }

            int selectedCount = BoundListView.SelectedItems.Count;
            SelectionCountLabel.Text = selectedCount switch
            {
                0 => "Selected: none",
                1 when BoundListView.SelectedItem is DemoItem item => string.Format(CultureInfo.CurrentCulture, "Selected: {0}", item.Name),
                _ => string.Format(CultureInfo.CurrentCulture, "Selected: {0} items", selectedCount),
            };
        }

        private void AddDemoItem(string name)
        {
            _items.Add(new DemoItem
            {
                Name = name,
                AddedAt = DateTime.Now.ToString("HH:mm:ss", CultureInfo.CurrentCulture),
            });
        }

        private string NextExampleName()
        {
            string name = "Example item " + _nextExampleNumber.ToString(CultureInfo.CurrentCulture);
            _nextExampleNumber++;
            return name;
        }
    }
}
