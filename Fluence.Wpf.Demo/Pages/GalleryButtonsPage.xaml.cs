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
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Fluence.Wpf.Demo.Pages
{
    internal sealed partial class GalleryButtonsPage : Page
    {
        private static readonly string ButtonStandardXamlSource = DemoSampleXaml.UserControl(
            "Fluence.Wpf.Demo.Pages.Buttons.ButtonStandard",
                                                        "    <StackPanel>\n" +
                                                        "        <fluence:Button\n" +
                                                        "            Content=\"Standard XAML button\"\n" +
                                                        "            IsEnabled=\"{Binding IsChecked, Source={x:Reference ButtonEnableCheckBox}}\" />\n" +
                                                        "        <fluence:CheckBox\n" +
                                                        "            x:Name=\"ButtonEnableCheckBox\"\n" +
                                                        "            Content=\"Enable button\"\n" +
                                                        "            IsChecked=\"True\" />\n" +
                                                        "    </StackPanel>\n");

        private const string ButtonStandardCSharpSource = "using System.Windows.Controls;\n" +
                                                          "\n" +
                                                          "namespace Fluence.Wpf.Demo.Pages.Buttons\n" +
                                                          "{\n" +
                                                          "    public partial class ButtonStandard : UserControl\n" +
                                                          "    {\n" +
                                                          "        public ButtonStandard()\n" +
                                                          "        {\n" +
                                                          "            InitializeComponent();\n" +
                                                          "        }\n" +
                                                          "    }\n" +
                                                          "}\n";
        private static readonly string ButtonGraphicalContentXamlSource = DemoSampleXaml.UserControl(
            "Fluence.Wpf.Demo.Pages.Buttons.ButtonGraphicalContent",
                                                                "    <StackPanel>\n" +
                                                                "        <fluence:Button\n" +
                                                                "            x:Name=\"GraphicalButton\"\n" +
                                                                "            Width=\"50\"\n" +
                                                                "            Height=\"50\"\n" +
                                                                "            MinWidth=\"50\"\n" +
                                                                "            Padding=\"0\"\n" +
                                                                "            AutomationProperties.Name=\"Pie\"\n" +
                                                                "            Click=\"GraphicalButton_Click\">\n" +
                                                                "            <!-- Add Slices.png beside this UserControl as a WPF Resource. -->\n" +
                                                                "            <Image\n" +
                                                                "                Width=\"36\"\n" +
                                                                "                Height=\"36\"\n" +
                                                                "                AutomationProperties.Name=\"Slice\"\n" +
                                                                "                Source=\"Slices.png\" />\n" +
                                                                "        </fluence:Button>\n" +
                                                                "        <TextBlock x:Name=\"GraphicalButtonOutputText\" />\n" +
                                                                "    </StackPanel>\n");

        private const string ButtonGraphicalContentCSharpSource = "using System.Windows;\n" +
                                                                  "using System.Windows.Automation;\n" +
                                                                  "using System.Windows.Controls;\n" +
                                                                  "\n" +
                                                                  "namespace Fluence.Wpf.Demo.Pages.Buttons\n" +
                                                                  "{\n" +
                                                                  "    public partial class ButtonGraphicalContent : UserControl\n" +
                                                                  "    {\n" +
                                                                  "        public ButtonGraphicalContent()\n" +
                                                                  "        {\n" +
                                                                  "            InitializeComponent();\n" +
                                                                  "        }\n" +
                                                                  "\n" +
                                                                  "        private void GraphicalButton_Click(object sender, RoutedEventArgs e)\n" +
                                                                  "        {\n" +
                                                                  "            GraphicalButtonOutputText.Text = \"You clicked: \" + AutomationProperties.GetName((DependencyObject)sender);\n" +
                                                                  "        }\n" +
                                                                  "    }\n" +
                                                                  "}\n";
        private static readonly string ButtonStylesXamlSource = DemoSampleXaml.UserControl(
            "Fluence.Wpf.Demo.Pages.Buttons.ButtonStyles",
                                                      "    <WrapPanel VerticalAlignment=\"Center\">\n" +
                                                      "        <fluence:Button\n" +
                                                      "            Margin=\"0,0,8,8\"\n" +
                                                      "            Appearance=\"Accent\"\n" +
                                                      "            Content=\"Accent style button\" />\n" +
                                                      "        <fluence:Button\n" +
                                                      "            Margin=\"0,0,8,8\"\n" +
                                                      "            Appearance=\"Subtle\"\n" +
                                                      "            Content=\"Subtle style button\" />\n" +
                                                      "    </WrapPanel>\n");

        private const string ButtonStylesCSharpSource = "using System.Windows.Controls;\n" +
                                                        "\n" +
                                                        "namespace Fluence.Wpf.Demo.Pages.Buttons\n" +
                                                        "{\n" +
                                                        "    public partial class ButtonStyles : UserControl\n" +
                                                        "    {\n" +
                                                        "        public ButtonStyles()\n" +
                                                        "        {\n" +
                                                        "            InitializeComponent();\n" +
                                                        "        }\n" +
                                                        "    }\n" +
                                                        "}\n";
        private static readonly string ButtonIconsXamlSource = DemoSampleXaml.UserControl(
            "Fluence.Wpf.Demo.Pages.Buttons.ButtonIcons",
                                                     "    <WrapPanel VerticalAlignment=\"Center\">\n" +
                                                     "        <fluence:Button Margin=\"0,0,8,8\" Content=\"Icon Left\">\n" +
                                                     "            <fluence:Button.Icon>\n" +
                                                     "                <fluence:FontIcon Glyph=\"&#xE774;\" IconFontSize=\"14\" />\n" +
                                                     "            </fluence:Button.Icon>\n" +
                                                     "        </fluence:Button>\n" +
                                                     "        <fluence:Button\n" +
                                                     "            Margin=\"0,0,8,8\"\n" +
                                                     "            Content=\"Icon Right\"\n" +
                                                     "            IconPlacement=\"Right\">\n" +
                                                     "            <fluence:Button.Icon>\n" +
                                                     "                <fluence:FontIcon Glyph=\"&#xE8D6;\" IconFontSize=\"14\" />\n" +
                                                     "            </fluence:Button.Icon>\n" +
                                                     "        </fluence:Button>\n" +
                                                     "        <fluence:Button\n" +
                                                     "            Margin=\"0,0,8,8\"\n" +
                                                     "            Appearance=\"Subtle\"\n" +
                                                     "            Content=\"Refresh\">\n" +
                                                     "            <fluence:Button.Icon>\n" +
                                                     "                <fluence:FontIcon Glyph=\"&#xE72C;\" IconFontSize=\"14\" />\n" +
                                                     "            </fluence:Button.Icon>\n" +
                                                     "        </fluence:Button>\n" +
                                                     "    </WrapPanel>\n");

        private const string ButtonIconsCSharpSource = "using System.Windows.Controls;\n" +
                                                       "\n" +
                                                       "namespace Fluence.Wpf.Demo.Pages.Buttons\n" +
                                                       "{\n" +
                                                       "    public partial class ButtonIcons : UserControl\n" +
                                                       "    {\n" +
                                                       "        public ButtonIcons()\n" +
                                                       "        {\n" +
                                                       "            InitializeComponent();\n" +
                                                       "        }\n" +
                                                       "    }\n" +
                                                       "}\n";
        private static readonly string HyperlinkButtonsXamlSource = DemoSampleXaml.UserControl(
            "Fluence.Wpf.Demo.Pages.Buttons.HyperlinkButtons",
                                                          "    <WrapPanel VerticalAlignment=\"Center\">\n" +
                                                          "        <fluence:HyperlinkButton\n" +
                                                          "            Margin=\"0,0,16,8\"\n" +
                                                          "            Content=\"Documentation\"\n" +
                                                          "            NavigateUri=\"https://github.com/sintaxasn/Fluence.Wpf\" />\n" +
                                                          "        <fluence:HyperlinkButton\n" +
                                                          "            Margin=\"0,0,16,8\"\n" +
                                                          "            Content=\"Release notes\"\n" +
                                                          "            NavigateUri=\"https://github.com/sintaxasn/Fluence.Wpf/releases\" />\n" +
                                                          "        <fluence:HyperlinkButton\n" +
                                                          "            Margin=\"0,0,16,8\"\n" +
                                                          "            Content=\"With icon\"\n" +
                                                          "            NavigateUri=\"https://github.com/sintaxasn/Fluence.Wpf\">\n" +
                                                          "            <fluence:HyperlinkButton.Icon>\n" +
                                                          "                <fluence:FontIcon Glyph=\"&#xE71B;\" IconFontSize=\"14\" />\n" +
                                                          "            </fluence:HyperlinkButton.Icon>\n" +
                                                          "        </fluence:HyperlinkButton>\n" +
                                                          "        <fluence:HyperlinkButton\n" +
                                                          "            Margin=\"0,0,16,8\"\n" +
                                                          "            Content=\"Disabled\"\n" +
                                                          "            IsEnabled=\"False\" />\n" +
                                                          "    </WrapPanel>\n");

        private const string HyperlinkButtonsCSharpSource = "using System.Windows.Controls;\n" +
                                                            "\n" +
                                                            "namespace Fluence.Wpf.Demo.Pages.Buttons\n" +
                                                            "{\n" +
                                                            "    public partial class HyperlinkButtons : UserControl\n" +
                                                            "    {\n" +
                                                            "        public HyperlinkButtons()\n" +
                                                            "        {\n" +
                                                            "            InitializeComponent();\n" +
                                                            "        }\n" +
                                                            "    }\n" +
                                                            "}\n";
        private static readonly string DropDownButtonsXamlSource = DemoSampleXaml.UserControl(
            "Fluence.Wpf.Demo.Pages.Buttons.DropDownButtons",
                                                         "    <WrapPanel VerticalAlignment=\"Center\">\n" +
                                                         "        <fluence:DropDownButton\n" +
                                                         "            x:Name=\"NewDropDownButton\"\n" +
                                                         "            Margin=\"0,0,8,8\"\n" +
                                                         "            Content=\"New\">\n" +
                                                         "            <fluence:DropDownButton.Flyout>\n" +
                                                         "                <StackPanel MinWidth=\"180\" Margin=\"4\">\n" +
                                                         "                    <fluence:Button\n" +
                                                         "                        HorizontalAlignment=\"Stretch\"\n" +
                                                         "                        HorizontalContentAlignment=\"Left\"\n" +
                                                         "                        Appearance=\"Subtle\"\n" +
                                                         "                        Click=\"NewItemButton_Click\"\n" +
                                                         "                        Content=\"Document\" />\n" +
                                                         "                    <fluence:Button\n" +
                                                         "                        HorizontalAlignment=\"Stretch\"\n" +
                                                         "                        HorizontalContentAlignment=\"Left\"\n" +
                                                         "                        Appearance=\"Subtle\"\n" +
                                                         "                        Click=\"NewItemButton_Click\"\n" +
                                                         "                        Content=\"Spreadsheet\" />\n" +
                                                         "                    <fluence:Button\n" +
                                                         "                        HorizontalAlignment=\"Stretch\"\n" +
                                                         "                        HorizontalContentAlignment=\"Left\"\n" +
                                                         "                        Appearance=\"Subtle\"\n" +
                                                         "                        Click=\"NewItemButton_Click\"\n" +
                                                         "                        Content=\"Folder\" />\n" +
                                                         "                </StackPanel>\n" +
                                                         "            </fluence:DropDownButton.Flyout>\n" +
                                                         "        </fluence:DropDownButton>\n" +
                                                         "        <fluence:DropDownButton Margin=\"0,0,8,8\" Content=\"Details\">\n" +
                                                         "            <fluence:DropDownButton.Flyout>\n" +
                                                         "                <StackPanel MaxWidth=\"260\" Margin=\"12\">\n" +
                                                         "                    <TextBlock\n" +
                                                         "                        Margin=\"0,0,0,6\"\n" +
                                                         "                        Foreground=\"{DynamicResource TextFillColorPrimaryBrush}\"\n" +
                                                         "                        Text=\"Project status\" />\n" +
                                                         "                    <TextBlock\n" +
                                                         "                        Foreground=\"{DynamicResource TextFillColorSecondaryBrush}\"\n" +
                                                         "                        Text=\"Flyout content can be any WPF content.\"\n" +
                                                         "                        TextWrapping=\"Wrap\" />\n" +
                                                         "                </StackPanel>\n" +
                                                         "            </fluence:DropDownButton.Flyout>\n" +
                                                         "        </fluence:DropDownButton>\n" +
                                                         "        <fluence:DropDownButton\n" +
                                                         "            Margin=\"0,0,8,8\"\n" +
                                                         "            Content=\"Disabled\"\n" +
                                                         "            IsEnabled=\"False\">\n" +
                                                         "            <fluence:DropDownButton.Flyout>\n" +
                                                         "                <TextBlock Margin=\"12\" Text=\"Unavailable\" />\n" +
                                                         "            </fluence:DropDownButton.Flyout>\n" +
                                                         "        </fluence:DropDownButton>\n" +
                                                         "    </WrapPanel>\n");

        private const string DropDownButtonsCSharpSource = "using System.Windows;\n" +
                                                           "using System.Windows.Controls;\n" +
                                                           "\n" +
                                                           "namespace Fluence.Wpf.Demo.Pages.Buttons\n" +
                                                           "{\n" +
                                                           "    public partial class DropDownButtons : UserControl\n" +
                                                           "    {\n" +
                                                           "        public DropDownButtons()\n" +
                                                           "        {\n" +
                                                           "            InitializeComponent();\n" +
                                                           "        }\n" +
                                                           "\n" +
                                                           "        // A flyout hosting arbitrary content never dismisses itself; close it\n" +
                                                           "        // after handling the click (the WinUI Flyout.Hide() pattern).\n" +
                                                           "        private void NewItemButton_Click(object sender, RoutedEventArgs e)\n" +
                                                           "        {\n" +
                                                           "            NewDropDownButton.CloseFlyout();\n" +
                                                           "        }\n" +
                                                           "    }\n" +
                                                           "}\n";
        private static readonly string SplitButtonsXamlSource = DemoSampleXaml.UserControl(
            "Fluence.Wpf.Demo.Pages.Buttons.SplitButtons",
                                                      "    <WrapPanel VerticalAlignment=\"Center\">\n" +
                                                      "        <fluence:SplitButton\n" +
                                                      "            x:Name=\"SaveSplitButton\"\n" +
                                                      "            Margin=\"0,0,8,8\"\n" +
                                                      "            Content=\"Save\">\n" +
                                                      "            <fluence:SplitButton.Flyout>\n" +
                                                      "                <StackPanel MinWidth=\"180\" Margin=\"4\">\n" +
                                                      "                    <fluence:Button\n" +
                                                      "                        HorizontalAlignment=\"Stretch\"\n" +
                                                      "                        HorizontalContentAlignment=\"Left\"\n" +
                                                      "                        Appearance=\"Subtle\"\n" +
                                                      "                        Click=\"SaveOptionButton_Click\"\n" +
                                                      "                        Content=\"Save as\" />\n" +
                                                      "                    <fluence:Button\n" +
                                                      "                        HorizontalAlignment=\"Stretch\"\n" +
                                                      "                        HorizontalContentAlignment=\"Left\"\n" +
                                                      "                        Appearance=\"Subtle\"\n" +
                                                      "                        Click=\"SaveOptionButton_Click\"\n" +
                                                      "                        Content=\"Save a copy\" />\n" +
                                                      "                    <fluence:Button\n" +
                                                      "                        HorizontalAlignment=\"Stretch\"\n" +
                                                      "                        HorizontalContentAlignment=\"Left\"\n" +
                                                      "                        Appearance=\"Subtle\"\n" +
                                                      "                        Click=\"SaveOptionButton_Click\"\n" +
                                                      "                        Content=\"Export\" />\n" +
                                                      "                </StackPanel>\n" +
                                                      "            </fluence:SplitButton.Flyout>\n" +
                                                      "        </fluence:SplitButton>\n" +
                                                      "        <fluence:SplitButton\n" +
                                                      "            x:Name=\"PublishSplitButton\"\n" +
                                                      "            Margin=\"0,0,8,8\"\n" +
                                                      "            Appearance=\"Accent\"\n" +
                                                      "            Content=\"Publish\">\n" +
                                                      "            <fluence:SplitButton.Flyout>\n" +
                                                      "                <StackPanel MinWidth=\"180\" Margin=\"4\">\n" +
                                                      "                    <fluence:Button\n" +
                                                      "                        HorizontalAlignment=\"Stretch\"\n" +
                                                      "                        HorizontalContentAlignment=\"Left\"\n" +
                                                      "                        Appearance=\"Subtle\"\n" +
                                                      "                        Click=\"PublishOptionButton_Click\"\n" +
                                                      "                        Content=\"Publish draft\" />\n" +
                                                      "                    <fluence:Button\n" +
                                                      "                        HorizontalAlignment=\"Stretch\"\n" +
                                                      "                        HorizontalContentAlignment=\"Left\"\n" +
                                                      "                        Appearance=\"Subtle\"\n" +
                                                      "                        Click=\"PublishOptionButton_Click\"\n" +
                                                      "                        Content=\"Schedule publish\" />\n" +
                                                      "                </StackPanel>\n" +
                                                      "            </fluence:SplitButton.Flyout>\n" +
                                                      "        </fluence:SplitButton>\n" +
                                                      "        <fluence:SplitButton\n" +
                                                      "            Margin=\"0,0,8,8\"\n" +
                                                      "            Content=\"Disabled\"\n" +
                                                      "            IsEnabled=\"False\">\n" +
                                                      "            <fluence:SplitButton.Flyout>\n" +
                                                      "                <TextBlock Margin=\"12\" Text=\"Unavailable\" />\n" +
                                                      "            </fluence:SplitButton.Flyout>\n" +
                                                      "        </fluence:SplitButton>\n" +
                                                      "    </WrapPanel>\n");

        private const string SplitButtonsCSharpSource = "using System.Windows;\n" +
                                                        "using System.Windows.Controls;\n" +
                                                        "\n" +
                                                        "namespace Fluence.Wpf.Demo.Pages.Buttons\n" +
                                                        "{\n" +
                                                        "    public partial class SplitButtons : UserControl\n" +
                                                        "    {\n" +
                                                        "        public SplitButtons()\n" +
                                                        "        {\n" +
                                                        "            InitializeComponent();\n" +
                                                        "        }\n" +
                                                        "\n" +
                                                        "        // A flyout hosting arbitrary content never dismisses itself; close it\n" +
                                                        "        // after handling the click (the WinUI Flyout.Hide() pattern).\n" +
                                                        "        private void SaveOptionButton_Click(object sender, RoutedEventArgs e)\n" +
                                                        "        {\n" +
                                                        "            SaveSplitButton.CloseFlyout();\n" +
                                                        "        }\n" +
                                                        "\n" +
                                                        "        private void PublishOptionButton_Click(object sender, RoutedEventArgs e)\n" +
                                                        "        {\n" +
                                                        "            PublishSplitButton.CloseFlyout();\n" +
                                                        "        }\n" +
                                                        "    }\n" +
                                                        "}\n";
        private static readonly string RepeatButtonsXamlSource = DemoSampleXaml.UserControl(
            "Fluence.Wpf.Demo.Pages.Buttons.RepeatButtons",
                                                       "    <WrapPanel VerticalAlignment=\"Center\">\n" +
                                                       "        <fluence:RepeatButton\n" +
                                                       "            x:Name=\"RepeatCounterButton\"\n" +
                                                       "            Margin=\"0,0,8,8\"\n" +
                                                       "            Click=\"RepeatCounterButton_Click\"\n" +
                                                       "            Content=\"Hold to repeat\" />\n" +
                                                       "        <TextBlock\n" +
                                                       "            x:Name=\"RepeatButtonCountText\"\n" +
                                                       "            Margin=\"0,0,16,8\"\n" +
                                                       "            VerticalAlignment=\"Center\"\n" +
                                                       "            Foreground=\"{DynamicResource TextFillColorSecondaryBrush}\"\n" +
                                                       "            Text=\"Clicks: 0\" />\n" +
                                                       "    </WrapPanel>\n");

        private const string RepeatButtonsCSharpSource = "using System.Globalization;\n" +
                                                         "using System.Windows;\n" +
                                                         "using System.Windows.Controls;\n" +
                                                         "\n" +
                                                         "namespace Fluence.Wpf.Demo.Pages.Buttons\n" +
                                                         "{\n" +
                                                         "    public partial class RepeatButtons : UserControl\n" +
                                                         "    {\n" +
                                                         "        private int repeatButtonClickCount;\n" +
                                                         "\n" +
                                                         "        public RepeatButtons()\n" +
                                                         "        {\n" +
                                                         "            InitializeComponent();\n" +
                                                         "        }\n" +
                                                         "\n" +
                                                         "        private void RepeatCounterButton_Click(object sender, RoutedEventArgs e)\n" +
                                                         "        {\n" +
                                                         "            repeatButtonClickCount++;\n" +
                                                         "            RepeatButtonCountText.Text = string.Format(\n" +
                                                         "                CultureInfo.CurrentCulture,\n" +
                                                         "                \"Clicks: {0}\",\n" +
                                                         "                repeatButtonClickCount);\n" +
                                                         "        }\n" +
                                                         "    }\n" +
                                                         "}\n";
        private static readonly string ToggleButtonsXamlSource = DemoSampleXaml.UserControl(
            "Fluence.Wpf.Demo.Pages.Buttons.ToggleButtons",
                                                       "    <StackPanel>\n" +
                                                       "        <WrapPanel VerticalAlignment=\"Center\">\n" +
                                                       "            <fluence:ToggleButton\n" +
                                                       "                x:Name=\"WrapToggleButton\"\n" +
                                                       "                Margin=\"0,0,8,8\"\n" +
                                                       "                Checked=\"WrapToggleButton_CheckedChanged\"\n" +
                                                       "                Content=\"Wrap text\"\n" +
                                                       "                Unchecked=\"WrapToggleButton_CheckedChanged\" />\n" +
                                                       "            <fluence:ToggleButton\n" +
                                                       "                Margin=\"0,0,8,8\"\n" +
                                                       "                Content=\"Three-state\"\n" +
                                                       "                IsThreeState=\"True\" />\n" +
                                                       "            <fluence:ToggleButton\n" +
                                                       "                Margin=\"0,0,8,8\"\n" +
                                                       "                Content=\"Disabled checked\"\n" +
                                                       "                IsChecked=\"True\"\n" +
                                                       "                IsEnabled=\"False\" />\n" +
                                                       "        </WrapPanel>\n" +
                                                       "        <TextBlock\n" +
                                                       "            x:Name=\"ToggleButtonStateText\"\n" +
                                                       "            Foreground=\"{DynamicResource TextFillColorSecondaryBrush}\"\n" +
                                                       "            Text=\"Wrap text: Off\" />\n" +
                                                       "    </StackPanel>\n");

        private const string ToggleButtonsCSharpSource = "using System.Windows;\n" +
                                                         "using System.Windows.Controls;\n" +
                                                         "\n" +
                                                         "namespace Fluence.Wpf.Demo.Pages.Buttons\n" +
                                                         "{\n" +
                                                         "    public partial class ToggleButtons : UserControl\n" +
                                                         "    {\n" +
                                                         "        public ToggleButtons()\n" +
                                                         "        {\n" +
                                                         "            InitializeComponent();\n" +
                                                         "        }\n" +
                                                         "\n" +
                                                         "        private void WrapToggleButton_CheckedChanged(object sender, RoutedEventArgs e)\n" +
                                                         "        {\n" +
                                                         "            ToggleButtonStateText.Text = WrapToggleButton.IsChecked == true\n" +
                                                         "                ? \"Wrap text: On\"\n" +
                                                         "                : \"Wrap text: Off\";\n" +
                                                         "        }\n" +
                                                         "    }\n" +
                                                         "}\n";
        private static readonly string ToggleSplitButtonsXamlSource = DemoSampleXaml.UserControl(
            "Fluence.Wpf.Demo.Pages.Buttons.ToggleSplitButtons",
                                                            "    <StackPanel>\n" +
                                                            "        <WrapPanel VerticalAlignment=\"Center\">\n" +
                                                            "            <fluence:ToggleSplitButton\n" +
                                                            "                x:Name=\"ListToggleSplitButton\"\n" +
                                                            "                Margin=\"0,0,8,8\"\n" +
                                                            "                Content=\"Bulleted list\"\n" +
                                                            "                IsCheckedChanged=\"ListToggleSplitButton_IsCheckedChanged\">\n" +
                                                            "                <fluence:ToggleSplitButton.Flyout>\n" +
                                                            "                    <StackPanel MinWidth=\"180\" Margin=\"4\">\n" +
                                                            "                        <fluence:Button\n" +
                                                            "                            HorizontalAlignment=\"Stretch\"\n" +
                                                            "                            HorizontalContentAlignment=\"Left\"\n" +
                                                            "                            Appearance=\"Subtle\"\n" +
                                                            "                            Click=\"ListStyleButton_Click\"\n" +
                                                            "                            Content=\"Bulleted list\" />\n" +
                                                            "                        <fluence:Button\n" +
                                                            "                            HorizontalAlignment=\"Stretch\"\n" +
                                                            "                            HorizontalContentAlignment=\"Left\"\n" +
                                                            "                            Appearance=\"Subtle\"\n" +
                                                            "                            Click=\"ListStyleButton_Click\"\n" +
                                                            "                            Content=\"Numbered list\" />\n" +
                                                            "                        <fluence:Button\n" +
                                                            "                            HorizontalAlignment=\"Stretch\"\n" +
                                                            "                            HorizontalContentAlignment=\"Left\"\n" +
                                                            "                            Appearance=\"Subtle\"\n" +
                                                            "                            Click=\"ListStyleButton_Click\"\n" +
                                                            "                            Content=\"Checklist\" />\n" +
                                                            "                    </StackPanel>\n" +
                                                            "                </fluence:ToggleSplitButton.Flyout>\n" +
                                                            "            </fluence:ToggleSplitButton>\n" +
                                                            "            <fluence:ToggleSplitButton\n" +
                                                            "                Margin=\"0,0,8,8\"\n" +
                                                            "                Content=\"Disabled\"\n" +
                                                            "                IsChecked=\"True\"\n" +
                                                            "                IsEnabled=\"False\">\n" +
                                                            "                <fluence:ToggleSplitButton.Flyout>\n" +
                                                            "                    <TextBlock Margin=\"12\" Text=\"Unavailable\" />\n" +
                                                            "                </fluence:ToggleSplitButton.Flyout>\n" +
                                                            "            </fluence:ToggleSplitButton>\n" +
                                                            "        </WrapPanel>\n" +
                                                            "        <TextBlock\n" +
                                                            "            x:Name=\"ToggleSplitButtonStateText\"\n" +
                                                            "            Foreground=\"{DynamicResource TextFillColorSecondaryBrush}\"\n" +
                                                            "            Text=\"List formatting: Off\" />\n" +
                                                            "    </StackPanel>\n");

        private const string ToggleSplitButtonsCSharpSource = "using System.Globalization;\n" +
                                                              "using System.Windows;\n" +
                                                              "using System.Windows.Controls;\n" +
                                                              "\n" +
                                                              "namespace Fluence.Wpf.Demo.Pages.Buttons\n" +
                                                              "{\n" +
                                                              "    public partial class ToggleSplitButtons : UserControl\n" +
                                                              "    {\n" +
                                                              "        public ToggleSplitButtons()\n" +
                                                              "        {\n" +
                                                              "            InitializeComponent();\n" +
                                                              "        }\n" +
                                                              "\n" +
                                                              "        private void ListToggleSplitButton_IsCheckedChanged(object? sender, Fluence.Wpf.ToggleSplitButtonIsCheckedChangedEventArgs e)\n" +
                                                              "        {\n" +
                                                              "            UpdateListFormattingText(e.IsChecked);\n" +
                                                              "        }\n" +
                                                              "\n" +
                                                              "        private void ListStyleButton_Click(object sender, RoutedEventArgs e)\n" +
                                                              "        {\n" +
                                                              "            if (sender is Fluence.Wpf.Controls.Button button && button.Content is string listStyle)\n" +
                                                              "            {\n" +
                                                              "                ListToggleSplitButton.Content = listStyle;\n" +
                                                              "                ListToggleSplitButton.IsChecked = true;\n" +
                                                              "                UpdateListFormattingText(isChecked: true);\n" +
                                                              "                ListToggleSplitButton.CloseFlyout();\n" +
                                                              "            }\n" +
                                                              "        }\n" +
                                                              "\n" +
                                                              "        private void UpdateListFormattingText(bool isChecked)\n" +
                                                              "        {\n" +
                                                              "            ToggleSplitButtonStateText.Text = isChecked\n" +
                                                              "                ? string.Format(CultureInfo.CurrentCulture, \"List formatting: {0}\", ListToggleSplitButton.Content)\n" +
                                                              "                : \"List formatting: Off\";\n" +
                                                              "        }\n" +
                                                              "    }\n" +
                                                              "}\n";

        // Click counter for the RepeatButton interactive demo; incremented by
        // RepeatCounterButton_Click and displayed in RepeatButtonCountText.
        private int _repeatButtonClickCount;

        public GalleryButtonsPage()
        {
            InitializeComponent();

            // Move each hidden slot's control into its DemoSampleControl card and attach the
            // XAML/C# source shown in the expander. The Nth source maps to DemoSampleSlot{N}. See
            // DemoSamplePageWiring for the slot-naming contract.
            DemoSamplePageWiring.Apply(
                (DependencyObject)Content,
                new DemoSampleSource(1, ButtonStandardXamlSource, ButtonStandardCSharpSource),
                new DemoSampleSource(2, ButtonGraphicalContentXamlSource, ButtonGraphicalContentCSharpSource),
                new DemoSampleSource(3, ButtonStylesXamlSource, ButtonStylesCSharpSource),
                new DemoSampleSource(4, ButtonIconsXamlSource, ButtonIconsCSharpSource),
                new DemoSampleSource(5, HyperlinkButtonsXamlSource, HyperlinkButtonsCSharpSource),
                new DemoSampleSource(6, DropDownButtonsXamlSource, DropDownButtonsCSharpSource),
                new DemoSampleSource(7, SplitButtonsXamlSource, SplitButtonsCSharpSource),
                new DemoSampleSource(8, RepeatButtonsXamlSource, RepeatButtonsCSharpSource),
                new DemoSampleSource(9, ToggleButtonsXamlSource, ToggleButtonsCSharpSource),
                new DemoSampleSource(10, ToggleSplitButtonsXamlSource, ToggleSplitButtonsCSharpSource),
                new DemoSampleSource(
                    11,
                    DemoSampleXaml.UserControl("Fluence.Wpf.Samples.AnimatedIconExample",
                        "    <fluence:StackPanel MaxWidth=\"310\" Spacing=\"8\">\n" +
                        "        <fluence:StackPanel.Resources>\n" +
                        "            <fluence:PathIconSource\n" +
                        "                x:Key=\"RadarSweepMark\"\n" +
                        "                Data=\"F0 M12,1 A11,11 0 1 1 12,23 A11,11 0 1 1 12,1 Z M12,2.5 A9.5,9.5 0 1 1 12,21.5 A9.5,9.5 0 1 1 12,2.5 Z M12,10.5 A1.5,1.5 0 1 1 12,13.5 A1.5,1.5 0 1 1 12,10.5 Z M13.9,10.1 L13.25,3.8 A8.3,8.3 0 0 1 20.2,10.75 Z\" />\n" +
                        "            <fluence:AnimatedIconSource x:Key=\"SharedAnimatedIcon\" Icon=\"{StaticResource RadarSweepMark}\">\n" +
                        "                <fluence:AnimatedIconSource.Transitions>\n" +
                        "                    <fluence:AnimatedIconTransition FromState=\"Idle\" ToState=\"Active\">\n" +
                        "                        <fluence:AnimatedIconTransition.Storyboard>\n" +
                        "                            <Storyboard FillBehavior=\"Stop\">\n" +
                        "                                <DoubleAnimation\n" +
                        "                                    Storyboard.TargetProperty=\"(UIElement.RenderTransform).(RotateTransform.Angle)\"\n" +
                        "                                    From=\"0\"\n" +
                        "                                    To=\"360\"\n" +
                        "                                    Duration=\"0:0:2\" />\n" +
                        "                            </Storyboard>\n" +
                        "                        </fluence:AnimatedIconTransition.Storyboard>\n" +
                        "                    </fluence:AnimatedIconTransition>\n" +
                        "                </fluence:AnimatedIconSource.Transitions>\n" +
                        "            </fluence:AnimatedIconSource>\n" +
                        "        </fluence:StackPanel.Resources>\n" +
                        "        <UniformGrid Columns=\"2\">\n" +
                        "            <fluence:AnimatedIcon x:Name=\"AnimatedSample\" Width=\"40\" Height=\"40\" HorizontalAlignment=\"Center\" VerticalAlignment=\"Bottom\" State=\"Idle\" Source=\"{StaticResource SharedAnimatedIcon}\" />\n" +
                        "            <fluence:AnimatedIcon x:Name=\"SecondAnimatedSample\" Width=\"40\" Height=\"40\" HorizontalAlignment=\"Center\" VerticalAlignment=\"Bottom\" State=\"Idle\" Source=\"{StaticResource SharedAnimatedIcon}\" />\n" +
                        "            <fluence:Button HorizontalAlignment=\"Center\" VerticalAlignment=\"Top\" Margin=\"0,12,0,0\" AutomationProperties.Name=\"Play first\" Tag=\"{Binding ElementName=AnimatedSample}\" Click=\"PlayIconTransition_Click\">\n" +
                        "                <fluence:StackPanel Orientation=\"Horizontal\" Spacing=\"6\">\n" +
                        "                    <fluence:IconSourceElement Width=\"16\" Height=\"16\" Source=\"{StaticResource RadarSweepMark}\" />\n" +
                        "                    <TextBlock Text=\"Play first\" />\n" +
                        "                </fluence:StackPanel>\n" +
                        "            </fluence:Button>\n" +
                        "            <fluence:Button HorizontalAlignment=\"Center\" VerticalAlignment=\"Top\" Margin=\"0,12,0,0\" AutomationProperties.Name=\"Play second\" Tag=\"{Binding ElementName=SecondAnimatedSample}\" Click=\"PlayIconTransition_Click\">\n" +
                        "                <fluence:StackPanel Orientation=\"Horizontal\" Spacing=\"6\">\n" +
                        "                    <fluence:IconSourceElement Width=\"16\" Height=\"16\" Source=\"{StaticResource RadarSweepMark}\" />\n" +
                        "                    <TextBlock Text=\"Play second\" />\n" +
                        "                </fluence:StackPanel>\n" +
                        "            </fluence:Button>\n" +
                        "        </UniformGrid>\n" +
                        "    </fluence:StackPanel>\n"),
                    "using System.Windows;\n" +
                    "using System.Windows.Controls;\n" +
                    "using Fluence.Wpf.Controls;\n" +
                    "\n" +
                    "namespace Fluence.Wpf.Samples\n" +
                    "{\n" +
                    "    public partial class AnimatedIconExample : UserControl\n" +
                    "    {\n" +
                    "        public AnimatedIconExample()\n" +
                    "        {\n" +
                    "            InitializeComponent();\n" +
                    "        }\n" +
                    "\n" +
                    "        private void PlayIconTransition_Click(object sender, RoutedEventArgs e)\n" +
                    "        {\n" +
                    "            if (sender is FrameworkElement { Tag: AnimatedIcon icon })\n" +
                    "            {\n" +
                    "                icon.State = \"Idle\";\n" +
                    "                icon.State = \"Active\";\n" +
                    "            }\n" +
                    "        }\n" +
                    "    }\n" +
                    "}"));
        }

        private void PlayIconTransition_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement { Tag: Controls.AnimatedIcon icon })
            {
                icon.State = "Idle";
                icon.State = "Active";
            }
        }

        // A flyout hosting arbitrary content never dismisses itself (WinUI parity: the app
        // calls Flyout.Hide() after handling the click); these handlers are that close call.
        private void NewItemButton_Click(object sender, RoutedEventArgs e)
        {
            NewDropDownButton.CloseFlyout();
        }

        // WinUI Gallery Button page: the graphical sample reports the clicked button's automation name.
        private void GraphicalButton_Click(object sender, RoutedEventArgs e)
        {
            GraphicalButtonOutputText.Text = "You clicked: " + AutomationProperties.GetName((DependencyObject)sender);
        }

        private void SaveOptionButton_Click(object sender, RoutedEventArgs e)
        {
            SaveSplitButton.CloseFlyout();
        }

        private void PublishOptionButton_Click(object sender, RoutedEventArgs e)
        {
            PublishSplitButton.CloseFlyout();
        }

        private void RepeatCounterButton_Click(object sender, RoutedEventArgs e)
        {
            _repeatButtonClickCount++;
            RepeatButtonCountText.Text = string.Format(
                CultureInfo.CurrentCulture,
                "Clicks: {0}",
                _repeatButtonClickCount);
        }

        private void WrapToggleButton_CheckedChanged(object sender, RoutedEventArgs e)
        {
            ToggleButtonStateText.Text = WrapToggleButton.IsChecked.GetValueOrDefault()
                ? "Wrap text: On"
                : "Wrap text: Off";
        }

        private void ListToggleSplitButton_IsCheckedChanged(object? sender, ToggleSplitButtonIsCheckedChangedEventArgs e)
        {
            UpdateListFormattingText(e.IsChecked);
        }

        private void ListStyleButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Controls.Button button && button.Content is string listStyle)
            {
                ListToggleSplitButton.Content = listStyle;
                ListToggleSplitButton.IsChecked = true;
                UpdateListFormattingText(isChecked: true);
                ListToggleSplitButton.CloseFlyout();
            }
        }

        private void UpdateListFormattingText(bool isChecked)
        {
            ToggleSplitButtonStateText.Text = isChecked
                ? string.Format(CultureInfo.CurrentCulture, "List formatting: {0}", ListToggleSplitButton.Content)
                : "List formatting: Off";
        }
    }
}
