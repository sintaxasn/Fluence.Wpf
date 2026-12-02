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
using static Fluence.Wpf.Tests.Infrastructure.VisualTree;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests range limits and interaction with the two selection thumbs.
    /// </summary>
    public sealed class RangeSelectorTests : IAsyncLifetime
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
        /// The range rail and selection brushes update when the theme changes.
        /// </summary>
        [Fact]
        public Task RailAndSelectionBrushesFollowLiveThemeAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.RangeSelector selector = new() { LowerValue = 20, UpperValue = 60, Maximum = 80 };
                Window window = new() { Content = selector, Width = 300, Height = 140, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Border rail = Assert.IsType<Border>(selector.Template.FindName("PART_Rail", selector));
                    Border selection = Assert.IsType<Border>(selector.Template.FindName("PART_Selection", selector));
                    ThemeTestHelpers.ApplyStandardThemeCycle(_ =>
                    {
                        WpfTestSta.DrainDispatcher(window.Dispatcher);
                        BrushAssert.AssertBrushColor(rail.Background, "ControlStrongFillColorDefaultBrush");
                        BrushAssert.AssertBrushColor(selection.Background, "SliderTrackValueFillBrush");
                    });
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Changing the bounds or assigning an endpoint keeps the range ordered.
        /// </summary>
        [Fact]
        public Task EndpointAssignmentsAndChangingBoundsPreserveRangeOrderAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.RangeSelector selector = new() { LowerValue = 20, UpperValue = 60, Maximum = 80 };

                selector.LowerValue = 100;
                Assert.Equal(60, selector.LowerValue);
                selector.UpperValue = 0;
                Assert.Equal(60, selector.UpperValue);
                selector.Maximum = 40;
                Assert.Equal(40, selector.LowerValue);
                Assert.Equal(40, selector.UpperValue);
                selector.Minimum = 50;
                Assert.Equal(50, selector.Maximum);
                Assert.Equal(50, selector.LowerValue);
                Assert.Equal(50, selector.UpperValue);
                _ = Assert.Throws<ArgumentException>(() => selector.UpperValue = double.NaN);
                _ = Assert.Throws<ArgumentException>(() => selector.Minimum = double.NegativeInfinity);
                Assert.Equal(50, selector.UpperValue);
            });
        }

        /// <summary>
        /// Overlapping range thumbs expose separate automation providers for their values.
        /// </summary>
        [Fact]
        public Task CoincidentThumbsExposeIndependentRangeProvidersAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.RangeSelector selector = new() { LowerValue = 40, UpperValue = 40 };
                Window window = new() { Content = selector, Height = 140, Width = 300 };

                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    _ = selector.ApplyTemplate();
                    AutomationPeer peer = UIElementAutomationPeer.CreatePeerForElement(selector);
                    IList<AutomationPeer> children = Assert.IsType<IList<AutomationPeer>>(peer.GetChildren(), exactMatch: false);
                    Assert.Equal(2, children.Count);
                    Assert.Equal("Lower value", children[0].GetName());
                    Assert.Equal("Upper value", children[1].GetName());
                    Thumb lowerThumb = Assert.IsType<Thumb>(selector.LowerThumb, exactMatch: false);
                    Thumb upperThumb = Assert.IsType<Thumb>(selector.UpperThumb, exactMatch: false);
                    Assert.Same(children[0], UIElementAutomationPeer.CreatePeerForElement(lowerThumb));
                    Assert.Same(children[1], UIElementAutomationPeer.CreatePeerForElement(upperThumb));
                    Assert.True(lowerThumb.Focus());
                    Assert.True(children[0].HasKeyboardFocus());
                    Assert.Same(children[0], UIElementAutomationPeer.FromElement(Assert.IsType<UIElement>(Keyboard.FocusedElement, exactMatch: false)));
                    IRangeValueProvider lower = Assert.IsType<IRangeValueProvider>(children[0].GetPattern(PatternInterface.RangeValue), exactMatch: false);
                    IRangeValueProvider upper = Assert.IsType<IRangeValueProvider>(children[1].GetPattern(PatternInterface.RangeValue), exactMatch: false);

                    Assert.Equal(40, lower.Maximum);
                    Assert.Equal(40, upper.Minimum);
                    lower.SetValue(30);
                    Assert.Equal(30, selector.LowerValue);
                    Assert.Equal(40, selector.UpperValue);
                    upper.SetValue(75);
                    Assert.Equal(30, selector.LowerValue);
                    Assert.Equal(75, selector.UpperValue);
                    _ = Assert.Throws<ArgumentOutOfRangeException>(() => lower.SetValue(76));
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Dragging a range thumb respects its bounds and preserves its two-way binding.
        /// </summary>
        [Fact]
        public Task ThumbDragIsClampedAndPreservesTwoWayBindingAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                FrameworkElement model = new() { Width = 20.0 };
                Controls.RangeSelector selector = new() { UpperValue = 60.0, StepFrequency = 5.0 };
                _ = selector.SetBinding(Controls.RangeSelector.LowerValueProperty, new Binding(nameof(FrameworkElement.Width))
                {
                    Source = model,
                    Mode = BindingMode.TwoWay,
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
                });
                Window window = new() { Content = selector, Height = 140, Width = 300 };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Thumb lower = Assert.IsType<Thumb>(selector.LowerThumb, exactMatch: false);
                    lower.RaiseEvent(new DragDeltaEventArgs(500.0, 0.0) { RoutedEvent = Thumb.DragDeltaEvent });
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Equal(60.0, selector.LowerValue);
                    Assert.Equal(60.0, model.Width);

                    lower.RaiseEvent(new DragDeltaEventArgs(-30.0, 0.0) { RoutedEvent = Thumb.DragDeltaEvent });
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.InRange(selector.LowerValue, 0.0, 55.0);
                    Assert.Equal(selector.LowerValue, model.Width);
                    Assert.Equal(60.0, selector.UpperValue);
                    Assert.True(BindingOperations.IsDataBound(selector, Controls.RangeSelector.LowerValueProperty));
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Keyboard input moves only the range endpoint that holds focus.
        /// </summary>
        /// <param name="flow">The layout flow direction.</param>
        /// <param name="orientation">The layout orientation.</param>
        /// <param name="key">The key used for keyboard input.</param>
        /// <param name="expected">The expected result for these inputs.</param>
        [Theory]
        [InlineData(FlowDirection.LeftToRight, Orientation.Horizontal, Key.Right, 45)]
        [InlineData(FlowDirection.RightToLeft, Orientation.Horizontal, Key.Right, 35)]
        [InlineData(FlowDirection.LeftToRight, Orientation.Vertical, Key.Up, 45)]
        public Task KeyboardMovesOnlyTheFocusedEndpointAsync(FlowDirection flow, Orientation orientation, Key key, double expected)
        {
            return WpfTestSta.RunOnStaAsync(() =>
            {
                Controls.RangeSelector selector = new() { LowerValue = 40, UpperValue = 60, StepFrequency = 5, FlowDirection = flow, Orientation = orientation };
                Window window = new() { Content = selector, Height = 240, Width = 300 };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Thumb lower = Assert.IsType<Thumb>(selector.LowerThumb, exactMatch: false);
                    Assert.True(lower.Focusable);
                    Assert.True(Assert.IsType<Thumb>(selector.UpperThumb, exactMatch: false).Focusable);
                    KeyEventArgs args = new(Keyboard.PrimaryDevice, PresentationSource.FromVisual(lower), timestamp: 0, key)
                    {
                        RoutedEvent = Keyboard.PreviewKeyDownEvent,
                    };
                    lower.RaiseEvent(args);

                    Assert.True(args.Handled);
                    Assert.Equal(expected, selector.LowerValue);
                    Assert.Equal(60, selector.UpperValue);
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }
    }
}
