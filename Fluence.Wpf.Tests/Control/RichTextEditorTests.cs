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

using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests document editing, formatting, and command state.
    /// </summary>
    public sealed class RichTextEditorTests : IAsyncLifetime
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
        /// The editor background updates with the theme.
        /// </summary>
        [Fact]
        public Task LiveBackgroundFollowsThemeAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.RichTextEditor control = new();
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
        /// The formatting controls reflect mixed selections and native formatting changes.
        /// </summary>
        [Fact]
        public Task MixedSelectionAndNativeFormattingAreReflectedAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Run bold = new("Bold") { FontWeight = FontWeights.Bold };
                Run normal = new(" plain") { FontWeight = FontWeights.Normal };
                Paragraph paragraph = new(bold);
                paragraph.Inlines.Add(normal);
                Controls.RichTextEditor editor = new() { Document = new FlowDocument(paragraph) };
                Window window = new() { Content = editor, Width = 450, Height = 260, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    RichTextBox textBox = Assert.IsType<RichTextBox>(editor.Template.FindName("PART_Editor", editor));
                    Assert.Same(editor.Document, textBox.Document);
                    WrapPanel toolbar = Assert.IsType<WrapPanel>(editor.Template.FindName("FormattingToolbar", editor));
                    ButtonBase[] buttons = [.. toolbar.Children.OfType<ButtonBase>()];
                    Assert.Equal(5, buttons.Length);
                    Assert.All(buttons, button =>
                    {
                        Assert.Same(textBox, button.CommandTarget);
                        Assert.True(button.IsEnabled);
                    });

                    textBox.Selection.Select(bold.ContentStart, normal.ContentEnd);
                    Assert.Null(editor.IsBold);
                    textBox.Selection.Select(normal.ContentStart, normal.ContentEnd);
                    Assert.False(editor.IsBold);
                    ButtonBase boldButton = Assert.Single(buttons, static button => ReferenceEquals(button.Command, EditingCommands.ToggleBold));
                    EditingCommands.ToggleBold.Execute(boldButton.CommandParameter, boldButton.CommandTarget);
                    Assert.True(editor.IsBold);
                    Assert.Equal(FontWeights.Bold, textBox.Selection.GetPropertyValue(TextElement.FontWeightProperty));
                    Assert.True(textBox.Undo());
                    Assert.Equal(FontWeights.Normal, textBox.Selection.GetPropertyValue(TextElement.FontWeightProperty));

                    editor.IsReadOnly = true;
                    Assert.True(textBox.IsReadOnly);
                    Assert.All(buttons, static button => Assert.False(button.IsEnabled));

                    editor.IsReadOnly = false;
                    Assert.False(textBox.IsReadOnly);
                    Assert.All(buttons, static button => Assert.True(button.IsEnabled));
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Each rich text editor owns its default document and its editing part follows a replacement document.
        /// </summary>
        [Fact]
        public Task DefaultDocumentsAreIndependentAndReplacementUpdatesPartAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.RichTextEditor first = new();
                Controls.RichTextEditor second = new();
                StackPanel stack = new();
                _ = stack.Children.Add(first);
                _ = stack.Children.Add(second);
                Window window = new() { Content = stack, Width = 440, Height = 450, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    RichTextBox one = Assert.IsType<RichTextBox>(first.Template.FindName("PART_Editor", first));
                    RichTextBox two = Assert.IsType<RichTextBox>(second.Template.FindName("PART_Editor", second));
                    FlowDocument original = one.Document;
                    Assert.NotSame(original, two.Document);

                    FlowDocument replacement = new(new Paragraph(new Run("Replacement")));
                    first.Document = replacement;
                    Assert.Same(replacement, one.Document);
                    first.Document = null;
                    Assert.Same(original, one.Document);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }
    }
}
