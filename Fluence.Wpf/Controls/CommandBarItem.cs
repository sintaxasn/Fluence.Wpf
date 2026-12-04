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
using System.Windows.Input;

namespace Fluence.Wpf.Controls
{
    /// <summary>
    /// Describes a command, toggle, or separator that a <see cref="CommandBar"/> can present
    /// in its main row or overflow menu.
    /// </summary>
    public sealed class CommandBarItem : Freezable
    {
        /// <summary>
        /// Identifies the <see cref="Label"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
            nameof(Label), typeof(string), typeof(CommandBarItem), new PropertyMetadata(string.Empty));

        /// <summary>
        /// Gets or sets the display label and default accessible name.
        /// </summary>
        public string Label
        {
            get => (string?)GetValue(LabelProperty) ?? string.Empty;
            set => SetValue(LabelProperty, value);
        }

        /// <summary>
        /// Identifies the <see cref="Glyph"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty GlyphProperty = DependencyProperty.Register(
            nameof(Glyph), typeof(string), typeof(CommandBarItem), new PropertyMetadata(string.Empty));

        /// <summary>
        /// Gets or sets a glyph from the Fluent icon font. When empty, the label is shown instead.
        /// </summary>
        public string Glyph
        {
            get => (string?)GetValue(GlyphProperty) ?? string.Empty;
            set => SetValue(GlyphProperty, value);
        }

        /// <summary>
        /// Identifies the <see cref="Command"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty CommandProperty = DependencyProperty.Register(
            nameof(Command), typeof(ICommand), typeof(CommandBarItem), new PropertyMetadata(defaultValue: null));

        /// <summary>
        /// Gets or sets the command invoked by either presentation.
        /// </summary>
        public ICommand? Command
        {
            get => (ICommand?)GetValue(CommandProperty);
            set => SetValue(CommandProperty, value);
        }

        /// <summary>
        /// Identifies the <see cref="CommandParameter"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty CommandParameterProperty = DependencyProperty.Register(
            nameof(CommandParameter), typeof(object), typeof(CommandBarItem), new PropertyMetadata(defaultValue: null));

        /// <summary>
        /// Gets or sets the value passed to the command.
        /// </summary>
        public object? CommandParameter
        {
            get => (object?)GetValue(CommandParameterProperty);
            set => SetValue(CommandParameterProperty, value);
        }

        /// <summary>
        /// Identifies the <see cref="OverflowPriority"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty OverflowPriorityProperty = DependencyProperty.Register(
            nameof(OverflowPriority), typeof(int), typeof(CommandBarItem), new PropertyMetadata(defaultValue: 0));

        /// <summary>
        /// Gets or sets the priority for staying in the primary bar. Higher values stay visible longer.
        /// </summary>
        public int OverflowPriority
        {
            get => (int)GetValue(OverflowPriorityProperty);
            set => SetValue(OverflowPriorityProperty, value);
        }

        /// <summary>
        /// Identifies the <see cref="IsSeparator"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty IsSeparatorProperty = DependencyProperty.Register(
            nameof(IsSeparator), typeof(bool), typeof(CommandBarItem), new PropertyMetadata(defaultValue: false));

        /// <summary>
        /// Gets or sets whether the item separates adjacent command groups.
        /// </summary>
        public bool IsSeparator
        {
            get => (bool)GetValue(IsSeparatorProperty);
            set => SetValue(IsSeparatorProperty, value);
        }

        /// <summary>
        /// Identifies the <see cref="IsToggle"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty IsToggleProperty = DependencyProperty.Register(
            nameof(IsToggle), typeof(bool), typeof(CommandBarItem), new PropertyMetadata(defaultValue: false));

        /// <summary>
        /// Gets or sets whether the command keeps a checked state. Toggle commands remain writable.
        /// </summary>
        public bool IsToggle
        {
            get => (bool)GetValue(IsToggleProperty);
            set => SetValue(IsToggleProperty, value);
        }

        /// <summary>
        /// Identifies the <see cref="IsChecked"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty IsCheckedProperty = DependencyProperty.Register(
            nameof(IsChecked), typeof(bool), typeof(CommandBarItem), new FrameworkPropertyMetadata(defaultValue: false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        /// <summary>
        /// Gets or sets the checked state shared by the primary and overflow presentations.
        /// </summary>
        public bool IsChecked
        {
            get => (bool)GetValue(IsCheckedProperty);
            set => SetValue(IsCheckedProperty, value);
        }

        /// <summary>
        /// Identifies the <see cref="IsEnabled"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.Register(
            nameof(IsEnabled), typeof(bool), typeof(CommandBarItem), new PropertyMetadata(defaultValue: true));

        /// <summary>
        /// Gets or sets whether an otherwise available command can be invoked.
        /// </summary>
        public bool IsEnabled
        {
            get => (bool)GetValue(IsEnabledProperty);
            set => SetValue(IsEnabledProperty, value);
        }

        /// <inheritdoc />
        protected override bool FreezeCore(bool isChecking)
        {
            // The primary toggle and overflow menu each need to write the shared checked state.
            return !IsToggle && base.FreezeCore(isChecking);
        }

        /// <inheritdoc />
        protected override Freezable CreateInstanceCore()
        {
            return new CommandBarItem();
        }
    }
}
