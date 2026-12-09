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
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Documents;
using Fluence.Wpf.Helpers;

namespace Fluence.Wpf.Controls
{
    /// <summary>
    /// Displays a wrapping sequence of <see cref="MetadataItem"/> labels and links.
    /// </summary>
    [TemplatePart(Name = PART_Text, Type = typeof(System.Windows.Controls.TextBlock))]
    public sealed class MetadataControl : ItemsControl
    {
        private const string PART_Text = "PART_Text";
        private readonly HashSet<MetadataItem> _observedItems = [];
        private System.Windows.Controls.TextBlock? _text;

        static MetadataControl()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(MetadataControl), new FrameworkPropertyMetadata(typeof(MetadataControl)));
            FocusableProperty.OverrideMetadata(typeof(MetadataControl), new FrameworkPropertyMetadata(defaultValue: false));
        }

        /// <summary>
        /// Identifies the <see cref="Separator"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty SeparatorProperty =
            DependencyProperty.Register(nameof(Separator), typeof(string), typeof(MetadataControl),
                new PropertyMetadata(" \u00B7 ", OnSeparatorChanged));

        /// <summary>
        /// Identifies the <see cref="AccessibleSeparator"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty AccessibleSeparatorProperty =
            DependencyProperty.Register(nameof(AccessibleSeparator), typeof(string), typeof(MetadataControl),
                new PropertyMetadata(", ", OnSeparatorChanged));

        /// <summary>
        /// Gets or sets the text drawn between labels.
        /// </summary>
        public string Separator
        {
            get => (string)GetValue(SeparatorProperty);
            set => SetValue(SeparatorProperty, value);
        }

        /// <summary>
        /// Gets or sets the separator spoken in the group name by assistive technology.
        /// </summary>
        public string AccessibleSeparator
        {
            get => (string)GetValue(AccessibleSeparatorProperty);
            set => SetValue(AccessibleSeparatorProperty, value);
        }

        /// <inheritdoc />
        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            _text = GetTemplateChild(PART_Text) as System.Windows.Controls.TextBlock;
            RefreshInlines();
        }

        /// <inheritdoc />
        protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
        {
            base.OnItemsChanged(e);
            HashSet<MetadataItem> current = [];
            foreach (object item in Items)
            {
                if (item is MetadataItem descriptor && !descriptor.IsFrozen && current.Add(descriptor) && !_observedItems.Contains(descriptor))
                {
                    FreezableChangedEventManager.AddHandler(descriptor, OnDescriptorChanged);
                }
            }

            foreach (MetadataItem previous in _observedItems)
            {
                if (!current.Contains(previous) && !previous.IsFrozen)
                {
                    FreezableChangedEventManager.RemoveHandler(previous, OnDescriptorChanged);
                }
            }

            _observedItems.Clear();
            _observedItems.UnionWith(current);
            RefreshInlines();
        }

        /// <inheritdoc />
        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new MetadataPeer(this);
        }

        private static void OnSeparatorChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
        {
            ((MetadataControl)element).RefreshInlines();
        }

        private void OnDescriptorChanged(object? sender, EventArgs e)
        {
            RefreshInlines();
        }

        private void RefreshInlines()
        {
            if (_text is null)
            {
                return;
            }

            _text.Inlines.Clear();
            bool first = true;
            foreach (object item in Items)
            {
                if (item is not MetadataItem descriptor || string.IsNullOrWhiteSpace(descriptor.Label))
                {
                    continue;
                }

                if (!first)
                {
                    _text.Inlines.Add(new Run(Separator ?? string.Empty) { Focusable = false });
                }

                first = false;
                Run label = new(descriptor.Label);
                if (descriptor.Command is null)
                {
                    _text.Inlines.Add(label);
                    continue;
                }

                Hyperlink link = new(label)
                {
                    CommandTarget = this,
                    CommandParameter = descriptor.CommandParameter,
                    Command = descriptor.Command,
                };
                link.SetResourceReference(TextElement.ForegroundProperty, "AccentTextFillColorPrimaryBrush");
                AutomationProperties.SetName(link, GetAccessibleLabel(descriptor));
                _text.Inlines.Add(link);
            }
        }

        private static string GetAccessibleLabel(MetadataItem item)
        {
            return item.AccessibleLabel is string label && !string.IsNullOrWhiteSpace(label) ? label : item.Label;
        }

        private sealed class MetadataPeer(MetadataControl owner) : FrameworkElementAutomationPeer(owner)
        {
            protected override AutomationControlType GetAutomationControlTypeCore()
            {
                return AutomationControlType.Group;
            }

            protected override string GetClassNameCore()
            {
                return nameof(MetadataControl);
            }

            protected override string GetNameCore()
            {
                string name = base.GetNameCore();
                if (!string.IsNullOrWhiteSpace(name))
                {
                    return name;
                }

                List<string> labels = [];
                foreach (object item in owner.Items)
                {
                    if (item is MetadataItem descriptor && !string.IsNullOrWhiteSpace(descriptor.Label))
                    {
                        labels.Add(GetAccessibleLabel(descriptor));
                    }
                }

                return string.Join(owner.AccessibleSeparator, labels);
            }
        }
    }
}
