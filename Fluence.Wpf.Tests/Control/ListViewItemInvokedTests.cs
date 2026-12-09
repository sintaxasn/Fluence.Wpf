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

using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests item invocation from list view input.
    /// </summary>
    public sealed class ListViewItemInvokedTests : IClassFixture<LightThemeFixture>
    {
        /// <summary>
        /// Creates a test instance using the light-theme fixture shared by this class.
        /// </summary>
        /// <param name="fixture">The light-theme fixture shared by this test class.</param>
        public ListViewItemInvokedTests(LightThemeFixture fixture)
        {
            _ = fixture;
        }

        /// <summary>
        /// Invokes the current item on Enter only when its command can execute.
        /// </summary>
        [Fact]
        public Task EnterInvokesWithCurrentItemAndHonorsCanExecuteAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                object first = new();
                object second = new();
                Controls.ListView list = new() { ItemsSource = new[] { first, second }, SelectedIndex = 1 };
                RoutedCommand command = new();
                List<object?> invoked = [];
                bool canExecute = true;
                _ = list.CommandBindings.Add(new CommandBinding(command, (_, args) => invoked.Add(args.Parameter), (_, args) => args.CanExecute = canExecute));
                Controls.ListViewExtensions.SetItemInvokedCommand(list, command);
                Window window = new() { Content = list, Width = 300, Height = 160, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    ListViewItem row = Assert.IsType<ListViewItem>(list.ItemContainerGenerator.ContainerFromIndex(0), exactMatch: false);

                    InputSimulation.RaiseKeyEvent(row, Key.Enter, Keyboard.PreviewKeyDownEvent);
                    Assert.Same(first, Assert.Single(invoked));
                    Assert.Same(second, list.SelectedItem);

                    canExecute = false;
                    InputSimulation.RaiseKeyEvent(row, Key.Enter, Keyboard.PreviewKeyDownEvent);
                    Assert.Same(first, Assert.Single(invoked));

                    canExecute = true;
                    Controls.ListViewExtensions.SetItemInvokedCommand(list, value: null);
                    InputSimulation.RaiseKeyEvent(row, Key.Enter, Keyboard.PreviewKeyDownEvent);
                    Assert.Same(first, Assert.Single(invoked));
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Prevents embedded button clicks and background clicks from invoking the list row.
        /// </summary>
        [Fact]
        public Task EmbeddedButtonAndBackgroundNeverInvokeRowAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Button button = new() { Content = "Edit" };
                ListViewItem row = new() { Content = button };
                Controls.ListView list = new();
                _ = list.Items.Add(row);
                RoutedCommand command = new();
                int invocationCount = 0;
                _ = list.CommandBindings.Add(new CommandBinding(command, (_, _) => invocationCount++));
                Controls.ListViewExtensions.SetItemInvokedCommand(list, command);
                Window window = new() { Content = list, Width = 300, Height = 160, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    InputSimulation.RaiseKeyEvent(button, Key.Enter, Keyboard.PreviewKeyDownEvent);
                    InputSimulation.RaiseKeyEvent(list, Key.Enter, Keyboard.PreviewKeyDownEvent);
                    Assert.Equal(0, invocationCount);
                    InputSimulation.RaiseKeyEvent(row, Key.Enter, Keyboard.PreviewKeyDownEvent);
                    Assert.Equal(1, invocationCount);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }
    }
}
