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

using System.Windows;
using System.Windows.Documents;
using System.Windows.Input;

namespace Fluence.Wpf.Controls
{
    /// <summary>
    /// Hosts a WPF rich text document and a toolbar for selection formatting.
    /// </summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0053", Justification = "Consumers can derive custom WPF controls from this control.")]
    [TemplatePart(Name = PART_Editor, Type = typeof(System.Windows.Controls.RichTextBox))]
    public class RichTextEditor : System.Windows.Controls.Control
    {
        private const string PART_Editor = "PART_Editor";

        /// <summary>
        /// Identifies the document dependency property.
        /// </summary>
        public static readonly DependencyProperty DocumentProperty = DependencyProperty.Register(
            nameof(Document), typeof(FlowDocument), typeof(RichTextEditor), new PropertyMetadata(defaultValue: null, OnDocumentChanged));

        /// <summary>
        /// Identifies the read-only editing mode dependency property.
        /// </summary>
        public static readonly DependencyProperty IsReadOnlyProperty = DependencyProperty.Register(
            nameof(IsReadOnly), typeof(bool), typeof(RichTextEditor), new PropertyMetadata(defaultValue: false));

        private static readonly DependencyPropertyKey IsBoldPropertyKey = RegisterFormattingState(nameof(IsBold));
        private static readonly DependencyPropertyKey IsItalicPropertyKey = RegisterFormattingState(nameof(IsItalic));
        private static readonly DependencyPropertyKey IsUnderlinedPropertyKey = RegisterFormattingState(nameof(IsUnderlined));
        private static readonly DependencyPropertyKey IsCenteredPropertyKey = RegisterFormattingState(nameof(IsCentered));

        /// <summary>
        /// Identifies the bold selection state.
        /// </summary>
        public static readonly DependencyProperty IsBoldProperty = IsBoldPropertyKey.DependencyProperty;

        /// <summary>
        /// Identifies the italic selection state.
        /// </summary>
        public static readonly DependencyProperty IsItalicProperty = IsItalicPropertyKey.DependencyProperty;

        /// <summary>
        /// Identifies the underline selection state.
        /// </summary>
        public static readonly DependencyProperty IsUnderlinedProperty = IsUnderlinedPropertyKey.DependencyProperty;

        /// <summary>
        /// Identifies the centered paragraph selection state.
        /// </summary>
        public static readonly DependencyProperty IsCenteredProperty = IsCenteredPropertyKey.DependencyProperty;

        private readonly FlowDocument _defaultDocument = new();
        private System.Windows.Controls.RichTextBox? _editor;

        static RichTextEditor()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(RichTextEditor), new FrameworkPropertyMetadata(typeof(RichTextEditor)));
        }

        /// <summary>
        /// Gets or sets the document used by the editor. A null value uses this editor's own empty document.
        /// </summary>
        /// <remarks>
        /// WPF requires each document to belong to one rich text editor at a time. Supply a different
        /// document to each editor instance. Replacing the document replaces the editor's undo history.
        /// </remarks>
        public FlowDocument? Document
        {
            get => (FlowDocument?)GetValue(DocumentProperty);
            set => SetValue(DocumentProperty, value);
        }

        /// <summary>
        /// Gets or sets whether the document can be modified.
        /// </summary>
        public bool IsReadOnly
        {
            get => (bool)GetValue(IsReadOnlyProperty);
            set => SetValue(IsReadOnlyProperty, value);
        }

        /// <summary>
        /// Gets whether the selection is bold, or null for mixed formatting.
        /// </summary>
        public bool? IsBold => (bool?)GetValue(IsBoldProperty);

        /// <summary>
        /// Gets whether the selection is italic, or null for mixed formatting.
        /// </summary>
        public bool? IsItalic => (bool?)GetValue(IsItalicProperty);

        /// <summary>
        /// Gets whether the selection is underlined, or null for mixed formatting.
        /// </summary>
        public bool? IsUnderlined => (bool?)GetValue(IsUnderlinedProperty);

        /// <summary>
        /// Gets whether the paragraphs in the selection are centered, or null for mixed alignment.
        /// </summary>
        public bool? IsCentered => (bool?)GetValue(IsCenteredProperty);

        /// <inheritdoc />
        public override void OnApplyTemplate()
        {
            if (_editor is not null)
            {
                _editor.SelectionChanged -= OnSelectionChanged;
                _editor.TextChanged -= OnTextChanged;
                _editor.RemoveHandler(CommandManager.ExecutedEvent, new ExecutedRoutedEventHandler(OnCommandExecuted));
                _editor.Document = new FlowDocument();
            }

            base.OnApplyTemplate();
            _editor = GetTemplateChild(PART_Editor) as System.Windows.Controls.RichTextBox;
            if (_editor is not null)
            {
                _editor.SelectionChanged += OnSelectionChanged;
                _editor.TextChanged += OnTextChanged;
                _editor.AddHandler(CommandManager.ExecutedEvent, new ExecutedRoutedEventHandler(OnCommandExecuted), handledEventsToo: true);
                ApplyDocument();

                // The toolbar can query before its CommandTarget bindings resolve.
                CommandManager.InvalidateRequerySuggested();
            }

            UpdateFormattingState();
        }

        private static DependencyPropertyKey RegisterFormattingState(string name)
        {
            return DependencyProperty.RegisterReadOnly(
                name, typeof(bool?), typeof(RichTextEditor), new PropertyMetadata((bool?)false));
        }

        private static void OnDocumentChanged(DependencyObject element, DependencyPropertyChangedEventArgs args)
        {
            ((RichTextEditor)element).ApplyDocument();
        }

        private void ApplyDocument()
        {
            FlowDocument document = Document ?? _defaultDocument;
            if (_editor is not null && !ReferenceEquals(_editor.Document, document))
            {
                _editor.Document = document;
            }
        }

        private void OnSelectionChanged(object sender, RoutedEventArgs args)
        {
            UpdateFormattingState();
        }

        private void OnTextChanged(object sender, System.Windows.Controls.TextChangedEventArgs args)
        {
            UpdateFormattingState();
        }

        private void OnCommandExecuted(object sender, ExecutedRoutedEventArgs args)
        {
            if (args.Command == EditingCommands.ToggleBold ||
                args.Command == EditingCommands.ToggleItalic ||
                args.Command == EditingCommands.ToggleUnderline ||
                args.Command == EditingCommands.AlignLeft ||
                args.Command == EditingCommands.AlignCenter)
            {
                UpdateFormattingState();
                if (IsKeyboardFocusWithin && _editor is { IsKeyboardFocused: false } editor)
                {
                    _ = editor.Focus();
                }
            }
        }

        private void UpdateFormattingState()
        {
            TextSelection? selection = _editor?.Selection;
            SetValue(IsBoldPropertyKey, Matches(selection, TextElement.FontWeightProperty, FontWeights.Bold));
            SetValue(IsItalicPropertyKey, Matches(selection, TextElement.FontStyleProperty, FontStyles.Italic));
            SetValue(IsCenteredPropertyKey, Matches(selection, Block.TextAlignmentProperty, TextAlignment.Center));

            object? decorations = selection?.GetPropertyValue(Inline.TextDecorationsProperty);
            SetValue(IsUnderlinedPropertyKey, ReferenceEquals(decorations, DependencyProperty.UnsetValue)
                ? null
                : decorations is TextDecorationCollection collection && HasUnderline(collection));
        }

        private static bool? Matches(TextSelection? selection, DependencyProperty property, object expected)
        {
            object? actual = selection?.GetPropertyValue(property);
            return ReferenceEquals(actual, DependencyProperty.UnsetValue) ? null : Equals(actual, expected);
        }

        private static bool HasUnderline(TextDecorationCollection decorations)
        {
            foreach (TextDecoration decoration in decorations)
            {
                if (decoration.Location is TextDecorationLocation.Underline)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
