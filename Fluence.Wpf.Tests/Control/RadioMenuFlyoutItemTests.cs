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
using System.Windows.Data;
using System.Windows.Input;
using Fluence.Wpf.Controls;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests exclusive selection among radio items in a menu flyout.
    /// </summary>
    public sealed class RadioMenuFlyoutItemTests : IClassFixture<LightThemeFixture>
    {
        /// <summary>
        /// Creates a test instance using the light-theme fixture shared by this class.
        /// </summary>
        /// <param name="fixture">The light-theme fixture shared by this test class.</param>
        public RadioMenuFlyoutItemTests(LightThemeFixture fixture)
        {
            _ = fixture;
        }

        /// <summary>
        /// Invoking a radio menu item groups it by its immediate owner and preserves its bindings.
        /// </summary>
        [Fact]
        public Task RadioMenu_UsesImmediateOwnerAndPreservesBindingsWhileInvokingAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                System.Windows.Controls.Primitives.ToggleButton firstValue = new() { IsChecked = true };
                System.Windows.Controls.Primitives.ToggleButton secondValue = new() { IsChecked = false };
                MenuProbe first = new() { Header = "Compact", GroupName = "Density" };
                MenuProbe second = new() { Header = "Roomy", GroupName = "Density" };
                MenuProbe nested = new() { Header = "Nested", GroupName = "Density", IsChecked = true };
                MenuProbe otherOwner = new() { Header = "Other", GroupName = "Density", IsChecked = true };
                _ = first.SetBinding(System.Windows.Controls.MenuItem.IsCheckedProperty,
                    new Binding(nameof(firstValue.IsChecked)) { Source = firstValue, Mode = BindingMode.TwoWay });
                _ = second.SetBinding(System.Windows.Controls.MenuItem.IsCheckedProperty,
                    new Binding(nameof(secondValue.IsChecked)) { Source = secondValue, Mode = BindingMode.TwoWay });
                RoutedCommand command = new();
                int invocations = 0;
                _ = second.CommandBindings.Add(new CommandBinding(command, (_, _) => invocations++));
                second.Command = command;

                System.Windows.Controls.MenuItem submenu = new() { Header = "Submenu" };
                _ = submenu.Items.Add(nested);
                System.Windows.Controls.Menu mainMenu = new();
                _ = mainMenu.Items.Add(first);
                _ = mainMenu.Items.Add(second);
                _ = mainMenu.Items.Add(submenu);
                MenuItem checkable = new() { Header = "Show details", IsCheckable = true, IsChecked = true };
                _ = mainMenu.Items.Add(checkable);
                System.Windows.Controls.Menu separateMenu = new();
                _ = separateMenu.Items.Add(otherOwner);
                System.Windows.Controls.StackPanel layout = new();
                _ = layout.Children.Add(mainMenu);
                _ = layout.Children.Add(separateMenu);

                Window window = new() { Content = layout, Width = 320, Height = 200, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.True(first.IsChecked);
                    Assert.False(second.IsChecked);
                    Assert.Equal("\uE915", GetCheckedGlyph(first));
                    Assert.Equal("\uE73E", GetCheckedGlyph(checkable));

                    second.InvokeClick();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.False(first.IsChecked);
                    Assert.True(second.IsChecked);
                    Assert.True(nested.IsChecked);
                    Assert.True(otherOwner.IsChecked);
                    Assert.False(firstValue.IsChecked);
                    Assert.True(secondValue.IsChecked);
                    Assert.True(BindingOperations.IsDataBound(first, System.Windows.Controls.MenuItem.IsCheckedProperty));
                    Assert.True(BindingOperations.IsDataBound(second, System.Windows.Controls.MenuItem.IsCheckedProperty));
                    Assert.Equal(1, invocations);

                    second.InvokeClick();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.True(second.IsChecked);
                    Assert.True(secondValue.IsChecked);
                    Assert.Equal(2, invocations);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        private static string GetCheckedGlyph(MenuItem item)
        {
            _ = item.ApplyTemplate();
            System.Windows.Controls.TextBlock glyph = Assert.IsType<System.Windows.Controls.TextBlock>(item.Template.FindName("CheckMark", item));
            return glyph.Text;
        }

        private sealed class MenuProbe : RadioMenuFlyoutItem
        {
            internal void InvokeClick()
            {
                OnClick();
            }
        }
    }
}
