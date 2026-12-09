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
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Data;
using System.Windows.Input;
using Fluence.Wpf.Controls;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests toggle state, commands, and presentation on an app bar.
    /// </summary>
    public sealed class AppBarToggleButtonTests : IClassFixture<LightThemeFixture>
    {
        /// <summary>
        /// Creates a test instance using the light-theme fixture shared by this class.
        /// </summary>
        /// <param name="fixture">The light-theme fixture shared by this test class.</param>
        public AppBarToggleButtonTests(LightThemeFixture fixture)
        {
            _ = fixture;
        }

        /// <summary>
        /// Preserves the checked binding and invokes the command once on a native click.
        /// </summary>
        [Fact]
        public Task AppBarToggle_NativeClickRetainsBindingAndInvokesOnceAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                System.Windows.Controls.Primitives.ToggleButton source = new() { IsChecked = false };
                ToggleProbe toggle = new() { Label = "Pin" };
                _ = toggle.SetBinding(System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty,
                    new Binding(nameof(source.IsChecked)) { Source = source, Mode = BindingMode.TwoWay });
                RoutedCommand command = new();
                int calls = 0;
                _ = toggle.CommandBindings.Add(new CommandBinding(command, (_, _) => calls++));
                toggle.Command = command;

                Window window = new() { Content = toggle, Width = 270, Height = 160, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    AutomationPeer peer = Assert.IsType<AutomationPeer>(UIElementAutomationPeer.CreatePeerForElement(toggle), exactMatch: false);
                    _ = Assert.IsType<IToggleProvider>(peer.GetPattern(PatternInterface.Toggle), exactMatch: false);
                    Assert.Equal("Pin", peer.GetName(), StringComparer.Ordinal);
                    AutomationProperties.SetName(toggle, "Pin this item");
                    Assert.Equal("Pin this item", peer.GetName(), StringComparer.Ordinal);

                    toggle.InvokeClick();
                    Assert.True(toggle.IsChecked);
                    Assert.True(source.IsChecked);
                    Assert.Equal(1, calls);
                    Assert.True(BindingOperations.IsDataBound(toggle, System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty));
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        private sealed class ToggleProbe : AppBarToggleButton
        {
            internal void InvokeClick()
            {
                OnClick();
            }
        }
    }
}
