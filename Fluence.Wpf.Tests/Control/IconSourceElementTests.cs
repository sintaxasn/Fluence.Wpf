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

using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Fluence.Wpf.Controls;
using Fluence.Wpf.Icons;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests materializing and updating the element for an icon source.
    /// </summary>
    public sealed class IconSourceElementTests : IClassFixture<LightThemeFixture>
    {
        /// <summary>
        /// Creates a test instance using the light-theme fixture shared by this class.
        /// </summary>
        /// <param name="fixture">The light-theme fixture shared by this test class.</param>
        public IconSourceElementTests(LightThemeFixture fixture)
        {
            _ = fixture;
        }

        /// <summary>
        /// Creates distinct visuals with independent colors from a frozen path definition.
        /// </summary>
        [Fact]
        public Task FrozenPathDefinition_CreatesSeparateVisualsWithLocalColorsAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                PathIconSource source = new() { Data = Geometry.Parse("M 0,0 L 10,0 10,10 0,10 Z") };
                source.Freeze();
                IconSourceElement first = new() { Source = source, Foreground = Brushes.Red };
                IconSourceElement second = new() { Source = source, Foreground = Brushes.Blue };

                System.Windows.Controls.Border firstHost = new() { Child = first };
                System.Windows.Controls.Border secondHost = new() { Child = second };
                Arrange(firstHost);
                Arrange(secondHost);
                Path red = Assert.Single(WpfTestSta.FindVisualDescendants<Path>(first));
                Path blue = Assert.Single(WpfTestSta.FindVisualDescendants<Path>(second));
                Assert.NotSame(red, blue);
                Assert.Same(source.Data, red.Data);
                Assert.Same(source.Data, blue.Data);
                Assert.Same(Brushes.Red, red.Fill);
                Assert.Same(Brushes.Blue, blue.Fill);

                PathIconSource clone = Assert.IsType<PathIconSource>(source.Clone());
                clone.Stretch = Stretch.Fill;
                clone.Data = Geometry.Empty;
                Assert.Equal(Stretch.Uniform, source.Stretch);
                Assert.False(source.Data.IsEmpty());

                second.Source = null;
                Arrange(secondHost);
                Assert.Empty(WpfTestSta.FindVisualDescendants<Path>(second));
            });
        }

        /// <summary>
        /// Tints the opaque pixels of a bitmap icon and reuses its original full-color source.
        /// </summary>
        [Fact]
        public Task BitmapSource_TintsOnlyOpaquePixelsAndReusesFullColorSourceAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                BitmapSource pixels = BitmapSource.Create(2, 1, 96, 96, PixelFormats.Bgra32, palette: null, new byte[] { 0, 0, 255, 255, 0, 0, 0, 0 }, 8);
                pixels.Freeze();
                BitmapIconSource source = new() { ImageSource = pixels, Stretch = Stretch.Fill };
                source.Freeze();

                IconSourceElement tinted = new() { Source = source, Foreground = Brushes.Lime };
                System.Windows.Controls.Border host = new() { Child = tinted };
                Arrange(host);
                Assert.Equal<byte>([0, 255, 0, 255], ReadPixel(tinted, 1));
                Assert.Equal<byte>([0, 0, 0, 0], ReadPixel(tinted, 18));

                tinted.Source = new BitmapIconSource { ImageSource = pixels, ShowAsMonochrome = false, Stretch = Stretch.Fill };
                Arrange(host);
                Assert.Equal<byte>([0, 0, 255, 255], ReadPixel(tinted, 1));

                tinted.Source = new ImageIconSource { ImageSource = pixels, Stretch = Stretch.Fill };
                Arrange(host);
                Assert.Equal<byte>([0, 0, 255, 255], ReadPixel(tinted, 1));

                byte[] cropPixels = new byte[20 * 10 * 4];
                for (int y = 0; y < 10; y++)
                {
                    for (int x = 0; x < 10; x++)
                    {
                        int offset = ((y * 20) + x) * 4;
                        cropPixels[offset + 2] = 255;
                        cropPixels[offset + 3] = 255;
                    }
                }

                BitmapSource cropBitmap = BitmapSource.Create(20, 10, 96, 96, PixelFormats.Bgra32, palette: null, cropPixels, 80);
                BitmapIconSource cropped = new() { ImageSource = cropBitmap, Stretch = Stretch.UniformToFill };
                tinted.Source = cropped;
                Arrange(host, height: 20);
                Assert.Equal<byte>([0, 255, 0, 255], ReadPixel(tinted, 5));
                Assert.Equal<byte>([0, 0, 0, 0], ReadPixel(tinted, 15));

                cropped.ShowAsMonochrome = false;
                Arrange(host, height: 20);
                Assert.Equal<byte>([0, 0, 255, 255], ReadPixel(tinted, 5));
                Assert.Equal<byte>([0, 0, 0, 0], ReadPixel(tinted, 15));

                tinted.Source = new BitmapIconSource();
                Arrange(host);
                Assert.Equal<byte>([0, 0, 0, 0], ReadPixel(tinted, 1));
            });
        }

        private static void Arrange(System.Windows.Controls.Border element, int height = 10)
        {
            element.Measure(new Size(20, height));
            element.Arrange(new Rect(0, 0, 20, height));
            WpfTestSta.DrainDispatcher(element.Dispatcher);
            element.UpdateLayout();
        }

        private static byte[] ReadPixel(IconSourceElement element, int x)
        {
            int height = (int)element.ActualHeight;
            RenderTargetBitmap bitmap = new(20, height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(element);
            byte[] pixel = new byte[4];
            bitmap.CopyPixels(new Int32Rect(x, height / 2, 1, 1), pixel, 4, 0);
            return pixel;
        }
    }
}
