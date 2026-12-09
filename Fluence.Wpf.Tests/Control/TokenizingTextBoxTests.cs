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
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests token creation, removal, and editing.
    /// </summary>
    public sealed class TokenizingTextBoxTests : IAsyncLifetime
    {
        private static readonly string[] ParisSuggestions = ["Paris, France"];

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
        /// The tokenizing text box background follows the active theme.
        /// </summary>
        [Fact]
        public Task LiveBackgroundFollowsThemeAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.TokenizingTextBox control = new();
                Window window = new() { Content = control, Width = 320, Height = 180, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    System.Windows.Media.Color light = BrushAssert.SolidColor(control.Background);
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
        /// Delimited text is trimmed and deduplicated while the unfinished tail remains editable.
        /// </summary>
        [Fact]
        public Task DelimitedInputTrimsDeduplicatesAndKeepsPendingTailAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.TokenizingTextBox box = new();
                IList<string> items = Assert.IsType<IList<string>>(box.Tokens, exactMatch: false);

                box.ReplacePendingText(" Alpha ; BETA,alpha,, pending", commitLast: false);
                Assert.Equal(["Alpha", "BETA"], items, StringComparer.Ordinal);
                Assert.Equal(" pending", box.Text);

                box.ReplacePendingText(box.Text, commitLast: true);
                Assert.Equal(["Alpha", "BETA", "pending"], items, StringComparer.Ordinal);
                Assert.Equal(string.Empty, box.Text);

                Controls.TokenizingTextBox separate = new();
                Assert.Empty(Assert.IsType<IList<string>>(separate.Tokens, exactMatch: false));
                box.Tokens = Array.AsReadOnly(["Fixed"]);
                box.Text = "Unchanged";
                box.ReplacePendingText("New", commitLast: true);
                Assert.Equal("Unchanged", box.Text);
            });
        }

        /// <summary>
        /// Enter commits a token and unmodified Backspace removes the last token only when the editor is empty.
        /// </summary>
        [Fact]
        public Task EnterCommitsAndBackspaceRemovesLastTokenOnlyWithEmptyInputAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.TokenizingTextBox box = new() { Text = "Alpha" };
                IList<string> items = Assert.IsType<IList<string>>(box.Tokens, exactMatch: false);
                Window window = new() { Content = box, Width = 320, Height = 180, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Controls.AutoSuggestBox input = Assert.IsType<Controls.AutoSuggestBox>(box.Template.FindName("PART_Input", box));
                    TextBox textBox = Assert.IsType<TextBox>(input.Template.FindName("PART_TextBox", input), exactMatch: false);
                    InputSimulation.RaiseKeyEvent(textBox, Key.Enter, Keyboard.PreviewKeyDownEvent);
                    Assert.Equal("Alpha", Assert.Single(items));
                    Assert.Equal(string.Empty, box.Text);

                    box.Text = "Pending";
                    InputSimulation.RaiseKeyEvent(textBox, Key.Back, Keyboard.PreviewKeyDownEvent);
                    Assert.Equal("Alpha", Assert.Single(items));

                    box.Text = string.Empty;
                    using (WpfTestSta.UseSyntheticKeyModifiers(ModifierKeys.Shift))
                    {
                        InputSimulation.RaiseKeyEvent(textBox, Key.Back, Keyboard.PreviewKeyDownEvent, ModifierKeys.Control);
                        Assert.Equal("Alpha", Assert.Single(items));
                        Assert.Equal(ModifierKeys.Shift, Keyboard.Modifiers);

                        InputSimulation.RaiseKeyEvent(textBox, Key.Back, Keyboard.PreviewKeyDownEvent);
                        Assert.Empty(items);
                        Assert.Equal(ModifierKeys.Shift, Keyboard.Modifiers);
                    }
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Pasting and selecting a suggestion each commit tokens at their respective input boundaries.
        /// </summary>
        [Fact]
        public Task PasteAndSuggestionEachUseTheIntendedCommitBoundaryAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.TokenizingTextBox box = new() { SuggestionItemsSource = ParisSuggestions };
                IList<string> items = Assert.IsType<IList<string>>(box.Tokens, exactMatch: false);
                Window window = new() { Content = box, Width = 320, Height = 180, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Controls.AutoSuggestBox input = Assert.IsType<Controls.AutoSuggestBox>(box.Template.FindName("PART_Input", box));
                    TextBox textBox = Assert.IsType<TextBox>(input.Template.FindName("PART_TextBox", input), exactMatch: false);
                    DataObject data = new(DataFormats.UnicodeText, " one; TWO,one ");
                    DataObjectPastingEventArgs paste = new(data, isDragDrop: false, DataFormats.UnicodeText);
                    textBox.RaiseEvent(paste);
                    Assert.True(paste.CommandCancelled);
                    Assert.Equal(["one", "TWO"], items, StringComparer.Ordinal);

                    Selector suggestions = Assert.IsType<Selector>(input.Template.FindName("PART_SuggestionsList", input), exactMatch: false);
                    input.IsSuggestionListOpen = true;
                    suggestions.SelectedIndex = 0;
                    InputSimulation.RaiseKeyEvent(textBox, Key.Enter, Keyboard.PreviewKeyDownEvent);
                    Assert.Equal(["one", "TWO", "Paris, France"], items, StringComparer.Ordinal);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// The editing peer takes its accessible name from the field name or label.
        /// </summary>
        [Fact]
        public Task EditingPeerUsesTheFieldNameOrLabelAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                TextBlock label = new() { Text = "Review recipients" };
                Controls.TokenizingTextBox box = new();
                StackPanel panel = new();
                _ = panel.Children.Add(label);
                _ = panel.Children.Add(box);
                Window window = new() { Content = panel, Width = 320, Height = 180, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Controls.AutoSuggestBox input = Assert.IsType<Controls.AutoSuggestBox>(box.Template.FindName("PART_Input", box));
                    TextBox editor = Assert.IsType<TextBox>(input.Template.FindName("PART_TextBox", input), exactMatch: false);
                    TextBoxAutomationPeer peer = Assert.IsType<TextBoxAutomationPeer>(UIElementAutomationPeer.CreatePeerForElement(editor));
                    Assert.Equal("Token input", peer.GetName());

                    TextBlockAutomationPeer labelPeer = Assert.IsType<TextBlockAutomationPeer>(UIElementAutomationPeer.CreatePeerForElement(label));
                    AutomationProperties.SetLabeledBy(box, label);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Equal(string.Empty, AutomationProperties.GetName(editor));
                    Assert.Same(label, AutomationProperties.GetLabeledBy(editor));
                    Assert.Same(labelPeer, peer.GetLabeledBy());
                    Assert.Equal("Review recipients", peer.GetName());

                    AutomationProperties.SetName(box, "Approvers");
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Equal("Approvers", peer.GetName());
                    Assert.Same(label, AutomationProperties.GetLabeledBy(editor));
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Input method candidate keys and committed text reach the token editor.
        /// </summary>
        [Fact]
        public Task ImeCandidateKeysAndCommitReachTheEditorAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.TokenizingTextBox box = new() { SuggestionItemsSource = ParisSuggestions };
                IList<string> items = Assert.IsType<IList<string>>(box.Tokens, exactMatch: false);
                items.Add("Existing");
                Window window = new() { Content = box, Width = 320, Height = 180, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Controls.AutoSuggestBox input = Assert.IsType<Controls.AutoSuggestBox>(box.Template.FindName("PART_Input", box));
                    TextBox textBox = Assert.IsType<TextBox>(input.Template.FindName("PART_TextBox", input), exactMatch: false);
                    Selector suggestions = Assert.IsType<Selector>(input.Template.FindName("PART_SuggestionsList", input), exactMatch: false);
                    PresentationSource source = Assert.IsType<PresentationSource>(PresentationSource.FromVisual(textBox), exactMatch: false);
                    TextComposition composition = new(InputManager.Current, textBox, "Paris, France", TextCompositionAutoComplete.Off);
                    textBox.RaiseEvent(new TextCompositionEventArgs(Keyboard.PrimaryDevice, composition)
                    {
                        RoutedEvent = TextCompositionManager.PreviewTextInputStartEvent,
                    });
                    textBox.RaiseEvent(new TextCompositionEventArgs(Keyboard.PrimaryDevice, composition)
                    {
                        RoutedEvent = TextCompositionManager.PreviewTextInputUpdateEvent,
                    });
                    Assert.True(input.IsComposingText);

                    input.IsSuggestionListOpen = true;
                    foreach (Key key in new[] { Key.Down, Key.Up, Key.Enter, Key.Escape })
                    {
                        KeyEventArgs candidateKey = new(Keyboard.PrimaryDevice, source, 0, key) { RoutedEvent = Keyboard.PreviewKeyDownEvent };
                        textBox.RaiseEvent(candidateKey);
                        Assert.False(candidateKey.Handled);
                    }

                    Assert.True(input.IsSuggestionListOpen);
                    Assert.Equal(-1, suggestions.SelectedIndex);
                    input.IsSuggestionListOpen = false;
                    KeyEventArgs backspace = new(Keyboard.PrimaryDevice, source, 0, Key.Back) { RoutedEvent = Keyboard.PreviewKeyDownEvent };
                    textBox.RaiseEvent(backspace);
                    Assert.False(backspace.Handled);

                    TextCompositionEventArgs completed = new(Keyboard.PrimaryDevice, composition)
                    {
                        RoutedEvent = TextCompositionManager.PreviewTextInputEvent,
                    };
                    textBox.RaiseEvent(completed);
                    Assert.False(completed.Handled);
                    Assert.False(input.IsComposingText);
                    Assert.Equal("Existing", Assert.Single(items));

                    // The native editor owns insertion. Apply the resulting text before the next key.
                    textBox.Text = completed.Text;
                    Assert.Equal("Paris, France", box.Text);
                    InputSimulation.RaiseKeyEvent(textBox, Key.Enter, Keyboard.PreviewKeyDownEvent);
                    Assert.Equal(["Existing", "Paris", "France"], items, StringComparer.Ordinal);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Escape restores the typed text and discards the canceled suggestion.
        /// </summary>
        [Fact]
        public Task EscapeRestoresTypedTextWithoutTokenizingTheCanceledSuggestionAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.TokenizingTextBox box = new() { Text = "Par", SuggestionItemsSource = ParisSuggestions };
                IList<string> items = Assert.IsType<IList<string>>(box.Tokens, exactMatch: false);
                Window window = new() { Content = box, Width = 320, Height = 180, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Controls.AutoSuggestBox input = Assert.IsType<Controls.AutoSuggestBox>(box.Template.FindName("PART_Input", box));
                    TextBox textBox = Assert.IsType<TextBox>(input.Template.FindName("PART_TextBox", input), exactMatch: false);

                    input.IsSuggestionListOpen = true;
                    InputSimulation.RaiseKeyEvent(textBox, Key.Down, Keyboard.PreviewKeyDownEvent);
                    Assert.Equal("Paris, France", box.Text);

                    InputSimulation.RaiseKeyEvent(textBox, Key.Escape, Keyboard.PreviewKeyDownEvent);
                    Assert.False(input.IsSuggestionListOpen);
                    Assert.Equal("Par", box.Text);
                    Assert.Empty(items);

                    InputSimulation.RaiseKeyEvent(textBox, Key.Enter, Keyboard.PreviewKeyDownEvent);
                    Assert.Equal("Par", Assert.Single(items));
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Invoking a chip's accessible remove command removes the chosen occurrence of a duplicate token.
        /// </summary>
        [Fact]
        public Task AccessibleChipCommandRemovesTheExactDuplicateIndexAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.TokenizingTextBox box = new();
                IList<string> items = Assert.IsType<IList<string>>(box.Tokens, exactMatch: false);
                items.Add("Alpha");
                items.Add("Beta");
                items.Add("Alpha");

                Window window = new() { Content = box, Width = 340, Height = 180, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    ItemsControl host = Assert.IsType<ItemsControl>(box.Template.FindName("PART_Tokens", box));
                    FrameworkElement container = Assert.IsType<FrameworkElement>(host.ItemContainerGenerator.ContainerFromIndex(2), exactMatch: false);
                    ButtonBase chip = Assert.Single(WpfTestSta.FindVisualDescendants<ButtonBase>(container));
                    Assert.Equal("Remove Alpha", AutomationProperties.GetName(chip));

                    Assert.True(Controls.TokenizingTextBox.RemoveTokenCommand.CanExecute(chip, box));
                    Controls.TokenizingTextBox.RemoveTokenCommand.Execute(chip, box);
                    Assert.Equal(["Alpha", "Beta"], items, StringComparer.Ordinal);

                    string duplicate = new(['A', 'l', 'p', 'h', 'a']);
                    items.Add(duplicate);
                    ICollectionView view = CollectionViewSource.GetDefaultView(items);
                    view.SortDescriptions.Add(new SortDescription(string.Empty, ListSortDirection.Descending));
                    view.Filter = static item => !string.Equals(item as string, "Beta", StringComparison.Ordinal);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    FrameworkElement sortedContainer = Assert.IsType<FrameworkElement>(host.ItemContainerGenerator.ContainerFromIndex(1), exactMatch: false);
                    ButtonBase sortedChip = Assert.Single(WpfTestSta.FindVisualDescendants<ButtonBase>(sortedContainer));
                    Controls.TokenizingTextBox.RemoveTokenCommand.Execute(sortedChip, box);
                    Assert.Equal(["Alpha", "Beta"], items, StringComparer.Ordinal);
                    Assert.DoesNotContain(items, item => ReferenceEquals(item, duplicate));
                    items.Add(duplicate);
                    view.Filter = item => !ReferenceEquals(item, items[0]) && !Equals(item, "Beta");
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    FrameworkElement filteredContainer = Assert.IsType<FrameworkElement>(host.ItemContainerGenerator.ContainerFromIndex(0), exactMatch: false);
                    ButtonBase filteredChip = Assert.Single(WpfTestSta.FindVisualDescendants<ButtonBase>(filteredContainer));
                    Controls.TokenizingTextBox.RemoveTokenCommand.Execute(filteredChip, box);
                    Assert.Equal(["Alpha", "Beta"], items, StringComparer.Ordinal);
                    view.Filter = null;
                    view.SortDescriptions.Clear();
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }
    }
}
