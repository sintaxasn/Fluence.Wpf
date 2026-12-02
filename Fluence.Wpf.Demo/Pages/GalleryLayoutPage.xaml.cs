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

using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Fluence.Wpf.Demo.Pages
{
    internal sealed partial class GalleryLayoutPage : Page
    {
        private static readonly string[] ProjectFileNames =
        [
            "Quarterly review.docx",
            "Launch metrics.xlsx",
            "Design notes.md",
            "Release checklist.txt",
            "Budget forecast.xlsx",
            "Team handbook.pdf",
        ];

        public GalleryLayoutPage()
        {
            InitializeComponent();
            VirtualGridSample.ItemsSource = Enumerable.Range(1, 10000);
            RefreshProjectFiles();
            ScrollItems.ItemsSource = Enumerable.Range(1, 60)
                .Select(static index => "Review item " + index.ToString("00", CultureInfo.InvariantCulture))
                .ToArray();
            DemoSamplePageWiring.Apply(
                (DependencyObject)Content,
                DemoSampleXaml.DeclarativeSource(1, "Fluence.Wpf.Samples.SettingsGroupExample",
                    "<fluence:Border\n" +
                    "    MaxWidth=\"720\"\n" +
                    "    Padding=\"16\"\n" +
                    "    Background=\"{DynamicResource CardBackgroundFillColorSecondaryBrush}\"\n" +
                    "    BorderBrush=\"{DynamicResource CardStrokeColorDefaultBrush}\"\n" +
                    "    BorderThickness=\"1\"\n" +
                    "    CornerRadius=\"8\">\n" +
                    "    <fluence:StackPanel Spacing=\"12\">\n" +
                    "        <TextBlock FontWeight=\"SemiBold\" Text=\"Workspace preferences\" />\n" +
                    "        <TextBlock Foreground=\"{DynamicResource TextFillColorSecondaryBrush}\" Text=\"Keep the project in sync and choose which updates appear in your workspace.\" TextWrapping=\"Wrap\" />\n" +
                    "        <fluence:Separator />\n" +
                    "        <fluence:DockPanel LastChildFill=\"True\" Spacing=\"12\">\n" +
                    "            <fluence:ToggleSwitch DockPanel.Dock=\"Right\" IsChecked=\"True\" AutomationProperties.Name=\"Sync project files\" />\n" +
                    "            <fluence:StackPanel Spacing=\"4\">\n" +
                    "                <TextBlock FontWeight=\"SemiBold\" Text=\"Sync project files\" />\n" +
                    "                <TextBlock Foreground=\"{DynamicResource TextFillColorSecondaryBrush}\" Text=\"Keep changes available across devices.\" TextWrapping=\"Wrap\" />\n" +
                    "            </fluence:StackPanel>\n" +
                    "        </fluence:DockPanel>\n" +
                    "        <fluence:Separator />\n" +
                    "        <fluence:DockPanel LastChildFill=\"True\" Spacing=\"12\">\n" +
                    "            <fluence:ToggleSwitch DockPanel.Dock=\"Right\" IsChecked=\"False\" AutomationProperties.Name=\"Show activity alerts\" />\n" +
                    "            <fluence:StackPanel Spacing=\"4\">\n" +
                    "                <TextBlock FontWeight=\"SemiBold\" Text=\"Activity alerts\" />\n" +
                    "                <TextBlock Foreground=\"{DynamicResource TextFillColorSecondaryBrush}\" Text=\"Notify me when a teammate edits a file.\" TextWrapping=\"Wrap\" />\n" +
                    "            </fluence:StackPanel>\n" +
                    "        </fluence:DockPanel>\n" +
                    "    </fluence:StackPanel>\n" +
                    "</fluence:Border>"),
                new DemoSampleSource(2,
                    DemoSampleXaml.UserControl("Fluence.Wpf.Samples.ProjectToolbarExample",
                    "    <fluence:StackPanel MaxWidth=\"720\" Spacing=\"10\">\n" +
                    "        <TextBlock FontWeight=\"SemiBold\" Text=\"Project files\" />\n" +
                    "        <TextBlock Foreground=\"{DynamicResource TextFillColorSecondaryBrush}\" Text=\"Search the files in this workspace. The clear action stays pinned at the right edge.\" TextWrapping=\"Wrap\" />\n" +
                    "        <fluence:DockPanel LastChildFill=\"True\" Spacing=\"12\">\n" +
                    "            <fluence:Button x:Name=\"ClearProjectSearchButton\" DockPanel.Dock=\"Right\" Content=\"Clear search\" Click=\"ClearProjectSearch_Click\" />\n" +
                    "            <fluence:TextBox x:Name=\"ProjectSearch\" TextChanged=\"ProjectSearch_TextChanged\" AutomationProperties.Name=\"Search project files\" />\n" +
                    "        </fluence:DockPanel>\n" +
                    "        <fluence:ListView x:Name=\"ProjectFiles\" Height=\"150\" AutomationProperties.Name=\"Matching project files\" />\n" +
                    "    </fluence:StackPanel>\n"),
                    "using System.Globalization;\nusing System.Linq;\nusing System.Windows;\nusing System.Windows.Controls;\n\nnamespace Fluence.Wpf.Samples\n{\n    public partial class ProjectToolbarExample : UserControl\n    {\n        private static readonly string[] FileNames = new[]\n        {\n            \"Quarterly review.docx\",\n            \"Launch metrics.xlsx\",\n            \"Design notes.md\",\n            \"Release checklist.txt\",\n            \"Budget forecast.xlsx\",\n            \"Team handbook.pdf\",\n        };\n\n        public ProjectToolbarExample()\n        {\n            InitializeComponent();\n            RefreshProjectFiles();\n        }\n\n        private void ProjectSearch_TextChanged(object sender, TextChangedEventArgs e)\n        {\n            RefreshProjectFiles();\n        }\n\n        private void ClearProjectSearch_Click(object sender, RoutedEventArgs e)\n        {\n            ProjectSearch.Clear();\n        }\n\n        private void RefreshProjectFiles()\n        {\n            if (ProjectSearch is null || ProjectFiles is null)\n            {\n                return;\n            }\n\n            string query = ProjectSearch.Text;\n            ProjectFiles.ItemsSource = FileNames\n                .Where(file => CultureInfo.InvariantCulture.CompareInfo.IndexOf(file, query, CompareOptions.IgnoreCase) >= 0)\n                .ToArray();\n        }\n    }\n}\n"),
                DemoSampleXaml.DeclarativeSource(3, "Fluence.Wpf.Samples.AdvancedSettingsExample",
                    "<fluence:Expander x:Name=\"AdvancedOptionsExpander\" MaxWidth=\"720\" Header=\"Advanced report options\">\n" +
                    "    <fluence:StackPanel Margin=\"0,16,0,0\" Spacing=\"12\">\n" +
                    "        <TextBlock Foreground=\"{DynamicResource TextFillColorSecondaryBrush}\" Text=\"Choose what the next report includes.\" TextWrapping=\"Wrap\" />\n" +
                    "        <fluence:DockPanel LastChildFill=\"True\" Spacing=\"12\">\n" +
                    "            <fluence:ToggleSwitch DockPanel.Dock=\"Right\" IsChecked=\"False\" AutomationProperties.Name=\"Include archived work\" />\n" +
                    "            <TextBlock VerticalAlignment=\"Center\" Text=\"Include archived work\" TextWrapping=\"Wrap\" />\n" +
                    "        </fluence:DockPanel>\n" +
                    "        <fluence:DockPanel LastChildFill=\"True\" Spacing=\"12\">\n" +
                    "            <fluence:ToggleSwitch DockPanel.Dock=\"Right\" IsChecked=\"True\" AutomationProperties.Name=\"Show owner names\" />\n" +
                    "            <TextBlock VerticalAlignment=\"Center\" Text=\"Show owner names\" TextWrapping=\"Wrap\" />\n" +
                    "        </fluence:DockPanel>\n" +
                    "        <TextBlock FontWeight=\"SemiBold\" Text=\"Default time range\" />\n" +
                    "        <fluence:ComboBox Width=\"230\" HorizontalAlignment=\"Left\" SelectedIndex=\"0\" AutomationProperties.Name=\"Default time range\">\n" +
                    "            <ComboBoxItem Content=\"Last 30 days\" />\n" +
                    "            <ComboBoxItem Content=\"Last 90 days\" />\n" +
                    "            <ComboBoxItem Content=\"This year\" />\n" +
                    "        </fluence:ComboBox>\n" +
                    "    </fluence:StackPanel>\n" +
                    "</fluence:Expander>"),
                new DemoSampleSource(4,
                    DemoSampleXaml.UserControl("Fluence.Wpf.Samples.LongListExample",
                        "    <fluence:SmoothScrollViewer\n" +
                        "        x:Name=\"DemoLongList\"\n" +
                        "        Height=\"220\"\n" +
                        "        HorizontalScrollBarVisibility=\"Disabled\"\n" +
                        "        VerticalScrollBarVisibility=\"Visible\">\n" +
                        "        <ItemsControl x:Name=\"ScrollItems\">\n" +
                        "            <ItemsControl.ItemTemplate>\n" +
                        "                <DataTemplate>\n" +
                        "                    <TextBlock Margin=\"0,4\" Text=\"{Binding}\" />\n" +
                        "                </DataTemplate>\n" +
                        "            </ItemsControl.ItemTemplate>\n" +
                        "        </ItemsControl>\n" +
                        "    </fluence:SmoothScrollViewer>" + "\n"),
                    "using System.Globalization;\nusing System.Linq;\nusing System.Windows.Controls;\n\nnamespace Fluence.Wpf.Samples\n{\n    public partial class LongListExample : UserControl\n    {\n        public LongListExample()\n        {\n            InitializeComponent();\n            ScrollItems.ItemsSource = Enumerable.Range(1, 60)\n                .Select(index => \"Review item \" + index.ToString(\"00\", CultureInfo.InvariantCulture))\n                .ToArray();\n        }\n    }\n}\n"),
                DemoSampleXaml.DeclarativeSource(5, "Fluence.Wpf.Samples.GridSplitterExample",
                    "<Grid MaxWidth=\"720\" Height=\"250\">\n" +
                    "    <Grid.ColumnDefinitions>\n" +
                    "        <ColumnDefinition Width=\"*\" MinWidth=\"150\" />\n" +
                    "        <ColumnDefinition Width=\"Auto\" />\n" +
                    "        <ColumnDefinition Width=\"*\" MinWidth=\"150\" />\n" +
                    "    </Grid.ColumnDefinitions>\n" +
                    "    <Border Padding=\"16\" Background=\"{DynamicResource CardBackgroundFillColorSecondaryBrush}\"\n" +
                    "        BorderBrush=\"{DynamicResource CardStrokeColorDefaultBrush}\" BorderThickness=\"1\" CornerRadius=\"8\">\n" +
                    "        <fluence:StackPanel Spacing=\"10\">\n" +
                    "            <TextBlock FontWeight=\"SemiBold\" Text=\"Files\" />\n" +
                    "            <TextBlock Text=\"Quarterly review.docx\" TextTrimming=\"CharacterEllipsis\" />\n" +
                    "            <TextBlock Text=\"Launch metrics.xlsx\" TextTrimming=\"CharacterEllipsis\" />\n" +
                    "            <TextBlock Text=\"Design notes.md\" TextTrimming=\"CharacterEllipsis\" />\n" +
                    "        </fluence:StackPanel>\n" +
                    "    </Border>\n" +
                    "    <GridSplitter Grid.Column=\"1\" Width=\"8\" HorizontalAlignment=\"Center\" VerticalAlignment=\"Stretch\" ResizeDirection=\"Columns\"\n" +
                    "        ResizeBehavior=\"PreviousAndNext\" ShowsPreview=\"True\" Style=\"{DynamicResource FluentGridSplitterStyle}\" />\n" +
                    "    <Border Grid.Column=\"2\" Padding=\"16\" Background=\"{DynamicResource CardBackgroundFillColorSecondaryBrush}\"\n" +
                    "        BorderBrush=\"{DynamicResource CardStrokeColorDefaultBrush}\" BorderThickness=\"1\" CornerRadius=\"8\">\n" +
                    "        <fluence:StackPanel Spacing=\"10\">\n" +
                    "            <TextBlock FontWeight=\"SemiBold\" Text=\"Details\" />\n" +
                    "            <TextBlock Text=\"Quarterly review\" TextWrapping=\"Wrap\" />\n" +
                    "            <TextBlock Text=\"Edited 12 minutes ago\" Foreground=\"{DynamicResource TextFillColorSecondaryBrush}\" TextWrapping=\"Wrap\" />\n" +
                    "            <fluence:Button HorizontalAlignment=\"Left\" Content=\"Open file\" />\n" +
                    "        </fluence:StackPanel>\n" +
                    "    </Border>\n" +
                    "</Grid>"),
                DemoSampleXaml.DeclarativeSource(6, "Fluence.Wpf.Samples.PropertySizerExample",
                    "<Grid HorizontalAlignment=\"Left\">\n" +
                    "    <Grid.ColumnDefinitions>\n" +
                    "        <ColumnDefinition Width=\"Auto\" />\n" +
                    "        <ColumnDefinition Width=\"Auto\" />\n" +
                    "    </Grid.ColumnDefinitions>\n" +
                    "    <fluence:PropertySizer x:Name=\"PreviewSizer\" Grid.Column=\"1\" Width=\"12\" Orientation=\"Horizontal\" Minimum=\"110\" Maximum=\"280\" Value=\"170\" AutomationProperties.Name=\"Preview width\" />\n" +
                    "    <fluence:Card Width=\"{Binding Value, ElementName=PreviewSizer}\" Padding=\"10\">\n" +
                    "        <TextBlock Text=\"{Binding Value, ElementName=PreviewSizer, StringFormat='Width {0:0} DIPs'}\" TextWrapping=\"Wrap\" />\n" +
                    "    </fluence:Card>\n" +
                    "</Grid>"),
                new DemoSampleSource(
                    7,
                    DemoSampleXaml.UserControl("Fluence.Wpf.Samples.VirtualGridExample",
                        "    <fluence:ListView x:Name=\"VirtualGridSample\" Height=\"150\" MaxWidth=\"420\" ScrollViewer.CanContentScroll=\"True\">\n" +
                        "        <fluence:ListView.ItemsPanel>\n" +
                        "            <ItemsPanelTemplate>\n" +
                        "                <fluence:VirtualizingUniformGrid ItemWidth=\"126\" ItemHeight=\"38\" />\n" +
                        "            </ItemsPanelTemplate>\n" +
                        "        </fluence:ListView.ItemsPanel>\n" +
                        "    </fluence:ListView>\n"),
                    "using System.Linq;\n" +
                    "using System.Windows.Controls;\n" +
                    "\n" +
                    "namespace Fluence.Wpf.Samples\n" +
                    "{\n" +
                    "    public partial class VirtualGridExample : UserControl\n" +
                    "    {\n" +
                    "        public VirtualGridExample()\n" +
                    "        {\n" +
                    "            InitializeComponent();\n" +
                    "            VirtualGridSample.ItemsSource = Enumerable.Range(1, 10000);\n" +
                    "        }\n" +
                    "    }\n" +
                    "}"),
                DemoSampleXaml.DeclarativeSource(8, "Fluence.Wpf.Samples.StaggeredPanelExample",
                    "<fluence:StaggeredPanel MaxWidth=\"620\" ColumnSpacing=\"10\" DesiredColumnWidth=\"150\" RowSpacing=\"10\">\n" +
                    "    <fluence:Card Height=\"62\"><TextBlock Text=\"Planning\" /></fluence:Card>\n" +
                    "    <fluence:Card Height=\"110\"><TextBlock Text=\"Research\" /></fluence:Card>\n" +
                    "    <fluence:Card Height=\"82\"><TextBlock Text=\"Design\" /></fluence:Card>\n" +
                    "    <fluence:Card Height=\"74\"><TextBlock Text=\"Review\" /></fluence:Card>\n" +
                    "    <fluence:Card Height=\"96\"><TextBlock Text=\"Build\" /></fluence:Card>\n" +
                    "    <fluence:Card Height=\"68\"><TextBlock Text=\"Test\" /></fluence:Card>\n" +
                    "    <fluence:Card Height=\"105\"><TextBlock Text=\"Launch\" /></fluence:Card>\n" +
                    "    <fluence:Card Height=\"78\"><TextBlock Text=\"Monitor\" /></fluence:Card>\n" +
                    "    <fluence:Card Height=\"92\"><TextBlock Text=\"Measure\" /></fluence:Card>\n" +
                    "    <fluence:Card Height=\"70\"><TextBlock Text=\"Support\" /></fluence:Card>\n" +
                    "    <fluence:Card Height=\"104\"><TextBlock Text=\"Iterate\" /></fluence:Card>\n" +
                    "    <fluence:Card Height=\"86\"><TextBlock Text=\"Archive\" /></fluence:Card>\n" +
                    "</fluence:StaggeredPanel>"),
                DemoSampleXaml.DeclarativeSource(9, "Fluence.Wpf.Samples.SpacedWrapPanelExample",
                    "<fluence:SpacedWrapPanel MaxWidth=\"520\" HorizontalAlignment=\"Left\" HorizontalSpacing=\"10\" VerticalSpacing=\"10\" Padding=\"4\" StretchMode=\"Last\">\n" +
                    "    <fluence:Card MinWidth=\"110\" Padding=\"8\">\n" +
                    "        <TextBlock Text=\"North\" />\n" +
                    "    </fluence:Card>\n" +
                    "    <fluence:Card MinWidth=\"105\" Padding=\"8\">\n" +
                    "        <TextBlock Text=\"East\" />\n" +
                    "    </fluence:Card>\n" +
                    "    <fluence:Card MinWidth=\"90\" Padding=\"8\">\n" +
                    "        <TextBlock Text=\"South\" />\n" +
                    "    </fluence:Card>\n" +
                    "    <fluence:Card MinWidth=\"95\" Padding=\"8\">\n" +
                    "        <TextBlock Text=\"West\" />\n" +
                    "    </fluence:Card>\n" +
                    "    <fluence:Card MinWidth=\"115\" Padding=\"8\"><TextBlock Text=\"Central\" /></fluence:Card>\n" +
                    "    <fluence:Card MinWidth=\"100\" Padding=\"8\"><TextBlock Text=\"Coastal\" /></fluence:Card>\n" +
                    "    <fluence:Card MinWidth=\"125\" Padding=\"8\"><TextBlock Text=\"Mountain\" /></fluence:Card>\n" +
                    "    <fluence:Card MinWidth=\"105\" Padding=\"8\"><TextBlock Text=\"Remote\" /></fluence:Card>\n" +
                    "</fluence:SpacedWrapPanel>"),
                DemoSampleXaml.DeclarativeSource(10, "Fluence.Wpf.Samples.RelativePanelExample",
                    "<fluence:RelativePanel Height=\"220\" MaxWidth=\"620\">\n" +
                    "    <fluence:Card x:Name=\"RelativeAnchor\" MinWidth=\"155\" Padding=\"8\" fluence:RelativePanel.AlignLeftWithPanel=\"True\" fluence:RelativePanel.AlignTopWithPanel=\"True\">\n" +
                    "        <fluence:StackPanel Spacing=\"4\">\n" +
                    "            <TextBlock FontWeight=\"SemiBold\" Text=\"Project\" />\n" +
                    "            <TextBlock Text=\"Quarterly review\" TextTrimming=\"CharacterEllipsis\" />\n" +
                    "        </fluence:StackPanel>\n" +
                    "    </fluence:Card>\n" +
                    "    <fluence:Card x:Name=\"RelativeDetails\" MinWidth=\"175\" Padding=\"8\" Margin=\"8,0,0,0\" fluence:RelativePanel.RightOf=\"{Binding ElementName=RelativeAnchor}\" fluence:RelativePanel.AlignTopWith=\"{Binding ElementName=RelativeAnchor}\">\n" +
                    "        <fluence:StackPanel Spacing=\"4\">\n" +
                    "            <TextBlock FontWeight=\"SemiBold\" Text=\"Owner\" />\n" +
                    "            <TextBlock Text=\"Morgan Chen\" />\n" +
                    "        </fluence:StackPanel>\n" +
                    "    </fluence:Card>\n" +
                    "    <fluence:Card Padding=\"8\" fluence:RelativePanel.Below=\"{Binding ElementName=RelativeAnchor}\" fluence:RelativePanel.AlignLeftWith=\"{Binding ElementName=RelativeAnchor}\">\n" +
                    "        <fluence:StackPanel Spacing=\"4\">\n" +
                    "            <TextBlock Text=\"Notifications\" />\n" +
                    "            <fluence:ToggleSwitch IsChecked=\"True\" AutomationProperties.Name=\"Notifications\" />\n" +
                    "        </fluence:StackPanel>\n" +
                    "    </fluence:Card>\n" +
                    "    <fluence:Card Padding=\"8\" fluence:RelativePanel.Below=\"{Binding ElementName=RelativeDetails}\" fluence:RelativePanel.AlignLeftWith=\"{Binding ElementName=RelativeDetails}\">\n" +
                    "        <fluence:Expander x:Name=\"RelativeDetailsExpander\" Header=\"Project details\">\n" +
                    "            <TextBlock Text=\"Next review: Friday\" />\n" +
                    "        </fluence:Expander>\n" +
                    "    </fluence:Card>\n" +
                    "</fluence:RelativePanel>"),
                DemoSampleXaml.DeclarativeSource(11, "Fluence.Wpf.Samples.SwitchPresenterExample",
                    "<fluence:StackPanel HorizontalAlignment=\"Left\" Spacing=\"8\">\n" +
                    "    <fluence:ComboBox x:Name=\"ReportView\" AutomationProperties.Name=\"Report view\" SelectedIndex=\"0\" SelectedValuePath=\"Content\">\n" +
                    "        <ComboBoxItem Content=\"Summary\" />\n" +
                    "        <ComboBoxItem Content=\"Details\" />\n" +
                    "    </fluence:ComboBox>\n" +
                    "    <fluence:SwitchPresenter x:Name=\"ReportPresenter\" Value=\"{Binding SelectedValue, ElementName=ReportView}\">\n" +
                    "        <fluence:SwitchCase Value=\"Summary\" Content=\"3 reports ready to review\" />\n" +
                    "        <fluence:SwitchCase Value=\"Details\" Content=\"2 approved reports and 1 draft\" />\n" +
                    "    </fluence:SwitchPresenter>\n" +
                    "</fluence:StackPanel>"));
        }

        private void ProjectSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            RefreshProjectFiles();
        }

        private void ClearProjectSearch_Click(object sender, RoutedEventArgs e)
        {
            ProjectSearch.Clear();
        }

        private void RefreshProjectFiles()
        {
            if (ProjectSearch is null || ProjectFiles is null)
            {
                return;
            }

            string query = ProjectSearch.Text;
            ProjectFiles.ItemsSource = ProjectFileNames
                .Where(file => CultureInfo.InvariantCulture.CompareInfo.IndexOf(file, query, CompareOptions.IgnoreCase) >= 0)
                .ToArray();
        }
    }
}
