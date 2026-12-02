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
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Fluence.Wpf.Controls;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests crop bounds, interaction, and image export.
    /// </summary>
    public sealed class ImageCropperTests : IAsyncLifetime
    {
        /// <inheritdoc/>
        public ValueTask InitializeAsync()
        {
            return new ValueTask(WpfTestSta.RunOnStaAsync(static () => _ = TestApp.EnsureLibraryTheme()));
        }

        /// <inheritdoc/>
        public ValueTask DisposeAsync()
        {
            return new ValueTask(WpfTestSta.RunOnStaAsync(static () => _ = TestApp.EnsureLibraryTheme()));
        }

        /// <summary>
        /// Updates the cropper background when the active theme changes.
        /// </summary>
        [Fact]
        public Task LiveBackgroundFollowsThemeAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                ImageCropper control = new();
                Window window = new() { Content = control, Width = 320, Height = 180, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Color light = BrushAssert.SolidColor(control.Background);
                    ThemeTestHelpers.ApplyStandardThemeCycle(theme =>
                    {
                        WpfTestSta.DrainDispatcher(window.Dispatcher);
                        BrushAssert.AssertBrushColor(control.Background, "ControlFillColorDefaultBrush");
                        if (theme is ApplicationTheme.Dark)
                        {
                            Assert.NotEqual(light, BrushAssert.SolidColor(control.Background));
                        }
                    });
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Exposes a focusable crop surface and instructions through automation.
        /// </summary>
        [Fact]
        public Task AutomationExposesTheFocusableCropSurfaceAndHelpAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                ImageCropper cropper = new() { Source = MakeBitmap(4, 4) };
                AutomationProperties.SetName(cropper, "Crop preview");
                Window window = new()
                {
                    Content = cropper,
                    Width = 240,
                    Height = 180,
                    ShowActivated = false,
                    ShowInTaskbar = false,
                    Opacity = 0,
                };

                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    AutomationPeer peer = Assert.IsType<AutomationPeer>(
                        UIElementAutomationPeer.CreatePeerForElement(cropper), exactMatch: false);
                    Assert.Equal(nameof(ImageCropper), peer.GetClassName());
                    Assert.Equal("Crop preview", peer.GetName());
                    Assert.Contains("Shift and arrows", peer.GetHelpText(), StringComparison.Ordinal);
                    Assert.True(peer.IsKeyboardFocusable());
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Produces the requested crop in source pixels regardless of the display DPI.
        /// </summary>
        [Fact]
        public Task Crop_ProducesTheRequestedPixelsRegardlessOfDisplayDpiAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                ImageCropper cropper = new()
                {
                    Source = MakeBitmap(4, 4),
                    CropRectangle = new Rect(1, 1, 2, 2),
                    Stretch = Stretch.Fill,
                };

                Arrange(cropper);
                Assert.True(cropper.TryGetSourcePoint(new Point(30, 40), out Point sourcePoint));
                Assert.Equal(1, sourcePoint.X, precision: 5);
                Assert.Equal(2, sourcePoint.Y, precision: 5);
                CroppedBitmap result = Assert.IsType<CroppedBitmap>(cropper.GetCroppedBitmap());
                Assert.Equal(2, result.PixelWidth);
                Assert.Equal(2, result.PixelHeight);
                byte[] bytes = new byte[4];
                result.CopyPixels(bytes, 2, 0);
                Assert.Equal<byte>([5, 6, 9, 10], bytes);

                cropper.CropRectangle = new Rect(0.25, 1.5, 1.25, 1.25);
                result = Assert.IsType<CroppedBitmap>(cropper.GetCroppedBitmap());
                Assert.Equal(new Int32Rect(0, 1, 2, 2), result.SourceRect);

                cropper.CropRectangle = new Rect(3, 3, 4, 4);
                Assert.Equal(new Rect(3, 3, 1, 1), cropper.CropRectangle);
                cropper.Source = MakeBitmap(2, 2);
                Assert.Null(cropper.GetCroppedBitmap());
                cropper.CropRectangle = Rect.Empty;
                Assert.Equal(new Rect(0, 0, 2, 2), cropper.CropRectangle);
                cropper.Source = null;
                Assert.Null(cropper.GetCroppedBitmap());
            });
        }

        /// <summary>
        /// Retains the requested crop during initialization and ignores updates from replaced sources.
        /// </summary>
        [Fact]
        public Task SourceAssignedDuringInitializationKeepsTheRequestedCropAndIgnoresReplacedSourcesAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                using MemoryStream stream = new();
                PngBitmapEncoder encoder = new();
                encoder.Frames.Add(BitmapFrame.Create(MakeBitmap(4, 4)));
                encoder.Save(stream);
                stream.Position = 0;

                BitmapImage source = new();
                source.BeginInit();
                source.CacheOption = BitmapCacheOption.OnLoad;
                source.StreamSource = stream;

                Rect requested = new(1, 1, 2, 2);
                ImageCropper cropper = new() { CropRectangle = requested, Source = source };
                Assert.True(cropper.CropRectangle.IsEmpty);
                Assert.Null(cropper.GetCroppedBitmap());

                source.EndInit();
                WpfTestSta.DrainDispatcher(cropper.Dispatcher);
                Assert.Equal(requested, cropper.CropRectangle);
                Assert.Equal(new Int32Rect(1, 1, 2, 2), Assert.IsType<CroppedBitmap>(cropper.GetCroppedBitmap()).SourceRect);

                stream.Position = 0;
                BitmapImage replacedSource = new();
                replacedSource.BeginInit();
                replacedSource.CacheOption = BitmapCacheOption.OnLoad;
                replacedSource.StreamSource = stream;

                cropper.Source = replacedSource;
                Assert.True(cropper.CropRectangle.IsEmpty);
                cropper.Source = MakeBitmap(2, 2);
                replacedSource.EndInit();
                WpfTestSta.DrainDispatcher(cropper.Dispatcher);
                Assert.Equal(new Rect(1, 1, 1, 1), cropper.CropRectangle);
            });
        }

        /// <summary>
        /// Preserves the requested crop after bitmap replacement and provides a full-image reset.
        /// </summary>
        [Fact]
        public Task ReplacingTheBitmapPreservesTheRequestAndOffersAFullImageResetAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                BitmapSource original = MakeBitmap(4, 4);
                BitmapSource small = MakeBitmap(2, 2);
                Rect requested = new(2, 2, 2, 2);
                ImageCropper cropper = new() { Source = original, CropRectangle = requested };
                Window window = new() { Content = cropper, Width = 240, Height = 180, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    ButtonBase reset = Assert.IsType<ButtonBase>(cropper.Template.FindName("PART_ResetButton", cropper), exactMatch: false);
                    Assert.Equal(Visibility.Collapsed, reset.Visibility);
                    cropper.Source = small;
                    Assert.True(cropper.CropRectangle.IsEmpty);
                    Assert.Equal(Visibility.Visible, reset.Visibility);
                    Assert.True(reset.Focusable);

                    cropper.Source = original;
                    Assert.Equal(requested, cropper.CropRectangle);
                    cropper.Source = small;
                    reset.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, reset));
                    Assert.Equal(new Rect(0, 0, 2, 2), cropper.CropRectangle);
                    Assert.Equal(Visibility.Collapsed, reset.Visibility);

                    cropper.CropRectangle = requested;
                    Assert.True(cropper.CropRectangle.IsEmpty);
                    Assert.True(cropper.ApplySelectionKey(Key.Home, resize: false));
                    Assert.Equal(new Rect(0, 0, 2, 2), cropper.CropRectangle);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Restricts crop movement to image bounds and restores the original crop on reset.
        /// </summary>
        [Fact]
        public Task Motion_ClampsToBoundsAndCanRestoreTheOriginalCropAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                ImageCropper cropper = new()
                {
                    Source = MakeBitmap(4, 4),
                    CropRectangle = new Rect(0, 0, 2, 2),
                    AspectRatio = 1,
                };

                Assert.True(cropper.ApplySelectionKey(Key.Right, resize: false));
                Assert.Equal(new Rect(1, 0, 2, 2), cropper.CropRectangle);

                cropper.BeginSelection(default, resize: false);
                cropper.MoveSelection(new Point(20, 30));
                Assert.Equal(new Rect(2, 2, 2, 2), cropper.CropRectangle);
                cropper.EndSelection(cancel: true);
                Assert.Equal(new Rect(1, 0, 2, 2), cropper.CropRectangle);

                Assert.True(cropper.ApplySelectionKey(Key.Right, resize: true));
                Assert.Equal(new Rect(1, 0, 3, 3), cropper.CropRectangle);
                Assert.True(cropper.ApplySelectionKey(Key.Down, resize: true));
                Assert.Equal(new Rect(1, 0, 3, 3), cropper.CropRectangle);
                Assert.False(cropper.ApplySelectionKey(Key.Tab, resize: false));

                cropper.AspectRatio = 0;
                cropper.Source = MakeBitmap(20, 10);
                cropper.CropRectangle = Rect.Empty;
                cropper.Stretch = Stretch.UniformToFill;
                System.Windows.Controls.Border host = new() { Child = cropper, Width = 120, Height = 80 };
                Window window = new() { Content = host, Width = 240, Height = 180, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Thumb grip = Assert.IsType<Thumb>(cropper.Template.FindName("PART_ResizeThumb", cropper));
                    Assert.Equal(Visibility.Visible, grip.Visibility);
                    Assert.Equal(120, System.Windows.Controls.Canvas.GetLeft(grip) + grip.Width, precision: 5);
                    Assert.Equal(80, System.Windows.Controls.Canvas.GetTop(grip) + grip.Height, precision: 5);
                    Assert.Equal(new Rect(0, 0, 20, 10), cropper.CropRectangle);

                    ButtonBase reset = Assert.IsType<ButtonBase>(cropper.Template.FindName("PART_ResetButton", cropper), exactMatch: false);
                    cropper.CropRectangle = new Rect(0, 0, 0.5, 2);
                    Assert.Equal(Visibility.Collapsed, grip.Visibility);
                    Assert.Equal(Visibility.Visible, reset.Visibility);
                    reset.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, reset));
                    Assert.Equal(Visibility.Visible, grip.Visibility);
                    Assert.Equal(Visibility.Collapsed, reset.Visibility);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Leaves the caller's stream open after either a successful save or a write failure.
        /// </summary>
        [Fact]
        public Task SaveCrop_LeavesTheCallerStreamOpenAfterSuccessAndWriteFailureAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                ImageCropper cropper = new() { Source = MakeBitmap(4, 4), CropRectangle = new Rect(1, 1, 2, 2) };
                using MemoryStream stream = new();
                Assert.True(cropper.SaveCrop(stream));
                Assert.True(stream.CanWrite);
                stream.Position = 0;
                Assert.Equal(137, stream.ReadByte());
                Assert.Equal(80, stream.ReadByte());

                using FailingStream failure = new();
                _ = Assert.ThrowsAny<Exception>(() => cropper.SaveCrop(failure));
                Assert.False(failure.WasDisposed);

                cropper.Source = null;
                Assert.False(cropper.SaveCrop(stream));
            });
        }

        private static void Arrange(ImageCropper cropper)
        {
            System.Windows.Controls.Border host = new() { Child = cropper };
            host.Measure(new Size(120, 80));
            host.Arrange(new Rect(0, 0, 120, 80));
            WpfTestSta.DrainDispatcher(cropper.Dispatcher);
            host.UpdateLayout();
        }

        private static BitmapSource MakeBitmap(int width, int height)
        {
            byte[] bytes = new byte[width * height];
            for (int index = 0; index < bytes.Length; index++)
            {
                bytes[index] = (byte)index;
            }

            BitmapSource source = BitmapSource.Create(width, height, 144, 120, PixelFormats.Gray8, palette: null, bytes, width);
            source.Freeze();
            return source;
        }

        private sealed class FailingStream : MemoryStream
        {
            internal bool WasDisposed { get; private set; }

            public override void Write(byte[] buffer, int offset, int count)
            {
                throw new IOException("The destination rejected the write.");
            }

            protected override void Dispose(bool disposing)
            {
                WasDisposed = true;
                base.Dispose(disposing);
            }
        }
    }
}
