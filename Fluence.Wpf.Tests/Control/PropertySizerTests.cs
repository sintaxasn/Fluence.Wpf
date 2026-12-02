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
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests size changes driven by the property sizer.
    /// </summary>
    public sealed class PropertySizerTests : IAsyncLifetime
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
        /// The sizer grip updates its brush for theme and enabled-state changes.
        /// </summary>
        [Fact]
        public Task GripBrushFollowsLiveThemeAndDisabledStateAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.PropertySizer sizer = new();
                Window window = new() { Content = sizer, Width = 300, Height = 120, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Thumb thumb = Assert.IsType<Thumb>(sizer.Template.FindName("PART_Thumb", sizer));
                    Border grip = Assert.IsType<Border>(thumb.Template.FindName("Grip", thumb));
                    sizer.IsEnabled = false;
                    ThemeTestHelpers.ApplyStandardThemeCycle(_ =>
                    {
                        WpfTestSta.DrainDispatcher(window.Dispatcher);
                        BrushAssert.AssertBrushColor(sizer.Background, "ControlStrongFillColorDefaultBrush");
                        BrushAssert.AssertBrushColor(grip.Background, "ControlStrongFillColorDisabledBrush");
                    });
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Dragging honors the current bounds and pressing Escape restores the bound starting value.
        /// </summary>
        [Fact]
        public Task DragClampsToTheCurrentBoundsAndEscapeRestoresTheStartThroughBindingAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                FrameworkElement model = new() { Width = 60 };
                Controls.PropertySizer sizer = new() { Minimum = 20, Maximum = 100 };
                _ = sizer.SetBinding(RangeBase.ValueProperty, new Binding(nameof(FrameworkElement.Width))
                {
                    Source = model,
                    Mode = BindingMode.TwoWay,
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
                });
                Window window = new() { Content = sizer, Width = 300, Height = 120, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Thumb thumb = Assert.IsType<Thumb>(sizer.Template.FindName("PART_Thumb", sizer));
                    thumb.RaiseEvent(new DragStartedEventArgs(0, 0) { RoutedEvent = Thumb.DragStartedEvent });
                    thumb.RaiseEvent(new DragDeltaEventArgs(200, 0) { RoutedEvent = Thumb.DragDeltaEvent });
                    Assert.Equal(100.0, model.Width);

                    sizer.Maximum = 80;
                    thumb.RaiseEvent(new DragDeltaEventArgs(100, 0) { RoutedEvent = Thumb.DragDeltaEvent });
                    Assert.Equal(80.0, sizer.Value);
                    RaiseKey(sizer, Key.Escape);
                    Assert.Equal(60.0, sizer.Value);
                    Assert.Equal(60.0, model.Width);
                    Assert.True(BindingOperations.IsDataBound(sizer, RangeBase.ValueProperty));

                    AutomationPeer peer = UIElementAutomationPeer.CreatePeerForElement(sizer);
                    IRangeValueProvider range = Assert.IsType<IRangeValueProvider>(peer.GetPattern(PatternInterface.RangeValue), exactMatch: false);
                    Assert.Equal("Size", peer.GetName());
                    Assert.Equal(20.0, range.Minimum);
                    Assert.Equal(80.0, range.Maximum);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Keyboard and pointer resizing honor the selected axis and right-to-left layout.
        /// </summary>
        [Fact]
        public Task KeyboardAndPointerHonorRtlAndTheConfiguredAxisAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.PropertySizer sizer = new()
                {
                    Maximum = 100,
                    Value = 50,
                    SmallChange = 4,
                    FlowDirection = FlowDirection.RightToLeft,
                };
                Window window = new() { Content = sizer, Width = 300, Height = 120, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    RaiseKey(sizer, Key.Right);
                    Assert.Equal(46.0, sizer.Value);
                    sizer.IsDirectionReversed = true;
                    RaiseKey(sizer, Key.Right);
                    Assert.Equal(50.0, sizer.Value);
                    sizer.Orientation = Orientation.Vertical;
                    RaiseKey(sizer, Key.Down);
                    Assert.Equal(46.0, sizer.Value);
                    Thumb thumb = Assert.IsType<Thumb>(sizer.Template.FindName("PART_Thumb", sizer));
                    thumb.RaiseEvent(new DragStartedEventArgs(0, 0) { RoutedEvent = Thumb.DragStartedEvent });
                    thumb.RaiseEvent(new DragDeltaEventArgs(200, 11) { RoutedEvent = Thumb.DragDeltaEvent });
                    Assert.Equal(35.0, sizer.Value);
                    thumb.RaiseEvent(new DragCompletedEventArgs(0, 11, canceled: true) { RoutedEvent = Thumb.DragCompletedEvent });
                    Assert.Equal(46.0, sizer.Value);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        private static void RaiseKey(Controls.PropertySizer sizer, Key key)
        {
            KeyEventArgs args = new(Keyboard.PrimaryDevice, PresentationSource.FromVisual(sizer), 0, key)
            {
                RoutedEvent = Keyboard.PreviewKeyDownEvent,
            };
            sizer.RaiseEvent(args);
            Assert.True(args.Handled);
        }
    }
}
