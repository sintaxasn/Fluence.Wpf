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
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;
using static Fluence.Wpf.Tests.Infrastructure.VisualTree;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests synchronization between the swatch, picker, and selected color.
    /// </summary>
    public sealed class ColorPickerButtonTests : IAsyncLifetime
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
        /// Refreshes the color picker button's background when the active theme changes.
        /// </summary>
        [Fact]
        public Task LiveBackgroundFollowsThemeAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.ColorPickerButton control = new();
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
                    CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Updates the closed button's swatch when the bound color changes.
        /// </summary>
        [Fact]
        public Task SwatchReflectsModelChangesWhileClosedAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                SolidColorBrush model = new(Colors.Teal);
                Controls.ColorPickerButton button = new();
                _ = button.SetBinding(Controls.ColorPickerButton.ColorProperty, new Binding(nameof(SolidColorBrush.Color)) { Source = model });
                Window window = new() { Content = button, Height = 150, Width = 240 };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    _ = button.ApplyTemplate();
                    Border swatch = Assert.IsType<Border>(button.Template.FindName("Swatch", button));
                    Assert.Equal(BindingStatus.Active,
                        Assert.IsType<BindingExpression>(BindingOperations.GetBindingExpression(swatch, Border.BackgroundProperty)).Status);
                    Assert.Equal(Colors.Teal, GetSwatchColor(button));
                    model.Color = Color.FromArgb(0x70, 0x00, 0x00, 0x80);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Equal(model.Color, GetSwatchColor(button));
                    Assert.Null(button.PickerFlyout);
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Writes picker edits through the color binding and restores that color when reopened.
        /// </summary>
        [Fact]
        public Task PickerEditingUpdatesBindingAndReopeningKeepsColorAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                SolidColorBrush model = new(Colors.Teal);
                Controls.ColorPickerButton button = new() { IsAlphaEnabled = true };
                _ = button.SetBinding(Controls.ColorPickerButton.ColorProperty, new Binding(nameof(SolidColorBrush.Color)) { Source = model });
                Window window = new() { Content = button, Height = 320, Width = 440 };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    AutomationPeer peer = UIElementAutomationPeer.CreatePeerForElement(button);
                    Assert.Equal("Choose color", peer.GetName());
                    IExpandCollapseProvider provider = Assert.IsType<IExpandCollapseProvider>(peer.GetPattern(PatternInterface.ExpandCollapse), exactMatch: false);
                    provider.Expand();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Controls.Flyout flyout = Assert.IsType<Controls.Flyout>(button.PickerFlyout);
                    Controls.ColorPicker picker = Assert.IsType<Controls.ColorPicker>(flyout.Content);
                    Assert.True(picker.IsAlphaEnabled);
                    Assert.Equal(Colors.Teal, picker.Color);

                    picker.SetCurrentValue(Controls.ColorPicker.ColorProperty, Colors.Purple);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Equal(Colors.Purple, model.Color);

                    FrameworkElement presenter = Assert.IsType<FrameworkElement>(flyout.Presenter, exactMatch: false);
                    KeyEventArgs escape = new(Keyboard.PrimaryDevice, PresentationSource.FromVisual(presenter), timestamp: 0, Key.Escape)
                    {
                        RoutedEvent = Keyboard.PreviewKeyDownEvent,
                    };
                    presenter.RaiseEvent(escape);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.False(flyout.IsOpen);
                    Assert.True(escape.Handled);
                    Assert.True(BindingOperations.IsDataBound(button, Controls.ColorPickerButton.ColorProperty));

                    provider.Expand();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Same(picker, flyout.Content);
                    Assert.Equal(Colors.Purple, picker.Color);
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Prefers the visible or associated label over the default automation name.
        /// </summary>
        [Fact]
        public Task AutomationUsesTheVisibleOrAssociatedLabelBeforeTheDefaultAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.ColorPickerButton background = new() { Content = "Background" };
                Controls.ColorPickerButton foreground = new();
                TextBlock label = new() { Text = "Text color" };
                AutomationProperties.SetLabeledBy(foreground, label);
                StackPanel panel = new() { Children = { background, label, foreground } };
                Window window = new() { Content = panel, ShowActivated = false };

                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    // WPF resolves LabeledBy through the label's existing automation peer.
                    AutomationPeer labelPeer = Assert.IsType<AutomationPeer>(UIElementAutomationPeer.CreatePeerForElement(label), exactMatch: false);
                    AutomationPeer backgroundPeer = UIElementAutomationPeer.CreatePeerForElement(background);
                    AutomationPeer foregroundPeer = UIElementAutomationPeer.CreatePeerForElement(foreground);
                    Assert.Equal("Background", backgroundPeer.GetName());
                    Assert.Same(labelPeer, foregroundPeer.GetLabeledBy());
                    Assert.Equal("Text color", foregroundPeer.GetName());
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }

        private static Color GetSwatchColor(Controls.ColorPickerButton button)
        {
            Border swatch = Assert.IsType<Border>(button.Template.FindName("Swatch", button));
            return Assert.IsType<SolidColorBrush>(swatch.Background).Color;
        }
    }
}
