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
    internal sealed partial class GalleryFormsPage : Page
    {
        private static readonly string DatePickerXamlSource = DemoSampleXaml.UserControl(
            "Fluence.Wpf.Demo.Pages.Forms.DueDateForm",
                                                    "    <fluence:StackPanel Spacing=\"8\">\n" +
                                                    "    <fluence:DatePicker\n" +
                                                    "        x:Name=\"DueDatePicker\"\n" +
                                                    "        AutomationProperties.Name=\"Due date\"\n" +
                                                    "        Header=\"Pick a date\"\n" +
                                                    "        Language=\"en-US\"\n" +
                                                    "        SelectedDateChanged=\"DueDatePicker_SelectedDateChanged\" />\n" +
                                                    "    <TextBlock x:Name=\"DatePickerResultLabel\" Text=\"No date selected\" />\n" +
                                                    "    </fluence:StackPanel>\n");

        private const string DatePickerCSharpSource = "using System.Windows.Controls;\n" +
                                                      "using Fluence.Wpf;\n" +
                                                      "\n" +
                                                      "namespace Fluence.Wpf.Demo.Pages.Forms\n" +
                                                      "{\n" +
                                                      "    public partial class DueDateForm : UserControl\n" +
                                                      "    {\n" +
                                                      "        public DueDateForm()\n" +
                                                      "        {\n" +
                                                      "            InitializeComponent();\n" +
                                                      "        }\n" +
                                                      "\n" +
                                                      "        private void DueDatePicker_SelectedDateChanged(object sender, DatePickerSelectedValueChangedEventArgs e)\n" +
                                                      "        {\n" +
                                                      "            DatePickerResultLabel.Text = e.NewDate is System.DateTime date\n" +
                                                      "                ? string.Format(DueDatePicker.Language.GetSpecificCulture(), \"Selected: {0:d}\", date)\n" +
                                                      "                : \"No date selected\";\n" +
                                                      "        }\n" +
                                                      "    }\n" +
                                                      "}\n";

        public GalleryFormsPage()
        {
            InitializeComponent();

            DemoSamplePageWiring.Apply(
                (DependencyObject)Content,
                new DemoSampleSource(1, TimePickerXamlSource, TimePickerCSharpSource),
                new DemoSampleSource(2, DatePickerXamlSource, DatePickerCSharpSource),
                DemoSampleXaml.DeclarativeSource(3, "Fluence.Wpf.Samples.CalendarDatePickerExample",
                    "<fluence:StackPanel MaxWidth=\"420\" HorizontalAlignment=\"Left\" Spacing=\"10\">\n" +
                    "    <TextBlock FontWeight=\"SemiBold\" Text=\"Calendar date picker\" />\n" +
                    "    <TextBlock Text=\"Choose a due date from the calendar or enter it in the field.\" TextWrapping=\"Wrap\" />\n" +
                    "    <DatePicker x:Name=\"CalendarDateSample\" Width=\"240\" HorizontalAlignment=\"Left\" AutomationProperties.Name=\"Due date\"\n" +
                    "        Style=\"{DynamicResource FluentCalendarDatePickerStyle}\" />\n" +
                    "    <TextBlock Text=\"{Binding SelectedDate, ElementName=CalendarDateSample, StringFormat='Selected: {0:d}', TargetNullValue='Select a date above'}\" />\n" +
                    "</fluence:StackPanel>"),
                new DemoSampleSource(4, ColorPickerXamlSource, ColorPickerCSharpSource),
                DemoSampleXaml.DeclarativeSource(5, "Fluence.Wpf.Samples.ColorPickerButtonExample",
                    "<fluence:ColorPickerButton HorizontalAlignment=\"Left\" Color=\"SteelBlue\" AutomationProperties.Name=\"Sample color\" />"));
        }

        private static readonly string TimePickerXamlSource = DemoSampleXaml.UserControl(
            "Fluence.Wpf.Demo.Pages.Forms.ReminderTimeForm",
                                                    "    <fluence:StackPanel Spacing=\"8\">\n" +
                                                    "    <fluence:TimePicker\n" +
                                                    "        x:Name=\"ReminderTimePicker\"\n" +
                                                    "        AutomationProperties.Name=\"Reminder time\"\n" +
                                                    "        SelectedTimeChanged=\"ReminderTimePicker_SelectedTimeChanged\" />\n" +
                                                    "    <TextBlock x:Name=\"TimePickerResultLabel\" Text=\"No time selected\" />\n" +
                                                    "    </fluence:StackPanel>\n");

        private const string TimePickerCSharpSource = "using System.Windows.Controls;\n" +
                                                      "using Fluence.Wpf;\n" +
                                                      "\n" +
                                                      "namespace Fluence.Wpf.Demo.Pages.Forms\n" +
                                                      "{\n" +
                                                      "    public partial class ReminderTimeForm : UserControl\n" +
                                                      "    {\n" +
                                                      "        public ReminderTimeForm()\n" +
                                                      "        {\n" +
                                                      "            InitializeComponent();\n" +
                                                      "        }\n" +
                                                      "\n" +
                                                      "        private void ReminderTimePicker_SelectedTimeChanged(object sender, TimePickerSelectedValueChangedEventArgs e)\n" +
                                                      "        {\n" +
                                                      "            TimePickerResultLabel.Text = e.NewTime is System.TimeSpan time\n" +
                                                      "                ? string.Format(System.Globalization.CultureInfo.CurrentCulture, \"Selected: {0:t}\", System.DateTime.Today.Add(time))\n" +
                                                      "                : \"No time selected\";\n" +
                                                      "        }\n" +
                                                      "    }\n" +
                                                      "}\n";

        private static readonly string ColorPickerXamlSource = DemoSampleXaml.UserControl(
            "Fluence.Wpf.Demo.Pages.Forms.AccentColorForm",
                                                     "    <!--\n" +
                                                     "        The text-entry area shows an RGB/HSV selector, per-channel inputs, an alpha\n" +
                                                     "        percentage input, and a hex input. Set IsMoreButtonVisible=\"True\" to collapse\n" +
                                                     "        it behind a More/Less toggle; the Is*Visible properties hide individual parts.\n" +
                                                     "    -->\n" +
                                                     "    <fluence:ColorPicker\n" +
                                                     "        x:Name=\"AccentColorPicker\"\n" +
                                                     "        ColorChanged=\"AccentColorPicker_ColorChanged\"\n" +
                                                     "        IsAlphaEnabled=\"True\"\n" +
                                                     "        IsMoreButtonVisible=\"False\" />\n");

        private const string ColorPickerCSharpSource = "using System.Windows.Controls;\n" +
                                                       "using Fluence.Wpf;\n" +
                                                       "\n" +
                                                       "namespace Fluence.Wpf.Demo.Pages.Forms\n" +
                                                       "{\n" +
                                                       "    public partial class AccentColorForm : UserControl\n" +
                                                       "    {\n" +
                                                       "        public AccentColorForm()\n" +
                                                       "        {\n" +
                                                       "            InitializeComponent();\n" +
                                                       "        }\n" +
                                                       "\n" +
                                                       "        private void AccentColorPicker_ColorChanged(object sender, ColorPickerColorChangedEventArgs e)\n" +
                                                       "        {\n" +
                                                       "            // e.NewColor carries the picked color.\n" +
                                                       "        }\n" +
                                                       "    }\n" +
                                                       "}\n";

        private void DemoColorPicker_ColorChanged(object sender, ColorPickerColorChangedEventArgs e)
        {
            ColorPickerResultLabel.Text = string.Format(System.Globalization.CultureInfo.CurrentCulture, "Color: {0}", e.NewColor);
        }

        private void DemoTimePicker_SelectedTimeChanged(object sender, TimePickerSelectedValueChangedEventArgs e)
        {
            TimePickerResultLabel.Text = e.NewTime is System.TimeSpan newTime
                ? string.Format(System.Globalization.CultureInfo.CurrentCulture, "Selected: {0:t}", System.DateTime.Today.Add(newTime))
                : "No time selected";
        }

        private void DemoDatePicker_SelectedDateChanged(object sender, DatePickerSelectedValueChangedEventArgs e)
        {
            DatePickerResultLabel.Text = e.NewDate is System.DateTime newDate
                ? string.Format(DemoDatePicker.Language.GetSpecificCulture(), "Selected: {0:d}", newDate)
                : "No date selected";
        }

    }
}
