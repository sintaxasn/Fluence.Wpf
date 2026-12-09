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
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Imaging;
using Fluence.Wpf.Demo;
using Fluence.Wpf.Demo.Pages;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Gallery.Pages
{
    /// <summary>
    /// Tests the toolkit extension samples and their displayed source.
    /// </summary>
    public sealed class GalleryToolkitExtensionsPageTests : IAsyncLifetime
    {
        /// <inheritdoc/>
        public ValueTask InitializeAsync()
        {
            return new ValueTask(WpfTestSta.RunOnStaAsync(static () => _ = TestApp.EnsureDemoTheme()));
        }

        /// <inheritdoc/>
        public ValueTask DisposeAsync()
        {
            return new ValueTask(WpfTestSta.RunOnStaAsync(static () => _ = TestApp.EnsureDemoTheme()));
        }

        /// <summary>
        /// The Toolkit extensions page loads its three examples and responds to their live inputs.
        /// </summary>
        [Fact]
        public Task ToolkitExtensionsPageLoadsControlSamplesAndLiveInputsAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                DemoNavigationItem entry = Assert.Single(DemoNavigationCatalog.Items, static item => string.Equals(item.Route, "toolkit-extensions", StringComparison.Ordinal));
                Assert.Equal(typeof(GalleryToolkitExtensionsPage), entry.PageType);
                List<InvalidOperationException> bitmapInitializationExceptions = [];
                int constructionThread = Environment.CurrentManagedThreadId;
                void RecordBitmapInitializationException(object? sender, FirstChanceExceptionEventArgs args)
                {
                    if (Environment.CurrentManagedThreadId == constructionThread &&
                        args.Exception is InvalidOperationException exception &&
                        exception.Message.Contains(nameof(BitmapImage), StringComparison.Ordinal) &&
                        exception.Message.Contains(nameof(BitmapImage.EndInit), StringComparison.Ordinal))
                    {
                        bitmapInitializationExceptions.Add(exception);
                    }
                }

                GalleryToolkitExtensionsPage page;
                AppDomain.CurrentDomain.FirstChanceException += RecordBitmapInitializationException;
                try
                {
                    page = new GalleryToolkitExtensionsPage();
                }
                finally
                {
                    AppDomain.CurrentDomain.FirstChanceException -= RecordBitmapInitializationException;
                }

                Assert.Empty(bitmapInitializationExceptions);
                Window window = DemoTestHost.CreateHostWindow(page);
                window.Width = 900;
                window.Height = 650;
                try
                {
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    foreach (ApplicationTheme theme in new[] { ApplicationTheme.Light, ApplicationTheme.Dark, ApplicationTheme.HighContrast })
                    {
                        ApplicationThemeManager.Apply(theme);
                        WpfTestSta.DrainDispatcher(window.Dispatcher);

                        List<DemoSampleControl> samples = [.. DemoTestHost.FindVisualChildren<DemoSampleControl>(page)];
                        Assert.Equal(3, samples.Count);
                        Assert.All(samples, static sample =>
                        {
                            Assert.NotNull(sample.DemoContent);
                            Assert.False(string.IsNullOrWhiteSpace(sample.XamlSource));
                        });
                        Controls.ImageCropper cropper = Assert.IsType<Controls.ImageCropper>(page.FindName("CropSample"));
                        BitmapSource source = Assert.IsType<BitmapSource>(cropper.Source, exactMatch: false);
                        Assert.True(source.PixelWidth >= 1024);
                        Assert.True(source.PixelHeight >= 768);
                        CroppedBitmap cropped = Assert.IsType<CroppedBitmap>(cropper.GetCroppedBitmap());
                        Assert.Equal(source.PixelHeight, cropped.PixelHeight);
                        Assert.Equal(cropped.PixelHeight, cropped.PixelWidth);
                        Controls.TokenizingTextBox editor = Assert.IsType<Controls.TokenizingTextBox>(samples[2].DemoContent);
                        Assert.Contains("Ada", Assert.IsType<IList<string>>(editor.Tokens, exactMatch: false), StringComparer.Ordinal);
                    }
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }
    }
}
