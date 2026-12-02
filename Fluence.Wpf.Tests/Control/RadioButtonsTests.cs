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

using System.Collections.ObjectModel;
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
    /// Tests exclusive selection and layout in a radio-button group.
    /// </summary>
    public sealed class RadioButtonsTests : IAsyncLifetime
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
        /// The radio group foreground follows the active theme.
        /// </summary>
        [Fact]
        public Task LiveForegroundFollowsThemeAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.RadioButtons control = new();
                Window window = new() { Content = control, Width = 320, Height = 180, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    System.Windows.Media.Color light = BrushAssert.SolidColor(control.Foreground);
                    ThemeTestHelpers.ApplyStandardThemeCycle(theme =>
                    {
                        WpfTestSta.DrainDispatcher(window.Dispatcher);
                        BrushAssert.AssertBrushColor(control.Foreground, "TextFillColorPrimaryBrush");
                        if (theme is ApplicationTheme.Dark)
                        {
                            Assert.NotEqual(light, BrushAssert.SolidColor(control.Foreground));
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
        /// Generated radio options support independent group selection and native automation.
        /// </summary>
        [Fact]
        public Task GeneratedOptionsUseIndependentNativeSelectionAndAutomationAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                ObservableCollection<string> options = ["Name", "Size", "Date"];
                Controls.RadioButtons left = new() { Header = "Sort", ItemsSource = options };
                Controls.RadioButtons right = new() { Header = "Grouping", ItemsSource = options, SelectedIndex = 1 };
                left.SelectionMode = SelectionMode.Multiple;
                StackPanel rows = new();
                _ = rows.Children.Add(left);
                _ = rows.Children.Add(right);

                ToggleButton checkedState = new() { IsChecked = true };
                RadioButton authored = new() { Content = "Exact match" };
                _ = authored.SetBinding(ToggleButton.IsCheckedProperty, new Binding(nameof(ToggleButton.IsChecked))
                {
                    Source = checkedState,
                    Mode = BindingMode.TwoWay,
                });
                Controls.RadioButtons mixed = new() { Header = "Matching" };
                _ = mixed.Items.Add(authored);
                _ = mixed.Items.Add("Any match");
                _ = rows.Children.Add(mixed);

                Window window = new() { Content = rows, Width = 260, Height = 430 };

                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    ListBoxItem first = Assert.IsType<ListBoxItem>(left.ItemContainerGenerator.ContainerFromIndex(0), exactMatch: false);
                    ListBoxItem second = Assert.IsType<ListBoxItem>(left.ItemContainerGenerator.ContainerFromIndex(1), exactMatch: false);
                    Controls.RadioButton firstRadio = Assert.IsType<Controls.RadioButton>(
                        VisualTree.FindVisualChild<RadioButton>(first), exactMatch: false);
                    Controls.RadioButton secondRadio = Assert.IsType<Controls.RadioButton>(
                        VisualTree.FindVisualChild<RadioButton>(second), exactMatch: false);
                    Assert.False(firstRadio.Focusable);
                    Assert.False(firstRadio.IsTabStop);
                    Assert.Equal(KeyboardNavigationMode.None, KeyboardNavigation.GetTabNavigation(first));
                    Assert.Equal("Name", firstRadio.Content);
                    first.SetCurrentValue(ListBoxItem.IsSelectedProperty, value: true);
                    Assert.True(firstRadio.IsChecked);
                    secondRadio.SetCurrentValue(ToggleButton.IsCheckedProperty, value: true);
                    Assert.False(first.IsSelected);
                    Assert.False(firstRadio.IsChecked);
                    Assert.True(secondRadio.IsChecked);
                    Assert.Equal(SelectionMode.Single, left.SelectionMode);
                    Assert.Equal("Size", left.SelectedItem);

                    right.SelectedIndex = 2;
                    Assert.Equal("Size", left.SelectedItem);
                    Assert.Equal("Date", right.SelectedItem);

                    AutomationPeer peer = Assert.IsType<AutomationPeer>(UIElementAutomationPeer.CreatePeerForElement(left), exactMatch: false);
                    Assert.Equal("Sort", peer.GetName());
                    Assert.Equal(AutomationControlType.Group, peer.GetAutomationControlType());
                    ISelectionProvider provider = Assert.IsType<ISelectionProvider>(peer.GetPattern(PatternInterface.Selection), exactMatch: false);
                    _ = Assert.Single(provider.GetSelection());
                    AutomationPeer option = Assert.IsType<AutomationPeer>(peer.GetChildren()?[0], exactMatch: false);
                    Assert.Equal(AutomationControlType.RadioButton, option.GetAutomationControlType());
                    Assert.Equal("Name", option.GetName());
                    Assert.DoesNotContain(option.GetChildren() ?? [], static child => child.GetAutomationControlType() is AutomationControlType.RadioButton);
                    ISelectionItemProvider selection = Assert.IsType<ISelectionItemProvider>(
                        option.GetPattern(PatternInterface.SelectionItem), exactMatch: false);
                    selection.Select();
                    Assert.Equal("Name", left.SelectedItem);
                    Assert.True(firstRadio.IsChecked);
                    left.SelectedIndex = 1;

                    ListBoxItem authoredContainer = Assert.IsType<ListBoxItem>(mixed.ItemContainerGenerator.ContainerFromIndex(0), exactMatch: false);
                    Assert.Same(authored, VisualTree.FindVisualChild<RadioButton>(authoredContainer));
                    Assert.Null(VisualTree.FindVisualChild<Controls.RadioButtonsOption>(authoredContainer));
                    Assert.Same(authored, mixed.SelectedItem);
                    mixed.SelectedIndex = 1;
                    Assert.False(authored.IsChecked);
                    Assert.False(checkedState.IsChecked);
                    authored.SetCurrentValue(ToggleButton.IsCheckedProperty, value: true);
                    Assert.Same(authored, mixed.SelectedItem);
                    Assert.True(checkedState.IsChecked);
                    Assert.True(BindingOperations.IsDataBound(authored, ToggleButton.IsCheckedProperty));

                    authored.IsEnabled = false;
                    Assert.False(authoredContainer.Focusable);
                    authored.IsEnabled = true;
                    Assert.True(authoredContainer.Focusable);

                    authored.SetCurrentValue(ToggleButton.IsCheckedProperty, value: false);
                    Assert.Null(mixed.SelectedItem);
                    options.RemoveAt(1);
                    Assert.Null(left.SelectedItem);
                    Assert.Equal("Date", right.SelectedItem);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Moving radio options isolates their groups and restores their original group names on removal.
        /// </summary>
        [Fact]
        public Task AuthoredGroupNamesAreIsolatedAndRestoredAfterMovingOptionsAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                TextBox groupNameSource = new() { Text = "Shared" };
                RadioButton first = new() { Content = "First" };
                _ = first.SetBinding(RadioButton.GroupNameProperty, new Binding(nameof(TextBox.Text))
                {
                    Source = groupNameSource,
                    Mode = BindingMode.TwoWay,
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
                });
                RadioButton second = new() { Content = "Second", GroupName = "Shared" };
                RadioButton standalone = new() { Content = "Standalone", GroupName = "Shared" };
                Controls.ListBoxItem secondItem = new() { Content = second };
                Controls.RadioButtons left = new();
                Controls.RadioButtons right = new();
                _ = left.Items.Add(first);
                _ = right.Items.Add(secondItem);
                StackPanel rows = new();
                _ = rows.Children.Add(left);
                _ = rows.Children.Add(right);
                _ = rows.Children.Add(standalone);
                Window window = new()
                {
                    Content = rows,
                    Width = 280,
                    Height = 230,
                    ShowActivated = false,
                    ShowInTaskbar = false,
                    Opacity = 0,
                };

                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    first.IsChecked = true;
                    second.IsChecked = true;
                    standalone.IsChecked = true;
                    Assert.Same(first, left.SelectedItem);
                    Assert.Same(secondItem, right.SelectedItem);
                    Assert.True(first.IsChecked);
                    Assert.True(second.IsChecked);
                    Assert.True(standalone.IsChecked);
                    Assert.True(BindingOperations.IsDataBound(first, RadioButton.GroupNameProperty));
                    Assert.Equal("Shared", groupNameSource.Text);

                    groupNameSource.Text = "Changed";
                    Assert.Empty(first.GroupName);
                    left.Items.Remove(first);
                    Assert.Equal("Changed", first.GroupName);
                    _ = right.Items.Add(first);
                    Assert.Empty(first.GroupName);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    first.IsChecked = true;
                    Assert.Same(first, right.SelectedItem);
                    Assert.False(second.IsChecked);
                    Assert.True(standalone.IsChecked);

                    right.Items.Clear();
                    Assert.Equal("Changed", first.GroupName);
                    Assert.Equal("Shared", second.GroupName);
                    Assert.True(BindingOperations.IsDataBound(first, RadioButton.GroupNameProperty));
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    _ = rows.Children.Add(first);
                    standalone.GroupName = "Changed";
                    first.SetCurrentValue(ToggleButton.IsCheckedProperty, value: false);
                    first.SetCurrentValue(ToggleButton.IsCheckedProperty, value: true);
                    Assert.False(standalone.IsChecked);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Replacing wrapped content restores the old radio's group and isolates the replacement.
        /// </summary>
        [Fact]
        public Task ReplacingWrappedRadioContentRestoresOldGroupAndIsolatesNewRadioAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                TextBox groupNameSource = new() { Text = "Shared" };
                RadioButton first = new() { Content = "First" };
                _ = first.SetBinding(RadioButton.GroupNameProperty, new Binding(nameof(TextBox.Text))
                {
                    Source = groupNameSource,
                    Mode = BindingMode.TwoWay,
                });
                RadioButton replacement = new() { Content = "Replacement", GroupName = "Shared" };
                RadioButton standalone = new() { Content = "Standalone", GroupName = "Shared" };
                Controls.ListBoxItem wrapper = new() { Content = "Loading" };
                Controls.RadioButtons group = new();
                _ = group.Items.Add(wrapper);
                StackPanel rows = new();
                _ = rows.Children.Add(group);
                _ = rows.Children.Add(standalone);
                Window window = new()
                {
                    Content = rows,
                    Width = 280,
                    Height = 180,
                    ShowActivated = false,
                    ShowInTaskbar = false,
                    Opacity = 0,
                };

                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    standalone.IsChecked = true;
                    wrapper.Content = first;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    first.IsChecked = true;
                    Assert.True(standalone.IsChecked);
                    Assert.Empty(first.GroupName);
                    Assert.Same(wrapper, group.SelectedItem);

                    wrapper.Content = replacement;
                    Assert.Equal("Shared", first.GroupName);
                    Assert.True(BindingOperations.IsDataBound(first, RadioButton.GroupNameProperty));
                    Assert.Empty(replacement.GroupName);
                    Assert.True(replacement.IsChecked);
                    Assert.Same(wrapper, group.SelectedItem);
                    Assert.True(standalone.IsChecked);

                    group.Items.Clear();
                    Assert.Equal("Shared", replacement.GroupName);
                    wrapper.Content = first;
                    Assert.Equal("Shared", first.GroupName);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }
    }
}
