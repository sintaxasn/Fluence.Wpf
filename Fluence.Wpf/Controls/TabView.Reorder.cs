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
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using Fluence.Wpf.Helpers;

namespace Fluence.Wpf.Controls
{
    public partial class TabView
    {
        /// <summary>
        /// Identifies the dependency property that enables tab reordering.
        /// </summary>
        public static readonly DependencyProperty CanReorderTabsProperty = DependencyProperty.Register(
            nameof(CanReorderTabs), typeof(bool), typeof(TabView), new PropertyMetadata(defaultValue: false, OnCanReorderTabsChanged));

        /// <summary>
        /// Identifies the opt-in property for transferring data tabs between views.
        /// </summary>
        public static readonly DependencyProperty CanTransferTabsProperty = DependencyProperty.Register(
            nameof(CanTransferTabs), typeof(bool), typeof(TabView), new PropertyMetadata(defaultValue: false, OnCanTransferTabsChanged));

        /// <summary>
        /// Identifies the bubbling tab reorder request event.
        /// </summary>
        public static readonly RoutedEvent TabReorderRequestedEvent = EventManager.RegisterRoutedEvent(
            nameof(TabReorderRequested), RoutingStrategy.Bubble, typeof(EventHandler<TabViewTabReorderRequestedEventArgs>), typeof(TabView));

        private TabViewItem? _pressedTab;
        private Point _tabPressOrigin;
        private bool _isReordering;
        private bool _hasTransferPressCapture;
        private bool _isRequestingReorder;

        private bool _isTransferring;
        private sealed class TabDragData(TabView source, object item, int sourceIndex)
        {
            public TabView Source { get; } = source;
            public object Item { get; } = item;
            public int SourceIndex { get; } = sourceIndex;
            public TabView? HoveredDestination { get; set; }
            public bool DropAttempted { get; set; }
        }

        /// <summary>
        /// Gets or sets whether this view can send and receive data tabs through drag and drop.
        /// </summary>
        public bool CanTransferTabs
        {
            get => (bool)GetValue(CanTransferTabsProperty);
            set => SetValue(CanTransferTabsProperty, value);
        }

        /// <summary>
        /// Occurs before a data tab is inserted into this view. Set Cancel to reject it.
        /// </summary>
        public event EventHandler<TabViewTabTransferRequestedEventArgs>? TabTransferRequested;

        /// <summary>
        /// Occurs when a data tab is dropped outside a tab strip. The application can
        /// create a destination window and call <see cref="TryTransferTabTo"/>.
        /// </summary>
        public event EventHandler<TabViewTabTransferRequestedEventArgs>? TabTearOutRequested;

        /// <summary>
        /// Transfers a data item to another opted-in view with a writable, unshaped list.
        /// </summary>
        /// <param name="oldIndex">Source index.</param>
        /// <param name="destination">Destination view.</param>
        /// <param name="newIndex">Destination insertion index.</param>
        /// <returns>True when the item was moved exactly once.</returns>
        public bool TryTransferTabTo(int oldIndex, TabView destination, int newIndex)
        {
            Dispatcher.VerifyAccess();
            if (destination is null || ReferenceEquals(this, destination) || !ReferenceEquals(Dispatcher, destination.Dispatcher))
            {
                return false;
            }

            destination.Dispatcher.VerifyAccess();
            if (_isTransferring || destination._isTransferring ||
                !IsEnabled || !destination.IsEnabled || !CanTransferTabs || !destination.CanTransferTabs ||
                oldIndex < 0 || oldIndex >= Items.Count || newIndex < 0 || newIndex > destination.Items.Count ||
                !TryGetTransferList(out IList? source) || source is null ||
                !destination.TryGetTransferList(out IList? target) || target is null || ReferenceEquals(source, target))
            {
                return false;
            }

            object? item = source[oldIndex];
            // WPF elements have a single visual/logical parent. The host must detach and own these explicitly.
            if (item is DependencyObject || item is null || !MatchesItem(item, Items[oldIndex]) || target.Contains(item))
            {
                return false;
            }

            int sourceCount = source.Count;
            int targetCount = target.Count;
            TabViewTabTransferRequestedEventArgs args = new(this, destination, item, oldIndex, newIndex);
            _isTransferring = destination._isTransferring = true;
            try
            {
                destination.RaiseTransferRequested(args);
                if (args.Cancel || !CanApplyTabTransfer(destination, source, target) ||
                    source.Count != sourceCount || target.Count != targetCount ||
                    !MatchesItem(item, source[oldIndex]) || target.Contains(item))
                {
                    return false;
                }

                object? selected = SelectedItem;
                int sourceItemCount = CountTransferItems(source, item, out _);
                bool sourceRemovalStarted = false;
                bool transferred = false;
                try
                {
                    target.Insert(newIndex, item);
                    // Insertion raises collection notifications synchronously. The observers may
                    // replace either list, reorder the source, or remove the destination copy.
                    if (!CanApplyTabTransfer(destination, source, target) ||
                        source.Count != sourceCount || target.Count != targetCount + 1 ||
                        !MatchesItem(item, source[oldIndex]) ||
                        CountTransferItems(source, item, out _) != sourceItemCount ||
                        CountTransferItems(target, item, out int insertedIndex) is not 1 || insertedIndex != newIndex)
                    {
                        return false;
                    }

                    sourceRemovalStarted = true;
                    source.RemoveAt(oldIndex);
                    transferred = ReferenceEquals(ItemsSource ?? Items, source) &&
                        ReferenceEquals(destination.ItemsSource ?? destination.Items, target) &&
                        CountTransferItems(source, item, out _) == sourceItemCount - 1 &&
                        CountTransferItems(target, item, out _) is 1;
                    if (!transferred)
                    {
                        return false;
                    }
                }
                finally
                {
                    if (!transferred)
                    {
                        RollBackTabTransfer(source, target, item, oldIndex, sourceItemCount, sourceRemovalStarted);
                    }
                }

                if (ReferenceEquals(ItemsSource, source) && source is not INotifyCollectionChanged)
                {
                    Items.Refresh();
                }

                if (destination.ItemsSource is not null && target is not INotifyCollectionChanged)
                {
                    destination.Items.Refresh();
                }

                destination.SetCurrentValue(SelectedItemProperty, item);
                if (!ReferenceEquals(ItemsSource ?? Items, source))
                {
                    return true;
                }

                if (MatchesItem(selected, item) && Items.Count > 0 && SelectedIndex < 0)
                {
                    SetCurrentValue(SelectedIndexProperty, Math.Min(oldIndex, Items.Count - 1));
                }
                else if (selected is not null && !MatchesItem(selected, item) && Items.Contains(selected))
                {
                    SetCurrentValue(SelectedItemProperty, selected);
                }

                return true;
            }
            finally
            {
                _isTransferring = destination._isTransferring = false;
            }
        }

        private bool CanApplyTabTransfer(TabView destination, IList source, IList target)
        {
            return IsEnabled && destination.IsEnabled && CanTransferTabs && destination.CanTransferTabs &&
                TryGetTransferList(out IList? currentSource) && ReferenceEquals(source, currentSource) &&
                destination.TryGetTransferList(out IList? currentTarget) && ReferenceEquals(target, currentTarget);
        }

        private static void RollBackTabTransfer(IList source, IList target, object item, int oldIndex, int sourceItemCount, bool sourceRemovalStarted)
        {
            // A removal can throw after changing the list. Restore only our item and keep
            // changes made to other items by notification handlers.
            try
            {
                if (sourceRemovalStarted && CountTransferItems(source, item, out _) < sourceItemCount)
                {
                    source.Insert(Math.Min(oldIndex, source.Count), item);
                }
            }
            finally
            {
                // Leave the destination copy if the source was not restored or the
                // destination no longer has one identifiable occurrence.
                if (CountTransferItems(source, item, out _) >= sourceItemCount &&
                    CountTransferItems(target, item, out int insertedIndex) is 1)
                {
                    target.RemoveAt(insertedIndex);
                }
            }
        }

        private static int CountTransferItems(IList list, object item, out int index)
        {
            int count = 0;
            index = -1;
            for (int candidateIndex = 0; candidateIndex < list.Count; candidateIndex++)
            {
                if (MatchesItem(item, list[candidateIndex]))
                {
                    index = candidateIndex;
                    count++;
                }
            }

            return count;
        }

        private void RaiseTransferRequested(TabViewTabTransferRequestedEventArgs args)
        {
            TabTransferRequested?.Invoke(this, args);
        }

        private bool TryGetTransferList(out IList? list)
        {
            list = ItemsSource is null ? Items : ItemsSource as IList;
            return list is { IsReadOnly: false, IsFixedSize: false } && list.Count == Items.Count &&
                Items.SortDescriptions.Count is 0 && Items.Filter is null && Items.GroupDescriptions?.Count is not > 0 &&
                (ItemsSource is null || CollectionViewSource.GetDefaultView(ItemsSource) is not ListCollectionView { CustomSort: not null });
        }

        /// <summary>
        /// Gets or sets whether tabs can be reordered by dragging within the header strip or by
        /// pressing Control+Shift+Left or Control+Shift+Right on a header.
        /// </summary>
        public bool CanReorderTabs
        {
            get => (bool)GetValue(CanReorderTabsProperty);
            set => SetValue(CanReorderTabsProperty, value);
        }

        /// <summary>
        /// Occurs before an item is moved. Set Cancel to reject the move or Handled to manage the source directly.
        /// The built-in move supports inline items, observable collections with a native move, and
        /// mutable non-notifying list sources when the view is unfiltered, unsorted, and ungrouped.
        /// </summary>
        public event EventHandler<TabViewTabReorderRequestedEventArgs> TabReorderRequested
        {
            add => AddHandler(TabReorderRequestedEvent, value);
            remove => RemoveHandler(TabReorderRequestedEvent, value);
        }

        /// <summary>
        /// Requests moving an item to a new index in this tab view.
        /// </summary>
        /// <param name="oldIndex">The index of the item to move.</param>
        /// <param name="newIndex">The item's index in the resulting order.</param>
        /// <returns>Whether the move was handled or applied.</returns>
        public bool TryReorderTab(int oldIndex, int newIndex)
        {
            if (!IsEnabled ||
                !CanReorderTabs ||
                _isRequestingReorder ||
                oldIndex < 0 || oldIndex >= Items.Count ||
                newIndex < 0 || newIndex >= Items.Count ||
                oldIndex == newIndex ||
                ItemContainerGenerator.ContainerFromIndex(oldIndex) is UIElement { IsEnabled: false } ||
                ItemContainerGenerator.ContainerFromIndex(newIndex) is UIElement { IsEnabled: false })
            {
                return false;
            }

            int itemCount = Items.Count;
            object? item = Items[oldIndex];
            IEnumerable? source = ItemsSource;
            TabViewTabReorderRequestedEventArgs args = new(this, item, oldIndex, newIndex);
            _isRequestingReorder = true;
            try
            {
                RaiseEvent(args);
                return !args.Cancel && (args.Handled ||
                    (ReferenceEquals(ItemsSource, source) &&
                    Items.Count == itemCount &&
                    MatchesItem(item, Items[oldIndex]) &&
                    TryApplyTabMove(source, item, oldIndex, newIndex)));
            }
            finally
            {
                _isRequestingReorder = false;
            }
        }

        private static bool MatchesItem(object? first, object? second)
        {
            return ReferenceEquals(first, second) || (first is ValueType && Equals(first, second));
        }

        private bool TryApplyTabMove(IEnumerable? source, object? item, int oldIndex, int newIndex)
        {
            if (Items.SortDescriptions.Count > 0 || Items.Filter is not null || Items.GroupDescriptions?.Count > 0 ||
                (source is not null && CollectionViewSource.GetDefaultView(source) is ListCollectionView { CustomSort: not null }))
            {
                return false;
            }

            IList? list = source is null ? Items : source as IList;
            if (list is not { IsReadOnly: false, IsFixedSize: false } ||
                list.Count != Items.Count ||
                !MatchesItem(item, list[oldIndex]))
            {
                return false;
            }

            Action<int, int>? move = GetObservableMove(source);
            if (move is null && source is INotifyCollectionChanged or IBindingList { SupportsChangeNotification: true })
            {
                return false;
            }

            int selection = SelectedIndex;
            bool restoreHeaderFocus = ItemContainerGenerator.ContainerFromIndex(oldIndex) is TabViewItem { IsKeyboardFocused: true };
            if (move is not null)
            {
                move(oldIndex, newIndex);
            }
            else
            {
                MoveListItem(list, item, oldIndex, newIndex, selection);
                if (source is not null)
                {
                    Items.Refresh();
                }
            }

            if (selection == oldIndex)
            {
                selection = newIndex;
            }
            else if (oldIndex < selection && selection <= newIndex)
            {
                selection--;
            }
            else if (newIndex <= selection && selection < oldIndex)
            {
                selection++;
            }

            if (selection >= 0)
            {
                SetCurrentValue(SelectedIndexProperty, selection);
            }

            if (restoreHeaderFocus)
            {
                UpdateLayout();
                if (ItemContainerGenerator.ContainerFromIndex(newIndex) is TabViewItem header)
                {
                    _ = header.Focus();
                }
            }

            return true;
        }

        private static Action<int, int>? GetObservableMove(IEnumerable? source)
        {
            // Walk the base classes so a collection derived from ObservableCollection<T>
            // inherits the same atomic move and can still override MoveItem.
            for (Type? type = source?.GetType(); type is not null; type = type.BaseType)
            {
                if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ObservableCollection<>))
                {
                    MethodInfo? method = type.GetMethod(nameof(ObservableCollection<>.Move), [typeof(int), typeof(int)]);
                    return (Action<int, int>?)method?.CreateDelegate(typeof(Action<int, int>), source);
                }
            }

            return null;
        }

        private void MoveListItem(IList list, object? item, int oldIndex, int newIndex, int selection)
        {
            int originalCount = list.Count;
            try
            {
                list.RemoveAt(oldIndex);
                list.Insert(newIndex, item);
            }
            catch
            {
                if (list.Count == originalCount - 1)
                {
                    list.Insert(oldIndex, item);
                    SetCurrentValue(SelectedIndexProperty, selection);
                }

                throw;
            }
        }

        private static void OnCanReorderTabsChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
        {
            if (args.NewValue is false)
            {
                ((TabView)sender).CancelTabDrag();
            }
        }

        private static void OnCanTransferTabsChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
        {
            TabView view = (TabView)sender;
            view.CoerceValue(AllowDropProperty);
            if (args.NewValue is false && (view._hasTransferPressCapture || !view.CanReorderTabs))
            {
                view.CancelTabDrag();
            }
        }

        private static object CoerceTabAllowDrop(DependencyObject sender, object value)
        {
            return ((TabView)sender).CanTransferTabs || (bool)value;
        }

        /// <inheritdoc />
        protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnPreviewMouseLeftButtonDown(e);
            if (e.Handled || (!CanReorderTabs && !CanTransferTabs) || !IsEnabled || e.ClickCount is not 1 ||
                Keyboard.Modifiers is not ModifierKeys.None)
            {
                return;
            }

            _pressedTab = FindReorderHeader(e.OriginalSource);
            _tabPressOrigin = e.GetPosition(this);
            if (CanTransferTabs && _pressedTab is { } header && _tabContentScroller is not null &&
                Mouse.Captured is null)
            {
                int index = ItemContainerGenerator.IndexFromContainer(header);
                if (index >= 0 && index < Items.Count && Items[index] is { } item &&
                    item is not DependencyObject && TryGetTransferList(out _))
                {
                    // Native capture must exist on the press: the first threshold-crossing move
                    // can already be outside this window. SubTree keeps ordinary header clicks
                    // and selection routed to their original descendants.
                    _hasTransferPressCapture = Mouse.Capture(this, CaptureMode.SubTree);
                }
            }
        }

        /// <inheritdoc />
        protected override void OnPreviewMouseMove(MouseEventArgs e)
        {
            base.OnPreviewMouseMove(e);
            if (_pressedTab is null)
            {
                return;
            }

            if (e.LeftButton is MouseButtonState.Released)
            {
                CancelTabDrag();
                return;
            }

            if (!_isReordering && !InputAncestry.ReachedDragThreshold(_tabPressOrigin, e.GetPosition(this)))
            {
                return;
            }

            if (CanTransferTabs && _tabContentScroller is { } scroller &&
                !new Rect(scroller.RenderSize).Contains(e.GetPosition(scroller)))
            {
                BeginExternalTabDrag();
                e.Handled = true;
            }
            else if (!_isReordering)
            {
                _isReordering = (_hasTransferPressCapture && IsMouseCaptured) || CaptureMouse();
                if (!_isReordering)
                {
                    CancelTabDrag();
                }
                else
                {
                    e.Handled = true;
                }
            }
        }

        private void BeginExternalTabDrag()
        {
            TabViewItem? header = _pressedTab;
            int index = header is null ? -1 : ItemContainerGenerator.IndexFromContainer(header);
            object? item = index >= 0 && index < Items.Count ? Items[index] : null;
            CancelTabDrag();
            if (item is null or DependencyObject || !TryGetTransferList(out _))
            {
                return;
            }

            TabDragData data = new(this, item, index);
            bool released = false;
            bool cancelled = false;
            QueryContinueDrag += OnQueryContinue;
            try
            {
                DragDropEffects effect = DragDrop.DoDragDrop(this, new DataObject(typeof(TabDragData), data), DragDropEffects.Move);
                if (effect is DragDropEffects.None && released && !cancelled && !data.DropAttempted &&
                    CanTransferTabs && index < Items.Count && MatchesItem(item, Items[index]))
                {
                    TabTearOutRequested?.Invoke(this,
                        new TabViewTabTransferRequestedEventArgs(this, destination: null, item, index, newIndex: -1));
                }
            }
            finally
            {
                QueryContinueDrag -= OnQueryContinue;
            }

            void OnQueryContinue(object sender, QueryContinueDragEventArgs e)
            {
                if (e.EscapePressed || e.Action is DragAction.Cancel)
                {
                    cancelled = true;
                }
                else if (e.Action is DragAction.Drop ||
                    !e.KeyStates.HasFlag(DragDropKeyStates.LeftMouseButton))
                {
                    released = true;
                    data.DropAttempted |= data.HoveredDestination is not null;
                }
            }
        }

        /// <inheritdoc />
        protected override void OnDragOver(DragEventArgs e)
        {
            base.OnDragOver(e);
            if (!e.Handled && CanTransferTabs && e.Data.GetData(typeof(TabDragData)) is TabDragData data)
            {
                int insertion = GetTransferInsertionIndex(e);
                data.HoveredDestination = insertion >= 0 ? this : null;
                e.Effects = insertion >= 0 && CanAcceptDrag(data) ? DragDropEffects.Move : DragDropEffects.None;
                e.Handled = true;
            }
        }

        /// <inheritdoc />
        protected override void OnDragLeave(DragEventArgs e)
        {
            base.OnDragLeave(e);
            if (e.Data.GetData(typeof(TabDragData)) is TabDragData data && ReferenceEquals(data.HoveredDestination, this))
            {
                data.HoveredDestination = null;
            }
        }

        /// <inheritdoc />
        protected override void OnDrop(DragEventArgs e)
        {
            Dispatcher.VerifyAccess();
            base.OnDrop(e);
            if (!e.Handled && CanTransferTabs && e.Data.GetData(typeof(TabDragData)) is TabDragData data)
            {
                int insertion = GetTransferInsertionIndex(e);
                data.DropAttempted |= insertion >= 0;
                e.Effects = insertion >= 0 && CanAcceptDrag(data) &&
                    data.Source.TryTransferTabTo(data.SourceIndex, this, insertion)
                    ? DragDropEffects.Move : DragDropEffects.None;
                e.Handled = true;
            }
        }

        private bool CanAcceptDrag(TabDragData data)
        {
            return IsEnabled && !ReferenceEquals(data.Source, this) && ReferenceEquals(Dispatcher, data.Source.Dispatcher) &&
                data.Source.IsEnabled && data.Source.CanTransferTabs && data.SourceIndex < data.Source.Items.Count &&
                MatchesItem(data.Item, data.Source.Items[data.SourceIndex]) &&
                TryGetTransferList(out IList? target) && target?.Contains(data.Item) is false;
        }

        private int GetTransferInsertionIndex(DragEventArgs e)
        {
            if (_tabContentScroller is not { } scroller || !new Rect(scroller.RenderSize).Contains(e.GetPosition(scroller)))
            {
                return -1;
            }

            if (e.OriginalSource is DependencyObject hit && ContainerFromElement(this, hit) is TabViewItem header)
            {
                int index = ItemContainerGenerator.IndexFromContainer(header);
                if (index >= 0)
                {
                    return index + (e.GetPosition(header).X > header.ActualWidth / 2 ? 1 : 0);
                }
            }

            return Items.Count;
        }

        /// <inheritdoc />
        protected override void OnPreviewMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnPreviewMouseLeftButtonUp(e);
            TabViewItem? source = _pressedTab;
            bool isReordering = _isReordering;
            CancelTabDrag();
            if (!isReordering || source is null)
            {
                return;
            }

            int oldIndex = ItemContainerGenerator.IndexFromContainer(source);
            int newIndex = FindDropIndex(e);
            if (newIndex >= 0)
            {
                _ = TryReorderTab(oldIndex, newIndex);
            }

            e.Handled = true;
        }

        /// <inheritdoc />
        protected override void OnLostMouseCapture(MouseEventArgs e)
        {
            base.OnLostMouseCapture(e);
            if (ReferenceEquals(e.OriginalSource, this))
            {
                CancelTabDrag();
            }
        }

        private int FindDropIndex(MouseButtonEventArgs e)
        {
            if (_tabContentScroller is not { } scroller)
            {
                return -1;
            }

            Point position = e.GetPosition(scroller);
            return new Rect(scroller.RenderSize).Contains(position) &&
                VisualTreeHelper.HitTest(scroller, position)?.VisualHit is DependencyObject hit &&
                ContainerFromElement(this, hit) is TabViewItem { IsEnabled: true } destination
                ? ItemContainerGenerator.IndexFromContainer(destination)
                : -1;
        }

        private TabViewItem? FindReorderHeader(object source)
        {
            TabViewItem? header = InputAncestry.FindNonInteractiveAncestor<TabViewItem>(source, this);
            return header is { IsEnabled: true } && ReferenceEquals(ItemsControlFromItemContainer(header), this)
                ? header
                : null;
        }

        private bool HandleReorderKey(KeyEventArgs args)
        {
            if ((_isReordering || _hasTransferPressCapture) && args.Key is Key.Escape)
            {
                CancelTabDrag();
                return true;
            }

            if (!CanReorderTabs ||
                Keyboard.Modifiers != (ModifierKeys.Control | ModifierKeys.Shift) ||
                args.Key is not (Key.Left or Key.Right) ||
                FindReorderHeader(args.OriginalSource) is not TabViewItem header)
            {
                return false;
            }

            int direction = args.Key is Key.Right ? 1 : -1;
            if (FlowDirection is FlowDirection.RightToLeft)
            {
                direction = -direction;
            }

            int index = ItemContainerGenerator.IndexFromContainer(header);
            return TryReorderTab(index, index + direction);
        }

        private void OnReorderMouseLeave(object sender, MouseEventArgs e)
        {
            if (!_isReordering && !_hasTransferPressCapture)
            {
                CancelTabDrag();
            }
        }

        private void CancelTabDrag()
        {
            _pressedTab = null;
            bool releaseCapture = (_isReordering || _hasTransferPressCapture) && IsMouseCaptured;
            _isReordering = false;
            _hasTransferPressCapture = false;
            if (releaseCapture)
            {
                ReleaseMouseCapture();
            }
        }
    }
}
