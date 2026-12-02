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
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Fluence.Wpf.Controls
{
    /// <summary>
    /// Edits pending text and displays accepted values as removable tokens.
    /// </summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0053", Justification = "Consumers can derive custom WPF controls from this control.")]
    [TemplatePart(Name = PART_Input, Type = typeof(AutoSuggestBox))]
    [TemplatePart(Name = PART_Tokens, Type = typeof(ItemsControl))]
    public class TokenizingTextBox : Control
    {
        private const string PART_Input = "PART_Input";
        private const string PART_Tokens = "PART_Tokens";

        /// <summary>
        /// Identifies the token collection dependency property.
        /// </summary>
        public static readonly DependencyProperty TokensProperty = DependencyProperty.Register(
            nameof(Tokens), typeof(IList<string>), typeof(TokenizingTextBox), new PropertyMetadata(defaultValue: null));

        /// <summary>
        /// Identifies the pending text dependency property.
        /// </summary>
        public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
            nameof(Text), typeof(string), typeof(TokenizingTextBox),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, propertyChangedCallback: null, CoerceText));

        /// <summary>
        /// Identifies the characters that separate tokens.
        /// </summary>
        public static readonly DependencyProperty TokenSeparatorsProperty = DependencyProperty.Register(
            nameof(TokenSeparators), typeof(string), typeof(TokenizingTextBox), new PropertyMetadata(",;\r\n", propertyChangedCallback: null, CoerceText));

        /// <summary>
        /// Identifies the dependency property for the suggestion collection.
        /// </summary>
        public static readonly DependencyProperty SuggestionItemsSourceProperty = DependencyProperty.Register(
            nameof(SuggestionItemsSource), typeof(IEnumerable), typeof(TokenizingTextBox), new PropertyMetadata(defaultValue: null));

        /// <summary>
        /// Identifies the property path used for the display text of a suggestion.
        /// </summary>
        public static readonly DependencyProperty SuggestionTextMemberPathProperty = DependencyProperty.Register(
            nameof(SuggestionTextMemberPath), typeof(string), typeof(TokenizingTextBox), new PropertyMetadata(string.Empty, propertyChangedCallback: null, CoerceText));

        /// <summary>
        /// Identifies the placeholder text dependency property.
        /// </summary>
        public static readonly DependencyProperty PlaceholderTextProperty = DependencyProperty.Register(
            nameof(PlaceholderText), typeof(string), typeof(TokenizingTextBox), new PropertyMetadata(string.Empty, propertyChangedCallback: null, CoerceText));

        /// <summary>
        /// Gets the command that removes a token specified by its text or by a realized chip button.
        /// </summary>
        public static RoutedUICommand RemoveTokenCommand { get; } = new("Remove token", nameof(RemoveTokenCommand), typeof(TokenizingTextBox));

        private AutoSuggestBox? _input;
        private ItemsControl? _tokensHost;

        static TokenizingTextBox()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(TokenizingTextBox), new FrameworkPropertyMetadata(typeof(TokenizingTextBox)));
            CommandManager.RegisterClassCommandBinding(
                typeof(TokenizingTextBox), new CommandBinding(RemoveTokenCommand, OnRemoveTokenExecuted, OnCanRemoveToken));
        }

        /// <summary>
        /// Creates an editor with its own observable token collection.
        /// </summary>
        public TokenizingTextBox()
        {
            SetCurrentValue(TokensProperty, new ObservableCollection<string>());
        }

        /// <summary>
        /// Gets or sets the accepted tokens. Use a mutable observable list to allow editing and show external changes.
        /// </summary>
        public IList<string>? Tokens
        {
            get => (IList<string>?)GetValue(TokensProperty);
            set => SetValue(TokensProperty, value);
        }

        /// <summary>
        /// Gets or sets the pending text that has not been accepted as tokens.
        /// </summary>
        public string Text
        {
            get => (string)GetValue(TextProperty);
            set => SetValue(TextProperty, value);
        }

        /// <summary>
        /// Gets or sets the characters that commit delimited text. An empty string requires Enter or a suggestion.
        /// </summary>
        public string TokenSeparators
        {
            get => (string)GetValue(TokenSeparatorsProperty);
            set => SetValue(TokenSeparatorsProperty, value);
        }

        /// <summary>
        /// Gets or sets the suggestions shown by the editor.
        /// </summary>
        public IEnumerable? SuggestionItemsSource
        {
            get => (IEnumerable?)GetValue(SuggestionItemsSourceProperty);
            set => SetValue(SuggestionItemsSourceProperty, value);
        }

        /// <summary>
        /// Gets or sets the property path used to read a suggestion's display and token text.
        /// </summary>
        public string SuggestionTextMemberPath
        {
            get => (string)GetValue(SuggestionTextMemberPathProperty);
            set => SetValue(SuggestionTextMemberPathProperty, value);
        }

        /// <summary>
        /// Gets or sets the hint shown in the empty input.
        /// </summary>
        public string PlaceholderText
        {
            get => (string)GetValue(PlaceholderTextProperty);
            set => SetValue(PlaceholderTextProperty, value);
        }

        /// <summary>
        /// Tries to append a trimmed nonempty token. Duplicate text is compared without case using ordinal rules.
        /// </summary>
        /// <param name="text">The proposed token.</param>
        /// <returns>Whether a new token was appended.</returns>
        public bool TryAddToken(string? text)
        {
            if (Tokens is not { IsReadOnly: false } items || !TryAddToken(items, text))
            {
                return false;
            }

            RefreshTokenView(items);
            return true;
        }

        private static bool TryAddToken(IList<string> items, string? text)
        {
            if (text is null || string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            string token = text.Trim();
            foreach (string item in items)
            {
                if (string.Equals(item, token, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            items.Add(token);
            return true;
        }

        /// <inheritdoc />
        public override void OnApplyTemplate()
        {
            if (_input is not null)
            {
                _input.QuerySubmitted -= OnQuerySubmitted;
                _input.PreviewTextInput -= OnPreviewInput;
                DataObject.RemovePastingHandler(_input, OnPasting);
            }

            base.OnApplyTemplate();
            _input = GetTemplateChild(PART_Input) as AutoSuggestBox;
            _tokensHost = GetTemplateChild(PART_Tokens) as ItemsControl;

            if (_input is not null)
            {
                _input.QuerySubmitted += OnQuerySubmitted;
                _input.PreviewTextInput += OnPreviewInput;
                DataObject.AddPastingHandler(_input, OnPasting);
            }
        }

        /// <inheritdoc />
        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            base.OnPreviewKeyDown(e);
            if (e.Handled || e.OriginalSource is not System.Windows.Controls.TextBox ||
                _input is not { IsSuggestionListOpen: false, IsComposingText: false } || Tokens is not { IsReadOnly: false, Count: > 0 } tokens ||
                Text.Length is not 0 || e.Key is not Key.Back || e.IsRepeat || Keyboard.Modifiers is not ModifierKeys.None)
            {
                return;
            }

            tokens.RemoveAt(tokens.Count - 1);
            RefreshTokenView(tokens);
            e.Handled = true;
        }

        private static object CoerceText(DependencyObject element, object value)
        {
            return value as string ?? string.Empty;
        }

        private void OnQuerySubmitted(object? sender, AutoSuggestBoxQuerySubmittedEventArgs args)
        {
            if (_input?.IsComposingText is true || Tokens is not { IsReadOnly: false })
            {
                return;
            }

            if (args.ChosenSuggestion is not null)
            {
                _ = TryAddToken(args.QueryText);
                SetCurrentValue(TextProperty, string.Empty);
            }
            else
            {
                ReplacePendingText(args.QueryText, commitLast: true);
            }
        }

        private void OnPreviewInput(object sender, TextCompositionEventArgs args)
        {
            // Let the editor commit the IME's complete composition before splitting pending text.
            if (!args.Handled && _input?.IsComposingText is false && args.OriginalSource is System.Windows.Controls.TextBox editor &&
                TryApplyDelimitedInput(editor, args.Text, commitLast: false))
            {
                args.Handled = true;
            }
        }

        private void OnPasting(object sender, DataObjectPastingEventArgs args)
        {
            if (_input?.IsComposingText is false && args.OriginalSource is System.Windows.Controls.TextBox editor &&
                args.DataObject.GetData(DataFormats.UnicodeText) is string text &&
                TryApplyDelimitedInput(editor, text, commitLast: true))
            {
                args.CancelCommand();
                args.Handled = true;
            }
        }

        private bool TryApplyDelimitedInput(System.Windows.Controls.TextBox editor, string input, bool commitLast)
        {
            if (TokenSeparators.Length is 0 || Tokens is not { IsReadOnly: false } ||
                input.IndexOfAny(TokenSeparators.ToCharArray()) < 0)
            {
                return false;
            }

            string combined = editor.Text.Remove(editor.SelectionStart, editor.SelectionLength).Insert(editor.SelectionStart, input);
            ReplacePendingText(combined, commitLast);
            editor.CaretIndex = editor.Text.Length;
            return true;
        }

        internal void ReplacePendingText(string text, bool commitLast)
        {
            if (Tokens is not { IsReadOnly: false } items)
            {
                return;
            }

            string[] parts = TokenSeparators.Length is 0 ? [text] : text.Split(TokenSeparators.ToCharArray());
            int count = commitLast ? parts.Length : parts.Length - 1;
            for (int index = 0; index < count; index++)
            {
                _ = TryAddToken(items, parts[index]);
            }

            RefreshTokenView(items);
            SetCurrentValue(TextProperty, commitLast ? string.Empty : parts[count]);
        }

        private void RefreshTokenView(IList<string> items)
        {
            if (ReferenceEquals(Tokens, items) && items is not INotifyCollectionChanged)
            {
                _tokensHost?.Items.Refresh();
            }
        }

        private static void OnCanRemoveToken(object sender, CanExecuteRoutedEventArgs args)
        {
            TokenizingTextBox owner = (TokenizingTextBox)sender;
            args.CanExecute = owner.Tokens is { IsReadOnly: false } tokens &&
                (args.Parameter is FrameworkElement chip && owner._tokensHost is { } host
                    ? ItemsControl.ContainerFromElement(host, chip) is DependencyObject container &&
                        host.ItemContainerGenerator.IndexFromContainer(container) >= 0
                    : args.Parameter is string token && tokens.Contains(token));
            args.Handled = true;
        }

        private static void OnRemoveTokenExecuted(object sender, ExecutedRoutedEventArgs args)
        {
            TokenizingTextBox owner = (TokenizingTextBox)sender;
            int index = owner.GetRemovalIndex(args.Parameter);
            if (index >= 0 && owner.Tokens is { IsReadOnly: false } tokens)
            {
                bool returnFocus = owner.IsKeyboardFocusWithin && args.Parameter is FrameworkElement { IsKeyboardFocused: true };
                tokens.RemoveAt(index);
                owner.RefreshTokenView(tokens);
                if (returnFocus && owner._input is not null)
                {
                    _ = owner._input.Focus();
                }
            }

            args.Handled = true;
        }

        private int GetRemovalIndex(object? parameter)
        {
            if (Tokens is not { IsReadOnly: false } tokens)
            {
                return -1;
            }

            if (parameter is FrameworkElement chip && _tokensHost is not null)
            {
                if (ItemsControl.ContainerFromElement(_tokensHost, chip) is DependencyObject container)
                {
                    int viewIndex = _tokensHost.ItemContainerGenerator.IndexFromContainer(container);
                    if (viewIndex >= 0 && viewIndex < _tokensHost.Items.Count && _tokensHost.Items[viewIndex] is string displayedToken)
                    {
                        // The host enumerates a collection view, whose index can differ from the
                        // source list after sorting or filtering. Match the displayed object and
                        // its occurrence, since equal token text can occur more than once.
                        int occurrence = 0;
                        for (int index = 0; index <= viewIndex; index++)
                        {
                            if (ReferenceEquals(_tokensHost.Items[index], displayedToken))
                            {
                                occurrence++;
                            }
                        }

                        for (int index = 0; index < tokens.Count; index++)
                        {
                            if (ReferenceEquals(tokens[index], displayedToken) && --occurrence is 0)
                            {
                                return index;
                            }
                        }
                    }

                    return -1;
                }

                parameter = chip.DataContext;
            }

            return parameter is string token ? tokens.IndexOf(token) : -1;
        }
    }
}
