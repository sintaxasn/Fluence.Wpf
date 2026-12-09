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
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Markup;
using System.Windows.Media;

namespace Fluence.Wpf.Controls
{
    /// <summary>
    /// Presents the content and template of the first case equal to its current value.
    /// </summary>
    /// <remarks>
    /// A case containing an element owned by another tree uses the fallback content.
    /// Share data and templates between presenters to produce independent elements.
    /// </remarks>
    [ContentProperty(nameof(Cases))]
    public sealed class SwitchPresenter : ContentControl
    {
        private static readonly DependencyPropertyKey CasesPropertyKey =
            DependencyProperty.RegisterReadOnly(nameof(Cases), typeof(FreezableCollection<SwitchCase>), typeof(SwitchPresenter), new PropertyMetadata(defaultValue: null));

        private static readonly object NoValue = new();

        /// <summary>
        /// Identifies the <see cref="Cases"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty CasesProperty = CasesPropertyKey.DependencyProperty;

        /// <summary>
        /// Identifies the <see cref="Value"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty ValueProperty =
            DependencyProperty.Register(nameof(Value), typeof(object), typeof(SwitchPresenter), new PropertyMetadata(NoValue, OnInputChanged));

        /// <summary>
        /// Identifies the <see cref="DefaultContent"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty DefaultContentProperty =
            DependencyProperty.Register(nameof(DefaultContent), typeof(object), typeof(SwitchPresenter), new PropertyMetadata(defaultValue: null, OnInputChanged));

        /// <summary>
        /// Identifies the <see cref="DefaultContentTemplate"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty DefaultContentTemplateProperty =
            DependencyProperty.Register(nameof(DefaultContentTemplate), typeof(DataTemplate), typeof(SwitchPresenter), new PropertyMetadata(defaultValue: null, OnInputChanged));

        static SwitchPresenter()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(SwitchPresenter), new FrameworkPropertyMetadata(typeof(SwitchPresenter)));
        }

        /// <summary>
        /// Creates a presenter with an independent case collection.
        /// </summary>
        public SwitchPresenter()
        {
            FreezableCollection<SwitchCase> cases = [];
            SetValue(CasesPropertyKey, cases);
            cases.Changed += OnCasesChanged;
        }

        /// <summary>
        /// Gets the cases in evaluation order.
        /// </summary>
        public FreezableCollection<SwitchCase> Cases => (FreezableCollection<SwitchCase>)GetValue(CasesProperty);

        /// <summary>
        /// Gets or sets the value to match. An unset binding falls back to the default content.
        /// </summary>
        public object? Value
        {
            get
            {
                object? value = GetValue(ValueProperty);
                return ReferenceEquals(value, NoValue) ? null : value;
            }

            set => SetValue(ValueProperty, value);
        }

        /// <summary>
        /// Gets or sets the content to present if no case matches.
        /// </summary>
        public object? DefaultContent
        {
            get => GetValue(DefaultContentProperty);
            set => SetValue(DefaultContentProperty, value);
        }

        /// <summary>
        /// Gets or sets the template to use if no case matches.
        /// </summary>
        public DataTemplate? DefaultContentTemplate
        {
            get => (DataTemplate?)GetValue(DefaultContentTemplateProperty);
            set => SetValue(DefaultContentTemplateProperty, value);
        }

        private static void OnInputChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((SwitchPresenter)d).UpdateContent();
        }

        private void OnCasesChanged(object? sender, EventArgs e)
        {
            UpdateContent();
        }

        private void UpdateContent()
        {
            object? value = GetValue(ValueProperty);
            if (!ReferenceEquals(value, NoValue) && !ReferenceEquals(value, Binding.DoNothing))
            {
                foreach (SwitchCase entry in Cases)
                {
                    if (Equals(value, entry.Value))
                    {
                        if (CanPresent(entry.Content))
                        {
                            SetValue(ContentTemplateProperty, entry.ContentTemplate);
                            SetValue(ContentProperty, entry.Content);
                            return;
                        }

                        break;
                    }
                }
            }

            SetValue(ContentTemplateProperty, DefaultContentTemplate);
            SetValue(ContentProperty, CanPresent(DefaultContent) ? DefaultContent : null);
        }

        private bool CanPresent(object? content)
        {
            if (content is UIElement element)
            {
                if (!element.CheckAccess())
                {
                    return false;
                }

                DependencyObject? owner = LogicalTreeHelper.GetParent(element);
                return owner is not null
                    ? ReferenceEquals(owner, this)
                    : ReferenceEquals(content, Content) || VisualTreeHelper.GetParent(element) is null;
            }

            if (content is ContentElement fragment)
            {
                if (!fragment.CheckAccess())
                {
                    return false;
                }

                DependencyObject? owner = LogicalTreeHelper.GetParent(fragment) ?? ContentOperations.GetParent(fragment);
                return owner is null || ReferenceEquals(owner, this);
            }

            return true;
        }
    }
}
