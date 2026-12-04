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
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using Fluence.Wpf.Helpers;

namespace Fluence.Wpf.Controls
{
    /// <summary>
    /// Displays primary commands in a compact row and moves commands that do not fit into a menu.
    /// </summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0053", Justification = "Consumers can derive custom WPF controls from this control.")]
    [TemplatePart(Name = PART_PrimaryCommands, Type = typeof(Panel))]
    [TemplatePart(Name = PART_MoreButton, Type = typeof(ButtonBase))]
    public class CommandBar : Control
    {
        private const string PART_PrimaryCommands = "PART_PrimaryCommands";
        private const string PART_MoreButton = "PART_MoreButton";

        /// <summary>
        /// Identifies the <see cref="PrimaryItemsSource"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty PrimaryItemsSourceProperty = DependencyProperty.Register(
            nameof(PrimaryItemsSource), typeof(IEnumerable<CommandBarItem>), typeof(CommandBar),
            new FrameworkPropertyMetadata(defaultValue: null, FrameworkPropertyMetadataOptions.AffectsMeasure, OnSourceChanged));

        /// <summary>
        /// Identifies the <see cref="SecondaryItemsSource"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty SecondaryItemsSourceProperty = DependencyProperty.Register(
            nameof(SecondaryItemsSource), typeof(IEnumerable<CommandBarItem>), typeof(CommandBar),
            new FrameworkPropertyMetadata(defaultValue: null, FrameworkPropertyMetadataOptions.AffectsMeasure, OnSourceChanged));

        static CommandBar()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(CommandBar), new FrameworkPropertyMetadata(typeof(CommandBar)));
        }

        /// <summary>
        /// Initializes an empty command bar.
        /// </summary>
        public CommandBar()
        {
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        /// <summary>
        /// Gets or sets the commands displayed in the primary bar in authored order.
        /// Compact commands that do not fit move into the overflow menu.
        /// </summary>
        public IEnumerable<CommandBarItem>? PrimaryItemsSource
        {
            get => (IEnumerable<CommandBarItem>?)GetValue(PrimaryItemsSourceProperty);
            set => SetValue(PrimaryItemsSourceProperty, value);
        }

        /// <summary>
        /// Gets or sets the explicit overflow commands, which follow commands moved from the primary bar.
        /// </summary>
        public IEnumerable<CommandBarItem>? SecondaryItemsSource
        {
            get => (IEnumerable<CommandBarItem>?)GetValue(SecondaryItemsSourceProperty);
            set => SetValue(SecondaryItemsSourceProperty, value);
        }

        internal ContextMenu? OverflowMenu { get; private set; }

        /// <inheritdoc />
        public override void OnApplyTemplate()
        {
            CloseOverflow();
            _moreButton?.Click -= OnMoreClicked;
            base.OnApplyTemplate();
            _primaryCommands = GetTemplateChild(PART_PrimaryCommands) as Panel;
            _moreButton = GetTemplateChild(PART_MoreButton) as ButtonBase;
            _moreButton?.Click += OnMoreClicked;
            InvalidateMeasure();
        }

        /// <inheritdoc />
        protected override Size MeasureOverride(Size constraint)
        {
            if (_primaryCommands is not null && _moreButton is not null)
            {
                Thickness padding = Padding;
                Thickness border = BorderThickness;
                double width = Math.Max(0, constraint.Width - padding.Left - padding.Right - border.Left - border.Right);
                (List<CommandBarItem> primary, List<CommandBarItem> overflow) =
                    CommandBarOverflowLayout.Partition(_primaryItems, _secondaryItems, width);

                if (!_overflowItems.SequenceEqual(overflow))
                {
                    CloseOverflow();
                    _overflowItems = overflow;
                }

                _moreButton.SetCurrentValue(VisibilityProperty, _overflowItems.Count > 0 ? Visibility.Visible : Visibility.Collapsed);
                UpdatePrimary(_primaryCommands.Children, primary);
            }

            return base.MeasureOverride(constraint);
        }

        private static void OnSourceChanged(DependencyObject element, DependencyPropertyChangedEventArgs args)
        {
            CommandBar bar = (CommandBar)element;
            bar.RefreshItems();
        }

        private void OnLoaded(object sender, RoutedEventArgs args)
        {
            RefreshItems();
        }

        private void OnUnloaded(object sender, RoutedEventArgs args)
        {
            CloseOverflow();
            DetachSources();
        }

        private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs args)
        {
            RefreshItems();
        }

        private void OnItemChanged(object? sender, EventArgs args)
        {
            bool structureChanged = sender is CommandBarItem item && OverflowMenu?.Items.OfType<FrameworkElement>()
                    .Any(element => IsPresentationOf(element, item) && !MatchesEntry(element, item, inOverflow: true)) is true;

            if (structureChanged)
            {
                CloseOverflow();
            }
            InvalidateMeasure();
        }

        private void RefreshItems()
        {
            DetachSources();
            _primaryItems = PrimaryItemsSource?.Where(static item => item is not null).ToList() ?? [];
            _secondaryItems = SecondaryItemsSource?.Where(static item => item is not null).ToList() ?? [];

            if (IsLoaded)
            {
                ObserveSource(PrimaryItemsSource);
                ObserveSource(SecondaryItemsSource);
                foreach (CommandBarItem item in _primaryItems.Concat(_secondaryItems).Distinct())
                {
                    if (!item.IsFrozen)
                    {
                        item.Changed += OnItemChanged;
                        _observedItems.Add(item);
                    }
                }
            }

            InvalidateMeasure();
        }

        private void ObserveSource(IEnumerable<CommandBarItem>? source)
        {
            if (source is INotifyCollectionChanged observable && !_observedSources.Contains(observable))
            {
                CollectionChangedEventManager.AddHandler(observable, OnCollectionChanged);
                _observedSources.Add(observable);
            }
        }

        private void DetachSources()
        {
            foreach (INotifyCollectionChanged source in _observedSources)
            {
                CollectionChangedEventManager.RemoveHandler(source, OnCollectionChanged);
            }
            _observedSources.Clear();

            foreach (CommandBarItem item in _observedItems)
            {
                // Freezable rejects event changes after a descriptor has been frozen.
                if (!item.IsFrozen)
                {
                    item.Changed -= OnItemChanged;
                }
            }
            _observedItems.Clear();
        }

        private void UpdatePrimary(UIElementCollection children, List<CommandBarItem> primary)
        {
            IInputElement? previousFocus = Keyboard.FocusedElement;
            FrameworkElement? focusedChild = children.OfType<FrameworkElement>().FirstOrDefault(static child => child.IsKeyboardFocusWithin);
            for (int index = 0; index < primary.Count; index++)
            {
                CommandBarItem item = primary[index];
                if (index < children.Count && MatchesEntry(children[index], item, inOverflow: false))
                {
                    continue;
                }

                int existing = index + 1;
                while (existing < children.Count && !MatchesEntry(children[existing], item, inOverflow: false))
                {
                    existing++;
                }

                if (existing < children.Count)
                {
                    UIElement child = children[existing];
                    children.RemoveAt(existing);
                    children.Insert(index, child);
                }
                else
                {
                    children.Insert(index, CreatePrimary(item));
                }
            }

            while (children.Count > primary.Count)
            {
                children.RemoveAt(children.Count - 1);
            }

            if (focusedChild?.IsKeyboardFocusWithin is false && _presentedItems.TryGetValue(focusedChild, out CommandBarItem? focusedItem))
            {
                FrameworkElement? target = children.OfType<FrameworkElement>()
                    .FirstOrDefault(child => IsPresentationOf(child, focusedItem));
                if (target is null && _moreButton is { Visibility: Visibility.Visible })
                {
                    target = _moreButton;
                }
                if (target is not null)
                {
                    QueueFocusIfLost(target, previousFocus);
                }
            }
        }

        private void OnMoreClicked(object sender, RoutedEventArgs args)
        {
            if (_moreButton is null || _overflowItems.Count is 0)
            {
                return;
            }

            if (OverflowMenu?.IsOpen is true)
            {
                CloseOverflow();
                return;
            }

            ContextMenu menu = new()
            {
                PlacementTarget = _moreButton,
                Placement = PlacementMode.Bottom,
            };
            foreach (CommandBarItem item in _overflowItems)
            {
                _ = menu.Items.Add(CreateOverflow(item));
            }

            OverflowMenu = menu;
            menu.Closed += OnOverflowClosed;
            menu.IsOpen = true;
        }

        private void CloseOverflow()
        {
            OverflowMenu?.IsOpen = false;
        }

        private void OnOverflowClosed(object sender, RoutedEventArgs args)
        {
            ContextMenu menu = (ContextMenu)sender;
            menu.Closed -= OnOverflowClosed;
            menu.PlacementTarget = null;
            if (!ReferenceEquals(OverflowMenu, menu))
            {
                return;
            }

            OverflowMenu = null;
            if (_moreButton is { Visibility: Visibility.Visible })
            {
                QueueFocusIfLost(_moreButton, menu);
            }
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "MA0134", Justification = "This WPF notification schedules UI work and has no asynchronous caller to await its operation.")]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "VSTHRD001", Justification = "UI callbacks must run on the owning WPF dispatcher at the specified priority.")]
        private void QueueFocusIfLost(FrameworkElement target, IInputElement? previousFocus)
        {
            _ = Dispatcher.InvokeAsync(() =>
            {
                if (IsLoaded && target.IsVisible && target.IsEnabled
                    && (Keyboard.FocusedElement is null || ReferenceEquals(Keyboard.FocusedElement, previousFocus)))
                {
                    _ = target.Focus();
                }
            }, DispatcherPriority.Input, CancellationToken.None);
        }

        private bool IsPresentationOf(UIElement element, CommandBarItem? item)
        {
            return _presentedItems.TryGetValue(element, out CommandBarItem? presentedItem) && ReferenceEquals(presentedItem, item);
        }

        private bool MatchesEntry(UIElement element, CommandBarItem item, bool inOverflow)
        {
            return IsPresentationOf(element, item)
                && (item.IsSeparator, inOverflow, item.IsToggle) switch
                {
                    (true, _, _) => element is System.Windows.Controls.Separator,
                    (_, true, bool isToggle) => element is MenuItem menuItem && menuItem.IsCheckable == isToggle,
                    (_, _, true) => element is AppBarToggleButton,
                    _ => element is AppBarButton,
                };
        }

        private FrameworkElement CreatePrimary(CommandBarItem item)
        {
            if (item.IsSeparator)
            {
                System.Windows.Controls.Separator separator = new();
                separator.SetResourceReference(StyleProperty, "AppBarSeparatorStyle");
                _presentedItems.Add(separator, item);
                return separator;
            }

            ButtonBase button;
            if (item.IsToggle)
            {
                AppBarToggleButton toggle = new() { Icon = CreateIcon(item) };
                _ = toggle.SetBinding(AppBarToggleButton.LabelProperty, ItemBinding(item, nameof(CommandBarItem.Label)));
                _ = toggle.SetBinding(System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty,
                    ItemBinding(item, nameof(CommandBarItem.IsChecked), BindingMode.TwoWay));
                button = toggle;
            }
            else
            {
                AppBarButton pushButton = new() { Icon = CreateIcon(item) };
                _ = pushButton.SetBinding(AppBarButton.LabelProperty, ItemBinding(item, nameof(CommandBarItem.Label)));
                button = pushButton;
            }

            _presentedItems.Add(button, item);
            button.Width = CommandBarOverflowLayout.CommandWidth;
            button.CommandTarget = this;
            _ = button.SetBinding(ButtonBase.CommandProperty, ItemBinding(item, nameof(CommandBarItem.Command)));
            _ = button.SetBinding(ButtonBase.CommandParameterProperty, ItemBinding(item, nameof(CommandBarItem.CommandParameter)));
            _ = button.SetBinding(IsEnabledProperty, ItemBinding(item, nameof(CommandBarItem.IsEnabled)));
            return button;
        }

        private FrameworkElement CreateOverflow(CommandBarItem item)
        {
            if (item.IsSeparator)
            {
                System.Windows.Controls.Separator separator = new();
                _presentedItems.Add(separator, item);
                return separator;
            }

            MenuItem menuItem = new()
            {
                IsCheckable = item.IsToggle,
                CommandTarget = this,
            };
            _presentedItems.Add(menuItem, item);
            _ = menuItem.SetBinding(HeaderedItemsControl.HeaderProperty, ItemBinding(item, nameof(CommandBarItem.Label)));
            _ = menuItem.SetBinding(System.Windows.Controls.MenuItem.CommandProperty, ItemBinding(item, nameof(CommandBarItem.Command)));
            _ = menuItem.SetBinding(System.Windows.Controls.MenuItem.CommandParameterProperty, ItemBinding(item, nameof(CommandBarItem.CommandParameter)));
            _ = menuItem.SetBinding(IsEnabledProperty, ItemBinding(item, nameof(CommandBarItem.IsEnabled)));
            if (item.IsToggle)
            {
                _ = menuItem.SetBinding(System.Windows.Controls.MenuItem.IsCheckedProperty, ItemBinding(item, nameof(CommandBarItem.IsChecked), BindingMode.TwoWay));
            }

            if (!item.IsToggle)
            {
                FontIcon icon = new();
                _ = icon.SetBinding(FontIcon.GlyphProperty, ItemBinding(item, nameof(CommandBarItem.Glyph)));
                menuItem.Icon = icon;
            }

            return menuItem;
        }

        private static Grid CreateIcon(CommandBarItem item)
        {
            FontIcon icon = new();
            _ = icon.SetBinding(FontIcon.GlyphProperty, ItemBinding(item, nameof(CommandBarItem.Glyph)));
            _ = icon.SetBinding(VisibilityProperty, VisibilityForGlyph(item, Visibility.Visible, Visibility.Collapsed));
            TextBlock label = new();
            _ = label.SetBinding(TextBlock.TextProperty, ItemBinding(item, nameof(CommandBarItem.Label)));
            _ = label.SetBinding(VisibilityProperty, VisibilityForGlyph(item, Visibility.Collapsed, Visibility.Visible));
            Grid grid = new();
            _ = grid.Children.Add(icon);
            _ = grid.Children.Add(label);
            return grid;
        }

        private static Binding VisibilityForGlyph(CommandBarItem item, Visibility whenPresent, Visibility whenEmpty)
        {
            return new Binding(nameof(CommandBarItem.Glyph))
            {
                Source = item,
                Converter = new GlyphVisibilityConverter(whenPresent, whenEmpty),
            };
        }

        private static Binding ItemBinding(CommandBarItem item, string propertyName, BindingMode mode = BindingMode.OneWay)
        {
            return new Binding(propertyName) { Source = item, Mode = mode };
        }

        private sealed class GlyphVisibilityConverter(Visibility whenPresent, Visibility whenEmpty) : IValueConverter
        {
            public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
            {
                return value is string { Length: > 0 } ? whenPresent : whenEmpty;
            }

            public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
            {
                return Binding.DoNothing;
            }
        }

        // Presenters bind explicitly to the descriptor so they do not become additional
        // Freezable inheritance parents and disrupt bindings declared on the original item.
#if NETFRAMEWORK
        private readonly ConditionalWeakTable<UIElement, CommandBarItem> _presentedItems = new();
#else
        private readonly ConditionalWeakTable<UIElement, CommandBarItem> _presentedItems = [];
#endif
        private readonly List<INotifyCollectionChanged> _observedSources = [];
        private readonly List<CommandBarItem> _observedItems = [];
        private List<CommandBarItem> _primaryItems = [];
        private List<CommandBarItem> _secondaryItems = [];
        private List<CommandBarItem> _overflowItems = [];
        private Panel? _primaryCommands;
        private ButtonBase? _moreButton;
    }
}
