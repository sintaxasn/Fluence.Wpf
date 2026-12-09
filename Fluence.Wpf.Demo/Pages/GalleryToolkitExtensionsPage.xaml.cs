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
    internal sealed partial class GalleryToolkitExtensionsPage : Page
    {
        public GalleryToolkitExtensionsPage()
        {
            InitializeComponent();
            RecipientSample.SuggestionItemsSource = new[] { "Ada", "Grace", "Katherine" };
            _ = RecipientSample.TryAddToken("Ada");

            DemoSamplePageWiring.Apply(
                PageRoot,
                new DemoSampleSource(
                    1,
                    DemoSampleXaml.UserControl("Fluence.Wpf.Samples.BitmapCropExample",
                        "    <fluence:StackPanel MaxWidth=\"420\" Spacing=\"8\">\n" +
                        "        <fluence:ImageCropper x:Name=\"CropSample\" Height=\"170\" AspectRatio=\"1\" AutomationProperties.Name=\"Crop the sample picture\">\n" +
                        "            <fluence:ImageCropper.Source>\n" +
                        "                <!-- Add AlpineLake.jpg beside this UserControl as a WPF Resource. -->\n" +
                        "                <BitmapImage UriSource=\"AlpineLake.jpg\" CacheOption=\"OnLoad\" />\n" +
                        "            </fluence:ImageCropper.Source>\n" +
                        "        </fluence:ImageCropper>\n" +
                        "        <StackPanel Orientation=\"Horizontal\">\n" +
                        "            <fluence:Button Content=\"Preview crop\" Click=\"PreviewCrop_Click\" />\n" +
                        "            <Image x:Name=\"CropResult\" Width=\"42\" Height=\"42\" Margin=\"10,0,0,0\" />\n" +
                        "        </StackPanel>\n" +
                        "    </fluence:StackPanel>\n"),
                    "using System.Windows;\n" +
                    "using System.Windows.Controls;\n" +
                    "\n" +
                    "namespace Fluence.Wpf.Samples\n" +
                    "{\n" +
                    "    public partial class BitmapCropExample : UserControl\n" +
                    "    {\n" +
                    "        public BitmapCropExample()\n" +
                    "        {\n" +
                    "            InitializeComponent();\n" +
                    "        }\n" +
                    "\n" +
                    "        private void PreviewCrop_Click(object sender, RoutedEventArgs e)\n" +
                    "        {\n" +
                    "            CropResult.Source = CropSample.GetCroppedBitmap();\n" +
                    "        }\n" +
                    "    }\n" +
                    "}"),
                DemoSampleXaml.DeclarativeSource(2, "Fluence.Wpf.Samples.RichTextEditorExample",
                    "<fluence:RichTextEditor Height=\"145\" MaxWidth=\"430\" AutomationProperties.Name=\"Sample notes\">\n" +
                    "    <fluence:RichTextEditor.Document>\n" +
                    "        <FlowDocument>\n" +
                    "            <Paragraph><Run Text=\"Use the toolbar to format these notes.\" /></Paragraph>\n" +
                    "        </FlowDocument>\n" +
                    "    </fluence:RichTextEditor.Document>\n" +
                    "</fluence:RichTextEditor>"),
                new DemoSampleSource(
                    3,
                    DemoSampleXaml.UserControl("Fluence.Wpf.Samples.TokenInputExample",
                        "    <fluence:TokenizingTextBox x:Name=\"RecipientSample\" MaxWidth=\"350\" PlaceholderText=\"Add a recipient\" AutomationProperties.Name=\"Recipients\" />\n"),
                    "using System.Windows.Controls;\n" +
                    "\n" +
                    "namespace Fluence.Wpf.Samples\n" +
                    "{\n" +
                    "    public partial class TokenInputExample : UserControl\n" +
                    "    {\n" +
                    "        public TokenInputExample()\n" +
                    "        {\n" +
                    "            InitializeComponent();\n" +
                    "            RecipientSample.SuggestionItemsSource = new[] { \"Ada\", \"Grace\", \"Katherine\" };\n" +
                    "            _ = RecipientSample.TryAddToken(\"Ada\");\n" +
                    "        }\n" +
                    "    }\n" +
                    "}"));
        }

        private void PreviewCrop_Click(object sender, RoutedEventArgs e)
        {
            CropResult.Source = CropSample.GetCroppedBitmap();
        }
    }
}
