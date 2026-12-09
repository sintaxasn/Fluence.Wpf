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
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using Fluence.Wpf.Helpers;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests command bar items, overflow, and invocation.
    /// </summary>
    public sealed class CommandBarTests : IClassFixture<LightThemeFixture>
    {
        /// <summary>
        /// Creates a test instance using the light-theme fixture shared by this class.
        /// </summary>
        /// <param name="fixture">The light-theme fixture shared by this test class.</param>
        public CommandBarTests(LightThemeFixture fixture)
        {
            _ = fixture;
        }

        /// <summary>
        /// Preserves the bar's data context on inline items in each command presentation.
        /// </summary>
        [Fact]
        public Task InlineCommandItems_InheritCommandBarDataContextAcrossPresentationsAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                const string markup = "<fluence:CommandBar xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:fluence=\"http://schemas.fluencewpf.com\">\n" +
                    "    <fluence:CommandBar.PrimaryItemsSource>\n" +
                    "        <fluence:CommandBarItemCollection>\n" +
                    "            <fluence:CommandBarItem Label=\"{Binding Content}\" Command=\"{Binding Command}\" />\n" +
                    "        </fluence:CommandBarItemCollection>\n" +
                    "    </fluence:CommandBar.PrimaryItemsSource>\n" +
                    "    <fluence:CommandBar.SecondaryItemsSource>\n" +
                    "        <fluence:CommandBarItemCollection>\n" +
                    "            <fluence:CommandBarItem Label=\"{Binding Name}\" Command=\"{Binding Command}\" />\n" +
                    "        </fluence:CommandBarItemCollection>\n" +
                    "    </fluence:CommandBar.SecondaryItemsSource>\n" +
                    "</fluence:CommandBar>";
                Controls.CommandBar bar = Assert.IsType<Controls.CommandBar>(XamlReader.Parse(markup));
                RoutedCommand command = new();
                _ = bar.CommandBindings.Add(new CommandBinding(command, static (_, _) => { }));
                bar.DataContext = new Button { Content = "Primary label", Name = "SecondaryLabel", Command = command };
                Window window = new() { Content = bar, Width = 300, Height = 180, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Panel primary = Assert.IsType<StackPanel>(bar.Template.FindName("PART_PrimaryCommands", bar));
                    Controls.AppBarButton button = Assert.IsType<Controls.AppBarButton>(Assert.Single(primary.Children.Cast<UIElement>()));
                    Assert.Same(bar, button.CommandTarget);
                    Assert.True(button.IsEnabled);
                    Assert.Equal("Primary label", button.Label, StringComparer.Ordinal);
                    Assert.Same(command, button.Command);

                    ButtonBase more = Assert.IsType<ButtonBase>(bar.Template.FindName("PART_MoreButton", bar), exactMatch: false);
                    more.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, more));
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Controls.ContextMenu popup = Assert.IsType<Controls.ContextMenu>(bar.OverflowMenu);
                    Controls.MenuItem menuItem = Assert.IsType<Controls.MenuItem>(popup.Items[0]);
                    Assert.Equal("SecondaryLabel", Assert.IsType<string>(menuItem.Header), StringComparer.Ordinal);
                    Assert.Same(command, menuItem.Command);
                    Assert.Same(bar, menuItem.CommandTarget);
                    popup.IsOpen = false;

                    bar.DataContext = new Button { Content = "Updated label", Name = "UpdatedSecondary", Command = command };
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Equal("Updated label", button.Label, StringComparer.Ordinal);
                    Controls.CommandBarItemCollection secondary = Assert.IsType<Controls.CommandBarItemCollection>(bar.SecondaryItemsSource);
                    Assert.Equal("UpdatedSecondary", secondary[0].Label, StringComparer.Ordinal);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Allows the toggle command descriptor and its containing collection to be edited.
        /// </summary>
        [Fact]
        public Task ToggleDescriptor_AndItsCollectionRemainWritableAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.CommandBarItem toggle = new() { IsToggle = true };
                Controls.CommandBarItemCollection items = [toggle];
                Assert.False(toggle.CanFreeze);
                Assert.False(items.CanFreeze);
                _ = Assert.Throws<InvalidOperationException>(toggle.Freeze);

                toggle.IsChecked = true;
                Assert.True(toggle.IsChecked);
                Controls.CommandBarItemCollection clone = Assert.IsType<Controls.CommandBarItemCollection>(items.Clone());
                Assert.True(clone[0].IsChecked);
                Assert.NotSame(toggle, clone[0]);

                Controls.CommandBarItem push = new();
                push.Freeze();
                Assert.True(push.IsFrozen);

                Controls.CommandBarItem subscribed = new() { Label = "Subscribed" };
                ObservableCollection<Controls.CommandBarItem> source = [subscribed];
                Controls.CommandBar bar = new() { PrimaryItemsSource = source };
                Window window = new() { Content = bar, Width = 300, Height = 150, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    subscribed.Freeze();
                    source.Clear();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Empty(source);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Moves commands into overflow by priority while preserving their declared order.
        /// </summary>
        [Fact]
        public Task Partition_UsesPriorityAndPreservesAuthoredOrderAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.CommandBarItem first = new() { Label = "First" };
                Controls.CommandBarItem separator = new() { IsSeparator = true };
                Controls.CommandBarItem important = new() { Label = "Important", OverflowPriority = 10 };
                Controls.CommandBarItem last = new() { Label = "Last" };
                Controls.CommandBarItem secondary = new() { Label = "Secondary" };
                Controls.CommandBarItem[] all = [separator, first, separator, separator, important, last, separator];

                (List<Controls.CommandBarItem> widePrimary, List<Controls.CommandBarItem> wideOverflow) = CommandBarOverflowLayout.Partition(all, [secondary], width: 170);
                Assert.Equal([first, separator, important, last], widePrimary);
                Assert.Equal([secondary], wideOverflow);

                (List<Controls.CommandBarItem> narrowPrimary, List<Controls.CommandBarItem> narrowOverflow) = CommandBarOverflowLayout.Partition(all, [secondary], width: 80);
                Assert.Equal([important], narrowPrimary);
                Assert.Equal([first, separator, last, secondary], narrowOverflow);
            });
        }

        /// <summary>
        /// Repartitions commands when the bar resizes and when the observable item source changes.
        /// </summary>
        [Fact]
        public Task CommandBar_RespondsToResizeAndObservableSourceReplacementAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.CommandBarItem first = new() { Label = "First" };
                Controls.CommandBarItem important = new() { Label = "Important", OverflowPriority = 10 };
                Controls.CommandBarItem replacement = new() { Label = "Replacement", OverflowPriority = 20 };
                ObservableCollection<Controls.CommandBarItem> source = [first, important];
                Controls.CommandBar bar = new()
                {
                    PrimaryItemsSource = source,
                    SecondaryItemsSource = [new Controls.CommandBarItem { Label = "More", IsEnabled = false }],
                    Width = 160,
                };
                Window window = new() { Content = bar, Width = 300, Height = 180, ShowActivated = false };

                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    Panel primary = Assert.IsType<StackPanel>(bar.Template.FindName("PART_PrimaryCommands", bar));
                    Assert.Equal(["First", "Important"], primary.Children.OfType<Controls.AppBarButton>().Select(static button => button.Label), StringComparer.Ordinal);

                    bar.Width = 80;
                    window.UpdateLayout();
                    Assert.Equal("Important", Assert.IsType<Controls.AppBarButton>(Assert.Single(primary.Children.Cast<UIElement>())).Label, StringComparer.Ordinal);

                    bar.PrimaryItemsSource = new ObservableCollection<Controls.CommandBarItem> { replacement, first };
                    source.Clear();
                    window.UpdateLayout();
                    Assert.Equal("Replacement", Assert.IsType<Controls.AppBarButton>(Assert.Single(primary.Children.Cast<UIElement>())).Label, StringComparer.Ordinal);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Invokes an overflow command once and keeps disabled items unavailable.
        /// </summary>
        [Fact]
        public Task Overflow_MenuInvokesItsCommandOnceAndKeepsDisabledItemsDisabledAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                int invocations = 0;
                RoutedCommand command = new();
                Controls.CommandBar bar = new()
                {
                    SecondaryItemsSource =
                    [
                        new Controls.CommandBarItem { Label = "Run", Command = command },
                        new Controls.CommandBarItem { Label = "Unavailable", IsEnabled = false, Command = command },
                    ],
                };
                _ = bar.CommandBindings.Add(new CommandBinding(command, (_, _) => invocations++));
                Window window = new() { Content = bar, Width = 300, Height = 180, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    ButtonBase more = Assert.IsType<ButtonBase>(bar.Template.FindName("PART_MoreButton", bar), exactMatch: false);
                    more.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, more));
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    Controls.ContextMenu popup = Assert.IsType<Controls.ContextMenu>(bar.OverflowMenu);
                    Controls.MenuItem available = Assert.IsType<Controls.MenuItem>(popup.Items[0]);
                    Controls.MenuItem unavailable = Assert.IsType<Controls.MenuItem>(popup.Items[1]);
                    Assert.True(available.IsEnabled);
                    Assert.False(unavailable.IsEnabled);
                    AutomationPeer peer = Assert.IsType<AutomationPeer>(UIElementAutomationPeer.CreatePeerForElement(available), exactMatch: false);
                    IInvokeProvider provider = Assert.IsType<IInvokeProvider>(peer.GetPattern(PatternInterface.Invoke), exactMatch: false);
                    provider.Invoke();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Equal(1, invocations);
                    Assert.False(popup.IsOpen);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }
    }
}
