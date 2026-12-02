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
using System.Windows.Input;
using System.Windows.Media;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests settings card content, layout, and interaction.
    /// </summary>
    public sealed class SettingsCardTests : IAsyncLifetime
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
        /// The settings card surface follows changes to the active theme.
        /// </summary>
        [Fact]
        public Task CardSurfaceFollowsLiveThemeAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.SettingsCard card = new() { Header = "Privacy", Description = "Current policy" };
                Window window = new() { Content = card, Width = 280, Height = 120, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Border surface = Assert.IsType<Border>(card.Template.FindName("CardSurface", card));
                    Color light = BrushAssert.SolidColor(surface.Background);
                    BrushAssert.AssertBrushColor(surface.Background, "CardBackgroundFillColorDefaultBrush");
                    BrushAssert.AssertBrushColor(surface.BorderBrush, "CardStrokeColorDefaultBrush");

                    ThemeTestHelpers.ApplyStandardThemeCycle(theme =>
                    {
                        WpfTestSta.DrainDispatcher(window.Dispatcher);
                        BrushAssert.AssertBrushColor(surface.Background, "CardBackgroundFillColorDefaultBrush");
                        BrushAssert.AssertBrushColor(surface.BorderBrush, "CardStrokeColorDefaultBrush");
                        if (theme is ApplicationTheme.Dark)
                        {
                            Assert.NotEqual(light, BrushAssert.SolidColor(surface.Background));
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
        /// The card's command region and embedded controls handle input independently.
        /// </summary>
        [Fact]
        public Task CommandRegionAndEmbeddedContentAreIndependentAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.ToggleSwitch embedded = new();
                Border icon = new() { Width = 12.0, Height = 12.0 };
                Controls.SettingsCard card = new() { Header = "Privacy", Description = "Privacy settings", Icon = icon, Content = embedded, Width = 240.0 };
                Window window = new() { Content = card, ShowActivated = false };
                int invoked = 0;
                RoutedCommand command = new();
                _ = window.CommandBindings.Add(new CommandBinding(command, (_, _) => invoked++));
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Button action = Assert.IsType<Button>(card.Template.FindName("CommandButton", card));
                    FrameworkElement passiveHeader = Assert.IsType<ContentPresenter>(card.Template.FindName("PassiveHeader", card));
                    Assert.False(action.IsVisible);
                    Assert.True(passiveHeader.IsVisible);
                    Assert.Contains(icon, VisualTree.FindVisualChildren<Border>(passiveHeader));

                    card.CommandTarget = window;
                    card.Command = command;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.True(action.IsVisible);
                    Assert.False(passiveHeader.IsVisible);
                    Assert.Contains(icon, VisualTree.FindVisualChildren<Border>(action));
                    Assert.DoesNotContain(embedded, VisualTree.FindVisualChildren<Controls.ToggleSwitch>(action));

                    ButtonAutomationPeer peer = new(action);
                    IInvokeProvider provider = Assert.IsType<IInvokeProvider>(peer.GetPattern(PatternInterface.Invoke), exactMatch: false);
                    provider.Invoke();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Equal(1, invoked);
                    Assert.Same(embedded, card.Content);
                    Assert.False(embedded.IsChecked);

                    card.Command = null;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.False(action.IsVisible);
                    Assert.True(passiveHeader.IsVisible);
                    Assert.Contains(icon, VisualTree.FindVisualChildren<Border>(passiveHeader));
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// The settings card's command region routes to its command binding without an explicit target.
        /// </summary>
        [Fact]
        public Task CommandRegionRoutesToCardBindingWithoutExplicitTargetAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                TextBox focusSink = new() { Text = "Other setting" };
                TextBox updateDetailsTextBox = new();
                Controls.SettingsCard card = new()
                {
                    Header = "Background updates",
                    Command = ApplicationCommands.Properties,
                    Content = new Controls.ToggleSwitch(),
                };
                _ = card.CommandBindings.Add(new CommandBinding(
                    ApplicationCommands.Properties,
                    (_, _) => updateDetailsTextBox.Text = "Background updates are enabled."));
                StackPanel content = new() { Children = { focusSink, card, updateDetailsTextBox } };
                Window window = new() { Content = content, Width = 350, Height = 180 };

                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    _ = focusSink.Focus();
                    Button action = Assert.IsType<Button>(card.Template.FindName("CommandButton", card));
                    ButtonAutomationPeer peer = new(action);
                    IInvokeProvider provider = Assert.IsType<IInvokeProvider>(peer.GetPattern(PatternInterface.Invoke), exactMatch: false);

                    provider.Invoke();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    Assert.Equal("Background updates are enabled.", updateDetailsTextBox.Text);
                    Assert.False(((Controls.ToggleSwitch)card.Content).IsChecked);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }
    }
}
