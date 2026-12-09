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

using System.Windows;
using System.Windows.Controls;

namespace Fluence.Wpf.Demo.Pages
{
    internal sealed partial class GalleryNavigationPage : Page
    {
        private static readonly string LeftNavigationViewXamlSource = DemoSampleXaml.UserControl(
            "Fluence.Wpf.Demo.Pages.Navigation.LeftNavigationView",
            "    <Border Height=\"320\">\n" +
            "        <fluence:NavigationView\n" +
            "            x:Name=\"LeftNavigationDemo\"\n" +
            "            IsPaneOpen=\"False\"\n" +
            "            ItemInvoked=\"NavigationDemo_ItemInvoked\"\n" +
            "            PaneDisplayMode=\"Left\">\n" +
            "            <fluence:NavigationView.PaneHeader>\n" +
            "                <TextBlock\n" +
            "                    Margin=\"12,8\"\n" +
            "                    Foreground=\"{DynamicResource TextFillColorSecondaryBrush}\"\n" +
            "                    Text=\"Navigation\" />\n" +
            "            </fluence:NavigationView.PaneHeader>\n" +
            "            <fluence:NavigationViewItem\n" +
            "                x:Name=\"LeftNavigationHomeItem\"\n" +
            "                Content=\"Home\"\n" +
            "                IsSelected=\"True\">\n" +
            "                <fluence:NavigationViewItem.Icon>\n" +
            "                    <fluence:FontIcon Glyph=\"&#xE80F;\" IconFontSize=\"16\" />\n" +
            "                </fluence:NavigationViewItem.Icon>\n" +
            "            </fluence:NavigationViewItem>\n" +
            "            <fluence:NavigationViewItemHeader Content=\"Workspace\" />\n" +
            "            <fluence:NavigationViewItem Content=\"Files\">\n" +
            "                <fluence:NavigationViewItem.Icon>\n" +
            "                    <fluence:FontIcon Glyph=\"&#xE8B7;\" IconFontSize=\"16\" />\n" +
            "                </fluence:NavigationViewItem.Icon>\n" +
            "                <fluence:NavigationViewItem.InfoBadge>\n" +
            "                    <fluence:InfoBadge Value=\"12\" />\n" +
            "                </fluence:NavigationViewItem.InfoBadge>\n" +
            "            </fluence:NavigationViewItem>\n" +
            "            <fluence:NavigationViewItemSeparator />\n" +
            "            <fluence:NavigationViewItem Content=\"Reports\">\n" +
            "                <fluence:NavigationViewItem.Icon>\n" +
            "                    <fluence:FontIcon Glyph=\"&#xE9D9;\" IconFontSize=\"16\" />\n" +
            "                </fluence:NavigationViewItem.Icon>\n" +
            "                <fluence:NavigationViewItem.InfoBadge>\n" +
            "                    <fluence:InfoBadge BadgeStyle=\"{x:Static fluence:InfoBadgeStyle.Critical}\" Value=\"2\" />\n" +
            "                </fluence:NavigationViewItem.InfoBadge>\n" +
            "            </fluence:NavigationViewItem>\n" +
            "        </fluence:NavigationView>\n" +
            "    </Border>\n");

        private const string LeftNavigationViewCSharpSource =
            "using System.Windows;\n" +
            "using System.Windows.Controls;\n" +
            "using Fluence.Wpf;\n" +
            "\n" +
            "namespace Fluence.Wpf.Demo.Pages.Navigation\n" +
            "{\n" +
            "    public partial class LeftNavigationView : UserControl\n" +
            "    {\n" +
            "        public LeftNavigationView()\n" +
            "        {\n" +
            "            InitializeComponent();\n" +
            "            LeftNavigationDemo.SelectedItem = LeftNavigationHomeItem;\n" +
            "            SetViewContent(\"Home\");\n" +
            "        }\n" +
            "\n" +
            "        private void NavigationDemo_ItemInvoked(object sender, NavigationViewItemInvokedEventArgs e)\n" +
            "        {\n" +
            "            SetViewContent(e.InvokedItemContainer?.Content as string ?? string.Empty);\n" +
            "        }\n" +
            "\n" +
            "        private void SetViewContent(string title)\n" +
            "        {\n" +
            "            TextBlock titleBlock = new() { Margin = new Thickness(20), Text = title };\n" +
            "            titleBlock.SetResourceReference(TextBlock.ForegroundProperty, \"TextFillColorPrimaryBrush\");\n" +
            "            if (title != \"Home\")\n" +
            "            {\n" +
            "                LeftNavigationDemo.Content = titleBlock;\n" +
            "                return;\n" +
            "            }\n" +
            "\n" +
            "            StackPanel panel = new() { Margin = new Thickness(20) };\n" +
            "            titleBlock.Margin = new Thickness(0);\n" +
            "            titleBlock.FontSize = 18;\n" +
            "            titleBlock.FontWeight = FontWeights.SemiBold;\n" +
            "            panel.Children.Add(titleBlock);\n" +
            "            TextBlock description = new()\n" +
            "            {\n" +
            "                Margin = new Thickness(0, 6, 0, 0),\n" +
            "                Text = \"A persistent left pane keeps destinations available while content changes.\",\n" +
            "                TextWrapping = TextWrapping.Wrap,\n" +
            "            };\n" +
            "            description.SetResourceReference(TextBlock.ForegroundProperty, \"TextFillColorSecondaryBrush\");\n" +
            "            panel.Children.Add(description);\n" +
            "            LeftNavigationDemo.Content = panel;\n" +
            "        }\n" +
            "    }\n" +
            "}\n";

        private static readonly string TopNavigationViewXamlSource = DemoSampleXaml.UserControl(
            "Fluence.Wpf.Demo.Pages.Navigation.TopNavigationView",
                                                           "    <Border\n" +
                                                           "        Height=\"240\">\n" +
                                                           "        <fluence:NavigationView\n" +
                                                           "            Header=\"Insights\"\n" +
                                                           "            PaneDisplayMode=\"Top\">\n" +
                                                           "            <fluence:NavigationViewItem\n" +
                                                           "                Content=\"Overview\"\n" +
                                                           "                IsSelected=\"True\">\n" +
                                                           "                <fluence:NavigationViewItem.Icon>\n" +
                                                           "                    <fluence:FontIcon Glyph=\"&#xE9D2;\" IconFontSize=\"16\" />\n" +
                                                           "                </fluence:NavigationViewItem.Icon>\n" +
                                                           "            </fluence:NavigationViewItem>\n" +
                                                           "            <fluence:NavigationViewItem Content=\"Activity\">\n" +
                                                           "                <fluence:NavigationViewItem.Icon>\n" +
                                                           "                    <fluence:FontIcon Glyph=\"&#xE7F4;\" IconFontSize=\"16\" />\n" +
                                                           "                </fluence:NavigationViewItem.Icon>\n" +
                                                           "            </fluence:NavigationViewItem>\n" +
                                                           "            <fluence:NavigationViewItem Content=\"Settings\">\n" +
                                                           "                <fluence:NavigationViewItem.Icon>\n" +
                                                           "                    <fluence:FontIcon Glyph=\"&#xE713;\" IconFontSize=\"16\" />\n" +
                                                           "                </fluence:NavigationViewItem.Icon>\n" +
                                                           "            </fluence:NavigationViewItem>\n" +
                                                           "        </fluence:NavigationView>\n" +
                                                           "    </Border>\n");

        private const string TopNavigationViewCSharpSource = "using System.Windows.Controls;\n" +
                                                             "\n" +
                                                             "namespace Fluence.Wpf.Demo.Pages.Navigation\n" +
                                                             "{\n" +
                                                             "    public partial class TopNavigationView : UserControl\n" +
                                                             "    {\n" +
                                                             "        public TopNavigationView()\n" +
                                                             "        {\n" +
                                                             "            InitializeComponent();\n" +
                                                             "        }\n" +
                                                             "    }\n" +
                                                             "}\n";
        private static readonly string CompactNavigationViewXamlSource = DemoSampleXaml.UserControl(
            "Fluence.Wpf.Demo.Pages.Navigation.CompactNavigationView",
                                                               "    <StackPanel>\n" +
                                                               "        <Border\n" +
                                                               "            Height=\"300\"\n" +
                                                               "            Margin=\"0,0,0,12\"\n" +
                                                               "            BorderBrush=\"{DynamicResource CardStrokeColorDefaultBrush}\"\n" +
                                                               "            BorderThickness=\"1\">\n" +
                                                               "            <fluence:NavigationView\n" +
                                                               "                x:Name=\"CompactNavigationDemo\"\n" +
                                                               "                IsBackButtonVisible=\"True\"\n" +
                                                               "                IsBackEnabled=\"{Binding IsChecked, ElementName=BackEnabledToggle}\"\n" +
                                                               "                IsPaneToggleButtonVisible=\"True\"\n" +
                                                               "                IsPaneOpen=\"False\"\n" +
                                                               "                PaneDisplayMode=\"LeftCompact\">\n" +
                                                               "                <fluence:NavigationView.PaneFooter>\n" +
                                                               "                    <fluence:NavigationViewItem Content=\"Settings\">\n" +
                                                               "                        <fluence:NavigationViewItem.Icon>\n" +
                                                               "                            <fluence:FontIcon Glyph=\"&#xE713;\" IconFontSize=\"16\" />\n" +
                                                               "                        </fluence:NavigationViewItem.Icon>\n" +
                                                               "                    </fluence:NavigationViewItem>\n" +
                                                               "                </fluence:NavigationView.PaneFooter>\n" +
                                                               "                <fluence:NavigationViewItem\n" +
                                                               "                    Content=\"Dashboard\"\n" +
                                                               "                    IsSelected=\"True\">\n" +
                                                               "                    <fluence:NavigationViewItem.Icon>\n" +
                                                               "                        <fluence:FontIcon Glyph=\"&#xE80F;\" IconFontSize=\"16\" />\n" +
                                                               "                    </fluence:NavigationViewItem.Icon>\n" +
                                                               "                </fluence:NavigationViewItem>\n" +
                                                               "                <fluence:NavigationViewItem Content=\"Messages\">\n" +
                                                               "                    <fluence:NavigationViewItem.Icon>\n" +
                                                               "                        <fluence:FontIcon Glyph=\"&#xE8BD;\" IconFontSize=\"16\" />\n" +
                                                               "                    </fluence:NavigationViewItem.Icon>\n" +
                                                               "                </fluence:NavigationViewItem>\n" +
                                                               "            </fluence:NavigationView>\n" +
                                                               "        </Border>\n" +
                                                               "            <fluence:CheckBox\n" +
                                                               "                x:Name=\"BackEnabledToggle\"\n" +
                                                               "                Content=\"Back enabled\"\n" +
                                                               "                IsChecked=\"False\" />\n" +
                                                               "    </StackPanel>\n");

        private const string CompactNavigationViewCSharpSource = "using System.Windows.Controls;\n" +
                                                                 "\n" +
                                                                 "namespace Fluence.Wpf.Demo.Pages.Navigation\n" +
                                                                 "{\n" +
                                                                 "    public partial class CompactNavigationView : UserControl\n" +
                                                                 "    {\n" +
                                                                 "        public CompactNavigationView()\n" +
                                                                 "        {\n" +
                                                                 "            InitializeComponent();\n" +
                                                                 "        }\n" +
                                                                 "    }\n" +
                                                                 "}\n";
        private static readonly string BreadcrumbBarXamlSource = DemoSampleXaml.UserControl(
            "Fluence.Wpf.Demo.Pages.Navigation.BreadcrumbTrail",
                                                       "    <fluence:BreadcrumbBar x:Name=\"Trail\" ItemClicked=\"Trail_ItemClicked\" />\n");

        private const string BreadcrumbBarCSharpSource = "using System.Collections.ObjectModel;\n" +
                                                         "using System.Windows.Controls;\n" +
                                                         "using Fluence.Wpf;\n" +
                                                         "\n" +
                                                         "namespace Fluence.Wpf.Demo.Pages.Navigation\n" +
                                                         "{\n" +
                                                         "    public partial class BreadcrumbTrail : UserControl\n" +
                                                         "    {\n" +
                                                         "        private readonly ObservableCollection<string> _path =\n" +
                                                         "            [\"Home\", \"Documents\", \"Design\", \"Specs\"];\n" +
                                                         "\n" +
                                                         "        public BreadcrumbTrail()\n" +
                                                         "        {\n" +
                                                         "            InitializeComponent();\n" +
                                                         "            Trail.ItemsSource = _path;\n" +
                                                         "        }\n" +
                                                         "\n" +
                                                         "        private void Trail_ItemClicked(object sender, BreadcrumbBarItemClickedEventArgs e)\n" +
                                                         "        {\n" +
                                                         "            // Trim the path back to the clicked crumb.\n" +
                                                         "            for (int i = _path.Count - 1; i > e.Index; i--)\n" +
                                                         "            {\n" +
                                                         "                _path.RemoveAt(i);\n" +
                                                         "            }\n" +
                                                         "        }\n" +
                                                         "    }\n" +
                                                         "}\n";

        private readonly System.Collections.ObjectModel.ObservableCollection<string> _breadcrumbPath =
            ["Home", "Documents", "Design", "Specs"];

        /// <summary>
        /// The SelectorBar section the sample presenter is showing, so the next selection knows
        /// which way to slide.
        /// </summary>
        private int _selectedSectionIndex;

        public GalleryNavigationPage()
        {
            InitializeComponent();

            DemoSamplePageWiring.Apply(
                (DependencyObject)Content,
                new DemoSampleSource(1, LeftNavigationViewXamlSource, LeftNavigationViewCSharpSource),
                new DemoSampleSource(2, TopNavigationViewXamlSource, TopNavigationViewCSharpSource),
                new DemoSampleSource(3, CompactNavigationViewXamlSource, CompactNavigationViewCSharpSource),
                new DemoSampleSource(4, BreadcrumbBarXamlSource, BreadcrumbBarCSharpSource),
                new DemoSampleSource(5, PipsPagerXamlSource, PipsPagerCSharpSource),
                new DemoSampleSource(6, SelectorBarXamlSource, SelectorBarCSharpSource),
                new DemoSampleSource(
                    7,
                    DemoSampleXaml.UserControl("Fluence.Wpf.Samples.SplitViewExample",
                        "    <fluence:StackPanel MaxWidth=\"720\" Spacing=\"12\">\n" +
                        "        <fluence:ToggleSwitch x:Name=\"PaneOpenToggle\" HorizontalAlignment=\"Left\" HeaderContent=\"Project pane\" OffContent=\"Closed\" OnContent=\"Open\" AutomationProperties.Name=\"Project pane\" />\n" +
                        "        <fluence:SplitView x:Name=\"ProjectSplitView\" Height=\"250\" DisplayMode=\"Overlay\" OpenPaneLength=\"235\"\n" +
                        "            IsPaneOpen=\"{Binding IsChecked, ElementName=PaneOpenToggle, Mode=TwoWay}\">\n" +
                        "            <fluence:SplitView.Pane>\n" +
                        "                <fluence:StackPanel Margin=\"18\" Spacing=\"10\">\n" +
                        "                    <TextBlock FontWeight=\"SemiBold\" Text=\"Project navigation\" />\n" +
                        "                    <TextBlock Text=\"Overview\" />\n" +
                        "                    <TextBlock Text=\"Files\" />\n" +
                        "                    <TextBlock Text=\"Activity\" />\n" +
                        "                    <fluence:Button x:Name=\"CloseProjectPaneButton\" HorizontalAlignment=\"Left\" Content=\"Close pane\" Click=\"CloseProjectPane_Click\" />\n" +
                        "                </fluence:StackPanel>\n" +
                        "            </fluence:SplitView.Pane>\n" +
                        "            <Border Padding=\"12\" Background=\"{DynamicResource CardBackgroundFillColorSecondaryBrush}\"\n" +
                        "                BorderBrush=\"{DynamicResource CardStrokeColorDefaultBrush}\" BorderThickness=\"1\" CornerRadius=\"8\">\n" +
                        "                <fluence:StackPanel Spacing=\"10\">\n" +
                        "                    <TextBlock FontWeight=\"SemiBold\" Text=\"Quarterly review\" />\n" +
                        "                    <TextBlock Text=\"A project workspace with a navigation pane, summary and actions.\" TextWrapping=\"Wrap\" />\n" +
                        "                    <fluence:StackPanel Orientation=\"Horizontal\" Spacing=\"12\">\n" +
                        "                        <fluence:Card Padding=\"12\">\n" +
                        "                            <TextBlock Text=\"12 files\" />\n" +
                        "                        </fluence:Card>\n" +
                        "                        <fluence:Card Padding=\"12\">\n" +
                        "                            <TextBlock Text=\"4 collaborators\" />\n" +
                        "                        </fluence:Card>\n" +
                        "                    </fluence:StackPanel>\n" +
                        "                    <fluence:Expander x:Name=\"ProjectDetailsExpander\" Header=\"Project details\">\n" +
                        "                        <TextBlock Text=\"Next review: Friday\" />\n" +
                        "                    </fluence:Expander>\n" +
                        "                </fluence:StackPanel>\n" +
                        "            </Border>\n" +
                        "        </fluence:SplitView>\n" +
                        "    </fluence:StackPanel>" + "\n"),
                    "using System.Windows;\nusing System.Windows.Controls;\n\nnamespace Fluence.Wpf.Samples\n{\n    public partial class SplitViewExample : UserControl\n    {\n        public SplitViewExample()\n        {\n            InitializeComponent();\n        }\n\n        private void CloseProjectPane_Click(object sender, RoutedEventArgs e)\n        {\n            ProjectSplitView.SetCurrentValue(Fluence.Wpf.Controls.SplitView.IsPaneOpenProperty, value: false);\n        }\n    }\n}\n"));

            DemoBreadcrumbBar.ItemsSource = _breadcrumbPath;

            Loaded += GalleryNavigationPage_Loaded;
        }

        private static readonly string PipsPagerXamlSource = DemoSampleXaml.UserControl(
            "Fluence.Wpf.Demo.Pages.Navigation.CarouselPager",
            "    <fluence:StackPanel HorizontalAlignment=\"Left\" Spacing=\"8\">\n" +
            "        <fluence:PipsPager\n" +
            "            x:Name=\"DemoPipsPager\"\n" +
            "            NextButtonVisibility=\"Visible\"\n" +
            "            NumberOfPages=\"8\"\n" +
            "            PreviousButtonVisibility=\"Visible\"\n" +
            "            SelectedIndexChanged=\"DemoPipsPager_SelectedIndexChanged\" />\n" +
            "        <TextBlock\n" +
            "            x:Name=\"PipsPagerResultLabel\"\n" +
            "            Foreground=\"{DynamicResource TextFillColorSecondaryBrush}\"\n" +
            "            Style=\"{StaticResource CaptionTextBlockStyle}\"\n" +
            "            Text=\"Page 1 of 8\" />\n" +
            "    </fluence:StackPanel>\n");

        private const string PipsPagerCSharpSource =
            "using System.Globalization;\n" +
            "using System.Windows.Controls;\n" +
            "using Fluence.Wpf;\n" +
            "\n" +
            "namespace Fluence.Wpf.Demo.Pages.Navigation\n" +
            "{\n" +
            "    public partial class CarouselPager : UserControl\n" +
            "    {\n" +
            "        public CarouselPager()\n" +
            "        {\n" +
            "            InitializeComponent();\n" +
            "        }\n" +
            "\n" +
            "        private void DemoPipsPager_SelectedIndexChanged(object sender, PipsPagerSelectedIndexChangedEventArgs e)\n" +
            "        {\n" +
            "            PipsPagerResultLabel.Text = string.Format(CultureInfo.CurrentCulture,\n" +
            "                \"Page {0} of {1}\", e.NewIndex + 1, DemoPipsPager.NumberOfPages);\n" +
            "        }\n" +
            "    }\n" +
            "}\n";

        private static readonly string SelectorBarXamlSource = DemoSampleXaml.UserControl(
            "Fluence.Wpf.Demo.Pages.Navigation.SectionSwitcher",
            "        <fluence:StackPanel MaxWidth=\"360\" Spacing=\"8\">\n" +
            "            <fluence:SelectorBar x:Name=\"DemoSelectorBar\" SelectionChanged=\"DemoSelectorBar_SelectionChanged\">\n" +
            "                <fluence:SelectorBarItem Text=\"Recent\">\n" +
            "                    <fluence:SelectorBarItem.Icon>\n" +
            "                        <fluence:FontIcon Glyph=\"&#xE823;\" IconFontSize=\"16\" />\n" +
            "                    </fluence:SelectorBarItem.Icon>\n" +
            "                </fluence:SelectorBarItem>\n" +
            "                <fluence:SelectorBarItem Text=\"Shared\">\n" +
            "                    <fluence:SelectorBarItem.Icon>\n" +
            "                        <fluence:FontIcon Glyph=\"&#xE72D;\" IconFontSize=\"16\" />\n" +
            "                    </fluence:SelectorBarItem.Icon>\n" +
            "                </fluence:SelectorBarItem>\n" +
            "                <fluence:SelectorBarItem Text=\"Favorites\">\n" +
            "                    <fluence:SelectorBarItem.Icon>\n" +
            "                        <fluence:FontIcon Glyph=\"&#xE734;\" IconFontSize=\"16\" />\n" +
            "                    </fluence:SelectorBarItem.Icon>\n" +
            "                </fluence:SelectorBarItem>\n" +
            "            </fluence:SelectorBar>\n" +
            "            <fluence:SlideNavigationPresenter\n" +
            "                x:Name=\"DemoSelectorBarPresenter\"\n" +
            "                Height=\"160\" />\n" +
            "            <TextBlock Style=\"{StaticResource BodyStrongTextBlockStyle}\" Text=\"Transition\" />\n" +
            "            <fluence:SelectorBar\n" +
            "                x:Name=\"TransitionModeSelector\"\n" +
            "                AutomationProperties.Name=\"Transition\"\n" +
            "                SelectedIndex=\"0\">\n" +
            "                <fluence:SelectorBarItem Text=\"Slide\" />\n" +
            "                <fluence:SelectorBarItem Text=\"Crossfade\" />\n" +
            "                <fluence:SelectorBarItem Text=\"Immediate\" />\n" +
            "            </fluence:SelectorBar>\n" +
            "        </fluence:StackPanel>\n");

        private const string SelectorBarCSharpSource =
            "using System.Windows;\n" +
            "using System.Windows.Controls;\n" +
            "using Fluence.Wpf;\n" +
            "\n" +
            "namespace Fluence.Wpf.Demo.Pages.Navigation\n" +
            "{\n" +
            "    public partial class SectionSwitcher : UserControl\n" +
            "    {\n" +
            "        private int _selectedSectionIndex;\n" +
            "\n" +
            "        public SectionSwitcher()\n" +
            "        {\n" +
            "            InitializeComponent();\n" +
            "            DemoSelectorBar.SelectedIndex = 0;\n" +
            "        }\n" +
            "\n" +
            "        private void DemoSelectorBar_SelectionChanged(object sender, SelectionChangedEventArgs e)\n" +
            "        {\n" +
            "            int index = DemoSelectorBar.SelectedIndex;\n" +
            "            if (index < 0)\n" +
            "            {\n" +
            "                return;\n" +
            "            }\n" +
            "\n" +
            "            DemoSelectorBarPresenter.TransitionEffect = TransitionModeSelector.SelectedIndex switch\n" +
            "            {\n" +
            "                1 => SlideNavigationTransitionEffect.Fade,\n" +
            "                2 => SlideNavigationTransitionEffect.None,\n" +
            "                _ => index > _selectedSectionIndex\n" +
            "                    ? SlideNavigationTransitionEffect.FromRight\n" +
            "                    : SlideNavigationTransitionEffect.FromLeft,\n" +
            "            };\n" +
            "\n" +
            "            DemoSelectorBarPresenter.Content = CreateSelectorBarSection(index);\n" +
            "            _selectedSectionIndex = index;\n" +
            "        }\n" +
            "\n" +
            "        /// <summary>\n" +
            "        /// Builds the peer view for one SelectorBar section, so the slide carries the kind of\n" +
            "        /// content a real section holds instead of a single word.\n" +
            "        /// </summary>\n" +
            "        /// <param name=\"index\">The zero-based index of the selected section.</param>\n" +
            "        private static FrameworkElement CreateSelectorBarSection(int index)\n" +
            "        {\n" +
            "            (string Glyph, string Title, string Detail)[] rows = index switch\n" +
            "            {\n" +
            "                0 =>\n" +
            "                [\n" +
            "                    (\"\\uE8A5\", \"Quarterly review.docx\", \"Edited 12 minutes ago\"),\n" +
            "                    (\"\\uE8A5\", \"Launch metrics.xlsx\", \"Edited yesterday\"),\n" +
            "                    (\"\\uE8A5\", \"Design notes.md\", \"Edited on Monday\"),\n" +
            "                ],\n" +
            "                1 =>\n" +
            "                [\n" +
            "                    (\"\\uE77B\", \"Roadmap 2027\", \"Shared with the design team\"),\n" +
            "                    (\"\\uE77B\", \"Release checklist\", \"Shared with quality assurance\"),\n" +
            "                    (\"\\uE77B\", \"Budget forecast\", \"Shared with finance\"),\n" +
            "                ],\n" +
            "                _ =>\n" +
            "                [\n" +
            "                    (\"\\uE735\", \"Team handbook\", \"Pinned by you\"),\n" +
            "                    (\"\\uE735\", \"Support playbook\", \"Pinned by you\"),\n" +
            "                    (\"\\uE735\", \"Brand assets\", \"Pinned by you\"),\n" +
            "                ],\n" +
            "            };\n" +
            "\n" +
            "            StackPanel panel = new() { Margin = new Thickness(0, 8, 0, 0) };\n" +
            "            foreach ((string Glyph, string Title, string Detail) row in rows)\n" +
            "            {\n" +
            "                _ = panel.Children.Add(CreateSelectorBarRow(row.Glyph, row.Title, row.Detail));\n" +
            "            }\n" +
            "\n" +
            "            return panel;\n" +
            "        }\n" +
            "\n" +
            "        /// <summary>\n" +
            "        /// Builds one row of a SelectorBar section: a leading glyph, the item title, and a\n" +
            "        /// secondary detail line.\n" +
            "        /// </summary>\n" +
            "        /// <param name=\"glyph\">The Segoe Fluent Icons glyph for the row.</param>\n" +
            "        /// <param name=\"title\">The primary text of the row.</param>\n" +
            "        /// <param name=\"detail\">The secondary text of the row.</param>\n" +
            "        private static FrameworkElement CreateSelectorBarRow(string glyph, string title, string detail)\n" +
            "        {\n" +
            "            Grid row = new() { Margin = new Thickness(0, 0, 0, 10) };\n" +
            "            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });\n" +
            "            row.ColumnDefinitions.Add(new ColumnDefinition());\n" +
            "\n" +
            "            Fluence.Wpf.Controls.FontIcon icon = new()\n" +
            "            {\n" +
            "                Glyph = glyph,\n" +
            "                IconFontSize = 16,\n" +
            "                Margin = new Thickness(0, 0, 12, 0),\n" +
            "                VerticalAlignment = VerticalAlignment.Center,\n" +
            "            };\n" +
            "            icon.SetResourceReference(Control.ForegroundProperty, \"TextFillColorSecondaryBrush\");\n" +
            "            _ = row.Children.Add(icon);\n" +
            "\n" +
            "            StackPanel text = new();\n" +
            "            Grid.SetColumn(text, 1);\n" +
            "\n" +
            "            TextBlock titleBlock = new() { Text = title };\n" +
            "            titleBlock.SetResourceReference(StyleProperty, \"BodyTextBlockStyle\");\n" +
            "            titleBlock.SetResourceReference(TextBlock.ForegroundProperty, \"TextFillColorPrimaryBrush\");\n" +
            "            _ = text.Children.Add(titleBlock);\n" +
            "\n" +
            "            TextBlock detailBlock = new() { Text = detail };\n" +
            "            detailBlock.SetResourceReference(StyleProperty, \"CaptionTextBlockStyle\");\n" +
            "            detailBlock.SetResourceReference(TextBlock.ForegroundProperty, \"TextFillColorSecondaryBrush\");\n" +
            "            _ = text.Children.Add(detailBlock);\n" +
            "\n" +
            "            _ = row.Children.Add(text);\n" +
            "            return row;\n" +
            "        }\n" +
            "    }\n" +
            "}\n";

        private void DemoPipsPager_SelectedIndexChanged(object sender, PipsPagerSelectedIndexChangedEventArgs e)
        {
            PipsPagerResultLabel.Text = string.Format(
                System.Globalization.CultureInfo.CurrentCulture,
                "Page {0} of {1}",
                e.NewIndex + 1,
                DemoPipsPager.NumberOfPages);
        }

        private void DemoBreadcrumbBar_ItemClicked(object sender, BreadcrumbBarItemClickedEventArgs e)
        {
            for (int i = _breadcrumbPath.Count - 1; i > e.Index; i--)
            {
                _breadcrumbPath.RemoveAt(i);
            }

            BreadcrumbResultLabel.Text = string.Format(
                System.Globalization.CultureInfo.CurrentCulture,
                "Navigated to: {0}",
                e.Item);
        }

        private void CloseProjectPane_Click(object sender, RoutedEventArgs e)
        {
            ProjectSplitView.SetCurrentValue(Controls.SplitView.IsPaneOpenProperty, value: false);
        }

        private void DemoSelectorBar_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            int index = DemoSelectorBar.SelectedIndex;
            if (index < 0)
            {
                return;
            }

            DemoSelectorBarPresenter.TransitionEffect = TransitionModeSelector.SelectedIndex switch
            {
                1 => SlideNavigationTransitionEffect.Fade,
                2 => SlideNavigationTransitionEffect.None,
                _ => index > _selectedSectionIndex
                    ? SlideNavigationTransitionEffect.FromRight
                    : SlideNavigationTransitionEffect.FromLeft,
            };

            DemoSelectorBarPresenter.Content = CreateSelectorBarSection(index);
            _selectedSectionIndex = index;
        }

        /// <summary>
        /// Builds the peer view for one SelectorBar section, so the slide carries the kind of
        /// content a real section holds instead of a single word.
        /// </summary>
        /// <param name="index">The zero-based index of the selected section.</param>
        private static FrameworkElement CreateSelectorBarSection(int index)
        {
            (string Glyph, string Title, string Detail)[] rows = index switch
            {
                0 =>
                [
                    ("\uE8A5", "Quarterly review.docx", "Edited 12 minutes ago"),
                    ("\uE8A5", "Launch metrics.xlsx", "Edited yesterday"),
                    ("\uE8A5", "Design notes.md", "Edited on Monday"),
                ],
                1 =>
                [
                    ("\uE77B", "Roadmap 2027", "Shared with the design team"),
                    ("\uE77B", "Release checklist", "Shared with quality assurance"),
                    ("\uE77B", "Budget forecast", "Shared with finance"),
                ],
                _ =>
                [
                    ("\uE735", "Team handbook", "Pinned by you"),
                    ("\uE735", "Support playbook", "Pinned by you"),
                    ("\uE735", "Brand assets", "Pinned by you"),
                ],
            };

            StackPanel panel = new() { Margin = new Thickness(0, 8, 0, 0) };
            foreach ((string Glyph, string Title, string Detail) row in rows)
            {
                _ = panel.Children.Add(CreateSelectorBarRow(row.Glyph, row.Title, row.Detail));
            }

            return panel;
        }

        /// <summary>
        /// Builds one row of a SelectorBar section: a leading glyph, the item title, and a
        /// secondary detail line.
        /// </summary>
        /// <param name="glyph">The Segoe Fluent Icons glyph for the row.</param>
        /// <param name="title">The primary text of the row.</param>
        /// <param name="detail">The secondary text of the row.</param>
        private static FrameworkElement CreateSelectorBarRow(string glyph, string title, string detail)
        {
            Grid row = new() { Margin = new Thickness(0, 0, 0, 10) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition());

            Controls.FontIcon icon = new()
            {
                Glyph = glyph,
                IconFontSize = 16,
                Margin = new Thickness(0, 0, 12, 0),
                VerticalAlignment = VerticalAlignment.Center,
            };
            icon.SetResourceReference(Control.ForegroundProperty, "TextFillColorSecondaryBrush");
            _ = row.Children.Add(icon);

            StackPanel text = new();
            Grid.SetColumn(text, 1);

            TextBlock titleBlock = new() { Text = title };
            titleBlock.SetResourceReference(StyleProperty, "BodyTextBlockStyle");
            titleBlock.SetResourceReference(TextBlock.ForegroundProperty, "TextFillColorPrimaryBrush");
            _ = text.Children.Add(titleBlock);

            TextBlock detailBlock = new() { Text = detail };
            detailBlock.SetResourceReference(StyleProperty, "CaptionTextBlockStyle");
            detailBlock.SetResourceReference(TextBlock.ForegroundProperty, "TextFillColorSecondaryBrush");
            _ = text.Children.Add(detailBlock);

            _ = row.Children.Add(text);
            return row;
        }

        private void GalleryNavigationPage_Loaded(object sender, RoutedEventArgs e)
        {
            Loaded -= GalleryNavigationPage_Loaded;
            DemoSelectorBar.SelectedIndex = 0;

            LeftNavigationDemo.SelectedItem = LeftNavigationHomeItem;
            TopNavigationDemo.SelectedItem = TopNavigationOverviewItem;
            CompactNavigationDemo.SelectedItem = CompactNavigationDashboardItem;
            SetNavigationDemoContent(LeftNavigationDemo, LeftNavigationHomeItem);
            SetNavigationDemoContent(TopNavigationDemo, TopNavigationOverviewItem);
            SetNavigationDemoContent(CompactNavigationDemo, CompactNavigationDashboardItem);
        }

        private void NavigationDemo_ItemInvoked(object sender, NavigationViewItemInvokedEventArgs e)
        {
            SetNavigationDemoContent(sender as Controls.NavigationView, e.InvokedItemContainer);
        }

        private static void SetNavigationDemoContent(Controls.NavigationView? nav, Controls.NavigationViewItem item)
        {
            if (nav is null || item is null)
            {
                return;
            }

            string? title = item.Content as string;
            nav.Content = CreateNavigationDemoContent(title ?? string.Empty);
        }

        private static FrameworkElement CreateNavigationDemoContent(string title)
        {
            return title switch
            {
                "Home" => CreateDescribedContent(
                                        "Home",
                                        "A persistent left pane keeps destinations available while content changes."),
                "Dashboard" => CreateDescribedContent(
                                        "Dashboard",
                                        "Toggle back availability below to update the back button state."),
                "Overview" => CreateSimpleContent("Overview dashboard"),
                "Activity" => CreateSimpleContent("Recent activity"),
                _ => CreateSimpleContent(title),
            };
        }

        private static StackPanel CreateDescribedContent(string title, string description)
        {
            StackPanel panel = new() { Margin = new Thickness(20) };
            TextBlock titleBlock = CreateSimpleContent(title);
            titleBlock.Margin = new Thickness(0);
            titleBlock.FontSize = 18;
            titleBlock.FontWeight = FontWeights.SemiBold;
            _ = panel.Children.Add(titleBlock);

            TextBlock descriptionBlock = new()
            {
                Margin = new Thickness(0, 6, 0, 0),
                Text = description,
                TextWrapping = TextWrapping.Wrap,
            };
            descriptionBlock.SetResourceReference(TextBlock.ForegroundProperty, "TextFillColorSecondaryBrush");
            _ = panel.Children.Add(descriptionBlock);
            return panel;
        }

        private static TextBlock CreateSimpleContent(string text)
        {
            TextBlock textBlock = new()
            {
                Margin = new Thickness(20),
                Text = text,
            };
            textBlock.SetResourceReference(TextBlock.ForegroundProperty, "TextFillColorPrimaryBrush");
            return textBlock;
        }

    }
}
