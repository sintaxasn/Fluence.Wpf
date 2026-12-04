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
using System.Windows.Input;

namespace Fluence.Wpf.Demo.Pages
{
    /// <summary>
    /// Displays additional selection and content controls.
    /// </summary>
    internal sealed partial class GalleryUpstreamPage : Page
    {
        /// <summary>
        /// Initializes the control samples.
        /// </summary>
        public GalleryUpstreamPage()
        {
            InitializeComponent();
            UpdateStatus();
            DemoSamplePageWiring.Apply(PageRoot,
                new DemoSampleSource(
                    1,
                    DemoSampleXaml.UserControl("Fluence.Wpf.Samples.UpdateSettingsExample",
                        "    <fluence:StackPanel Spacing=\"8\">\n" +
                        "        <fluence:SettingsCard x:Name=\"UpdatesCard\" Header=\"Background updates\" Description=\"Select the heading to read the current setting\"\n" +
                        "            Command=\"{x:Static ApplicationCommands.Properties}\">\n" +
                        "            <fluence:SettingsCard.CommandBindings>\n" +
                        "                <CommandBinding Command=\"{x:Static ApplicationCommands.Properties}\" Executed=\"ViewUpdateDetails_Executed\" />\n" +
                        "            </fluence:SettingsCard.CommandBindings>\n" +
                        "            <fluence:ToggleSwitch x:Name=\"BackgroundUpdates\" AutomationProperties.Name=\"Background updates\" IsChecked=\"True\"\n" +
                        "                Checked=\"BackgroundUpdates_Changed\" Unchecked=\"BackgroundUpdates_Changed\" />\n" +
                        "        </fluence:SettingsCard>\n" +
                        "        <TextBlock x:Name=\"UpdateDetails\" Text=\"Background updates are on.\" />\n" +
                        "    </fluence:StackPanel>\n"),
                    "using System.Windows.Controls;\n" +
                    "using System.Windows.Input;\n\n" +
                    "namespace Fluence.Wpf.Samples\n" +
                    "{\n" +
                    "    public partial class UpdateSettingsExample : UserControl\n" +
                    "    {\n" +
                    "        public UpdateSettingsExample()\n" +
                    "        {\n" +
                    "            InitializeComponent();\n" +
                    "            UpdateStatus();\n" +
                    "        }\n\n" +
                    "        private void BackgroundUpdates_Changed(object sender, System.Windows.RoutedEventArgs e) => UpdateStatus();\n\n" +
                    "        private void ViewUpdateDetails_Executed(object sender, ExecutedRoutedEventArgs e)\n" +
                    "        {\n" +
                    "            UpdateStatus();\n" +
                    "            e.Handled = true;\n" +
                    "        }\n\n" +
                    "        private void UpdateStatus()\n" +
                    "        {\n" +
                    "            if (UpdateDetails is null || BackgroundUpdates is null)\n" +
                    "            {\n" +
                    "                return;\n" +
                    "            }\n" +
                    "            UpdateDetails.Text = BackgroundUpdates.IsChecked.GetValueOrDefault()\n" +
                    "                ? \"Background updates are on.\" : \"Background updates are off.\";\n" +
                    "        }\n" +
                    "    }\n" +
                    "}\n"),
                DemoSampleXaml.DeclarativeSource(2, "Fluence.Wpf.Samples.SettingsExpanderExample",
                    "<fluence:SettingsExpander Header=\"Privacy\" Description=\"Manage optional features\">\n" +
                    "    <fluence:SettingsExpander.ItemsSource>\n" +
                    "        <x:Array Type=\"{x:Type sys:String}\">\n" +
                    "            <sys:String>Activity history</sys:String>\n" +
                    "            <sys:String>Usage reports</sys:String>\n" +
                    "        </x:Array>\n" +
                    "    </fluence:SettingsExpander.ItemsSource>\n" +
                    "    <fluence:SettingsExpander.ItemTemplate>\n" +
                    "        <DataTemplate>\n" +
                    "            <fluence:SettingsCard Header=\"{Binding}\">\n" +
                    "                <fluence:ToggleSwitch AutomationProperties.Name=\"{Binding}\" />\n" +
                    "            </fluence:SettingsCard>\n" +
                    "        </DataTemplate>\n" +
                    "    </fluence:SettingsExpander.ItemTemplate>\n" +
                    "</fluence:SettingsExpander>"));
        }

        private void ViewUpdateDetails_Executed(object sender, ExecutedRoutedEventArgs e)
        {
            UpdateStatus();
            e.Handled = true;
        }

        private void BackgroundUpdates_Changed(object sender, RoutedEventArgs e)
        {
            UpdateStatus();
        }

        private void UpdateStatus()
        {
            if (UpdateDetails is null || BackgroundUpdates is null)
            {
                return;
            }

            UpdateDetails.Text = BackgroundUpdates.IsChecked.GetValueOrDefault()
                ? "Background updates are on."
                : "Background updates are off.";
        }

    }
}
