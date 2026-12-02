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
using System.Collections.Specialized;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Threading;

namespace Fluence.Wpf.Controls
{
    /// <summary>
    /// A Fluent Design tree view with Fluent hover, selection, and expand/collapse visuals.
    /// Items are represented by <see cref="TreeViewItem"/> containers.
    /// Authority: WinUI 3 TreeView_themeresources.xaml.
    /// </summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0053", Justification = "Consumers can derive custom WPF controls from this control.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0104", Justification = "The public XAML and CLR name identifies the Fluence counterpart of the WPF control.")]
    public class TreeView : System.Windows.Controls.TreeView
    {
        private sealed class DataReferenceComparer : IEqualityComparer<object>
        {
            public static readonly DataReferenceComparer Instance = new();
            public new bool Equals(object? x, object? y)
            {
                return ReferenceEquals(x, y);
            }
            public int GetHashCode(object obj)
            {
                return RuntimeHelpers.GetHashCode(obj);
            }
        }
        private readonly ArrayList _selectedItems = [];
        private readonly HashSet<TreeViewItem> _parentsWithGeneratedChildren = [];
        private DispatcherOperation? _pendingChildSelectionRefresh;
        private bool _updatingSelectionChecks;
        private bool _updatingDataSelection;
        private DispatcherOperation? _pendingSelectionRefresh;

        /// <summary>
        /// Initializes static members of the TreeView class and overrides the default style metadata.
        /// </summary>
        /// <remarks>This static constructor ensures that the TreeView control uses its own style by
        /// default, rather than inheriting the style from its base class. This is important for custom control theming
        /// in WPF.</remarks>
        static TreeView()
        {
            DefaultStyleKeyProperty.OverrideMetadata(
                typeof(TreeView),
                new FrameworkPropertyMetadata(typeof(TreeView)));
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="TreeView"/> class.
        /// </summary>
        public TreeView()
        {
            SelectedItems = _selectedItems;
            ItemContainerGenerator.StatusChanged += OnContainerStatusChanged;
        }

        /// <summary>
        /// Identifies the <see cref="SelectionMode"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty SelectionModeProperty =
            DependencyProperty.Register(
                nameof(SelectionMode),
                typeof(TreeViewSelectionMode),
                typeof(TreeView),
                new FrameworkPropertyMetadata(
                    TreeViewSelectionMode.Single,
                    FrameworkPropertyMetadataOptions.AffectsMeasure,
                    OnSelectionModeChanged));

        /// <summary>
        /// Gets or sets the selection mode used by the tree view.
        /// </summary>
        public TreeViewSelectionMode SelectionMode
        {
            get => (TreeViewSelectionMode)GetValue(SelectionModeProperty);
            set => SetValue(SelectionModeProperty, value);
        }

        /// <summary>
        /// Identifies <see cref="DataSelectionAdapter"/>.
        /// </summary>
        public static readonly DependencyProperty DataSelectionAdapterProperty =
            DependencyProperty.Register(nameof(DataSelectionAdapter), typeof(ITreeViewSelectionAdapter), typeof(TreeView),
                new PropertyMetadata(defaultValue: null, propertyChangedCallback: OnDataSelectionAdapterChanged));

        /// <summary>
        /// Gets or sets the optional data-owned selection contract. In Multiple mode this
        /// enables selection of unrealized descendants and virtualized scrolling.
        /// </summary>
        public ITreeViewSelectionAdapter? DataSelectionAdapter
        {
            get => (ITreeViewSelectionAdapter?)GetValue(DataSelectionAdapterProperty);
            set => SetValue(DataSelectionAdapterProperty, value);
        }

        private static readonly DependencyPropertyKey IsDataSelectionActivePropertyKey =
            DependencyProperty.RegisterReadOnly(nameof(IsDataSelectionActive), typeof(bool), typeof(TreeView),
                new PropertyMetadata(defaultValue: false));

        /// <summary>
        /// Identifies the read-only <see cref="IsDataSelectionActive"/> property.
        /// </summary>
        public static readonly DependencyProperty IsDataSelectionActiveProperty = IsDataSelectionActivePropertyKey.DependencyProperty;

        /// <summary>
        /// Gets whether Multiple mode uses the data-owned selection contract.
        /// </summary>
        public bool IsDataSelectionActive => (bool)GetValue(IsDataSelectionActiveProperty);

        private void UpdateDataSelectionActive()
        {
            SetValue(IsDataSelectionActivePropertyKey,
                SelectionMode is TreeViewSelectionMode.Multiple && DataSelectionAdapter is not null);
        }

        private static void OnDataSelectionAdapterChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            TreeView tree = (TreeView)d;
            if (e.OldValue is ITreeViewSelectionAdapter oldAdapter)
            {
                WeakEventManager<ITreeViewSelectionAdapter, EventArgs>.RemoveHandler(oldAdapter,
                    nameof(ITreeViewSelectionAdapter.StateChanged), tree.OnDataSelectionChanged);
            }
            if (e.NewValue is ITreeViewSelectionAdapter newAdapter)
            {
                WeakEventManager<ITreeViewSelectionAdapter, EventArgs>.AddHandler(newAdapter,
                    nameof(ITreeViewSelectionAdapter.StateChanged), tree.OnDataSelectionChanged);
            }
            tree.UpdateDataSelectionActive();
            tree.ApplySelectionModeToItems();
            if (tree.SelectionMode is TreeViewSelectionMode.Multiple && tree.DataSelectionAdapter is null)
            {
                tree.RebuildMultipleSelectedItems();
            }
            else
            {
                tree.RefreshDataSelection();
            }
        }

        private void OnDataSelectionChanged(object? sender, EventArgs e)
        {
            RefreshDataSelection();
        }

        /// <summary>
        /// Reconciles selection after an adapter-owned model change.
        /// </summary>
        public void RefreshDataSelection()
        {
            ITreeViewSelectionAdapter? adapter = DataSelectionAdapter;
            if (SelectionMode is not TreeViewSelectionMode.Multiple || adapter is null || _updatingDataSelection)
            {
                return;
            }

            _updatingDataSelection = true;
            try
            {
                HashSet<object> normalizationPath = new(DataReferenceComparer.Instance);
                foreach (object root in Items)
                {
                    _ = NormalizeDataSubtree(root, adapter, normalizationPath);
                }
                ArrayList selected = [];
                HashSet<object> visited = new(DataReferenceComparer.Instance);
                foreach (object root in Items)
                {
                    CollectDataSelection(root, adapter, visited, selected);
                }
                if (!MatchesSelectedItems(selected))
                {
                    _selectedItems.Clear();
                    _selectedItems.AddRange(selected);
                }
                RefreshRealizedDataSelection(this, adapter);
            }
            finally
            {
                _updatingDataSelection = false;
            }
        }

        private static void CollectDataSelection(object item, ITreeViewSelectionAdapter adapter,
            HashSet<object> visited, IList selected)
        {
            if (!visited.Add(item))
            {
                return;
            }
            if (adapter.GetChecked(item) is true)
            {
                _ = selected.Add(item);
            }
            foreach (object child in adapter.GetChildren(item))
            {
                CollectDataSelection(child, adapter, visited, selected);
            }
        }

        private static void RefreshRealizedDataSelection(ItemsControl owner, ITreeViewSelectionAdapter adapter)
        {
            for (int index = 0; index < owner.Items.Count; index++)
            {
                object item = owner.Items[index];
                if (GetChildContainer(owner, index) is not TreeViewItem container)
                {
                    continue;
                }
                container.SetCurrentValue(TreeViewItem.IsSelectionCheckedProperty, adapter.GetChecked(item));
                RefreshRealizedDataSelection(container, adapter);
            }
        }

        internal void ApplyDataSelectionToContainer(TreeViewItem container, object item)
        {
            if (SelectionMode is not TreeViewSelectionMode.Multiple || DataSelectionAdapter is not { } adapter)
            {
                return;
            }

            bool wasUpdating = _updatingDataSelection;
            _updatingDataSelection = true;
            try
            {
                container.SetCurrentValue(TreeViewItem.IsSelectionCheckedProperty, adapter.GetChecked(item));
            }
            finally
            {
                _updatingDataSelection = wasUpdating;
            }
        }

        private void UpdateDataSelection(object item, bool? value)
        {
            ITreeViewSelectionAdapter adapter = DataSelectionAdapter!;
            _updatingDataSelection = true;
            try
            {
                if (value is bool definite)
                {
                    HashSet<object> path = new(DataReferenceComparer.Instance);
                    SetDataSubtree(item, definite, adapter, path);
                }
            }
            finally
            {
                _updatingDataSelection = false;
            }
            RefreshDataSelection();
        }

        private static void SetDataSubtree(object item, bool value, ITreeViewSelectionAdapter adapter, HashSet<object> path)
        {
            if (!path.Add(item))
            {
                return;
            }
            try
            {
                adapter.SetChecked(item, value);
                foreach (object child in adapter.GetChildren(item))
                {
                    SetDataSubtree(child, value, adapter, path);
                }
            }
            finally
            {
                _ = path.Remove(item);
            }
        }

        private static bool? NormalizeDataSubtree(object item, ITreeViewSelectionAdapter adapter, HashSet<object> path)
        {
            if (!path.Add(item))
            {
                return adapter.GetChecked(item);
            }
            try
            {
                int count = 0;
                int checkedCount = 0;
                bool partial = false;
                foreach (object child in adapter.GetChildren(item))
                {
                    count++;
                    bool? state = NormalizeDataSubtree(child, adapter, path);
                    if (state is true)
                    {
                        checkedCount++;
                    }
                    else if (state is null)
                    {
                        partial = true;
                    }
                }
                if (count is 0)
                {
                    return adapter.GetChecked(item);
                }
                bool? result = checkedCount == count ? true : checkedCount is 0 && !partial ? false : null;
                if (adapter.GetChecked(item) != result)
                {
                    adapter.SetChecked(item, result);
                }
                return result;
            }
            finally
            {
                _ = path.Remove(item);
            }
        }

        /// <summary>
        /// Gets the live list of currently selected items.
        /// </summary>
        public IList SelectedItems { get; }

        /// <inheritdoc />
        protected override DependencyObject GetContainerForItemOverride()
        {
            return new TreeViewItem();
        }

        /// <inheritdoc />
        protected override bool IsItemItsOwnContainerOverride(object item)
        {
            return item is TreeViewItem;
        }

        /// <inheritdoc />
        protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
        {
            TreeViewItem.PrepareGeneratedContainer(element, item, base.PrepareContainerForItemOverride);

            if (element is TreeViewItem treeViewItem)
            {
                treeViewItem.CoerceSelectionForOwner(this);
                ApplyDataSelectionToContainer(treeViewItem, item);
            }
        }

        /// <inheritdoc />
        protected override void ClearContainerForItemOverride(DependencyObject element, object item)
        {
            if (element is TreeViewItem container)
            {
                container.ClearPendingChildChecksInSubtree();
            }

            base.ClearContainerForItemOverride(element, item);
        }

        /// <inheritdoc />
        protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
        {
            base.OnItemsChanged(e);
            ReconcileSelectionAfterItemsChanged(parent: null, e);
        }

        /// <summary>
        /// Reconciles the live selection after a root or child collection changes, using
        /// only its existing containers. Does not expand or realize any tree branch.
        /// </summary>
        /// <param name="parent">The changed child collection's owner, or null for the root.</param>
        /// <param name="e">The collection change to reconcile.</param>
        internal void ReconcileSelectionAfterItemsChanged(TreeViewItem? parent, NotifyCollectionChangedEventArgs e)
        {
            if (DataSelectionAdapter is not null)
            {
                RefreshDataSelection();
                return;
            }
            if (SelectionMode is not TreeViewSelectionMode.Multiple)
            {
                return;
            }

            if (_updatingSelectionChecks)
            {
                if (parent is not null)
                {
                    parent.NeedsDeferredChildReconciliation = true;
                    QueueChildSelectionRefresh(parent);
                }

                return;
            }

            // An unchecked addition cannot remove a selection or change an unchecked parent.
            // Inspect only the added subtree instead of walking every existing root on each add.
            if (e.Action is NotifyCollectionChangedAction.Add
                && (parent is null || parent.IsSelectionChecked is false)
                && e.NewItems is { } addedItems
                && !ContainsSelectionState(parent ?? (ItemsControl)this, addedItems))
            {
                return;
            }

            _updatingSelectionChecks = true;
            try
            {
                if (parent is not null)
                {
                    parent.SetCurrentValue(TreeViewItem.IsSelectionCheckedProperty, GetChildSelectionState(parent));
                    UpdateAncestorSelectionStates(parent);
                }
                RebuildMultipleSelectedItems();
            }
            finally
            {
                EndSelectionUpdate();
            }
        }

        /// <inheritdoc />
        protected override void OnSelectedItemChanged(RoutedPropertyChangedEventArgs<object> e)
        {
            base.OnSelectedItemChanged(e);

            if (SelectionMode is TreeViewSelectionMode.Single)
            {
                _selectedItems.Clear();
                if (e.NewValue is not null)
                {
                    _ = _selectedItems.Add(e.NewValue);
                }
            }
            else if (SelectionMode is TreeViewSelectionMode.None)
            {
                _selectedItems.Clear();
            }
        }

        /// <inheritdoc />
        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            if (e.Key is Key.Space && ToggleMultipleSelectionItem(e.OriginalSource as DependencyObject))
            {
                e.Handled = true;
                return;
            }

            base.OnPreviewKeyDown(e);
        }

        internal void UpdateSelectionFromItem(TreeViewItem item, bool? isSelected)
        {
            if (DataSelectionAdapter is not null && SelectionMode is TreeViewSelectionMode.Multiple)
            {
                if (!_updatingDataSelection)
                {
                    UpdateDataSelection(GetSelectedItemValue(item), isSelected);
                }
                return;
            }
            if (_updatingSelectionChecks)
            {
                return;
            }

            if (SelectionMode is TreeViewSelectionMode.None)
            {
                _selectedItems.Clear();
                if (item.IsSelectionChecked is not false)
                {
                    item.SetCurrentValue(TreeViewItem.IsSelectionCheckedProperty, value: false);
                }

                return;
            }

            object selectedItem = GetSelectedItemValue(item);

            if (SelectionMode is TreeViewSelectionMode.Single)
            {
                _selectedItems.Clear();
                if (isSelected is true)
                {
                    _ = _selectedItems.Add(selectedItem);
                    item.SetCurrentValue(System.Windows.Controls.TreeViewItem.IsSelectedProperty, value: true);
                }

                return;
            }

            _updatingSelectionChecks = true;
            try
            {
                if (isSelected is not null)
                {
                    ApplySelectionStateToDescendants(item, isSelected.Value);
                }

                UpdateAncestorSelectionStates(item);
                if (SelectionMode is TreeViewSelectionMode.Multiple)
                {
                    RebuildMultipleSelectedItems();
                }
            }
            finally
            {
                EndSelectionUpdate();
            }
        }

        internal void ApplySelectionModeToItems()
        {
            if (DataSelectionAdapter is not null && SelectionMode is TreeViewSelectionMode.Multiple)
            {
                RefreshDataSelection();
                return;
            }
            if (SelectionMode is not TreeViewSelectionMode.Multiple)
            {
                _ = _pendingChildSelectionRefresh?.Abort();
                _pendingChildSelectionRefresh = null;
                _parentsWithGeneratedChildren.Clear();
            }

            if (SelectionMode is TreeViewSelectionMode.None)
            {
                _selectedItems.Clear();
            }
            else if (SelectionMode is TreeViewSelectionMode.Single)
            {
                _selectedItems.Clear();
                if (SelectedItem is not null)
                {
                    _ = _selectedItems.Add(SelectedItem);
                }
            }

            ApplySelectionModeToContainers(this);
        }

        internal void QueueChildSelectionRefresh(TreeViewItem parent)
        {
            if (SelectionMode is TreeViewSelectionMode.Multiple && DataSelectionAdapter is null)
            {
                _ = _parentsWithGeneratedChildren.Add(parent);
                ScheduleChildSelectionRefresh();
            }
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "VSTHRD001", Justification = "The control retains the native dispatcher operation to coalesce or cancel pending UI work.")]
        private void ScheduleChildSelectionRefresh()
        {
            if (!_updatingSelectionChecks && _parentsWithGeneratedChildren.Count > 0)
            {
                _pendingChildSelectionRefresh ??= Dispatcher.BeginInvoke(
                    DispatcherPriority.Loaded, new Action(RefreshGeneratedChildSelections));
            }
        }

        private void EndSelectionUpdate()
        {
            _updatingSelectionChecks = false;
            ScheduleChildSelectionRefresh();
        }

        private void RefreshGeneratedChildSelections()
        {
            _pendingChildSelectionRefresh = null;
            if (DataSelectionAdapter is not null)
            {
                _parentsWithGeneratedChildren.Clear();
                return;
            }
            if (_updatingSelectionChecks)
            {
                return;
            }

            TreeViewItem[] parents = [.. _parentsWithGeneratedChildren];
            _parentsWithGeneratedChildren.Clear();
            if (SelectionMode is not TreeViewSelectionMode.Multiple)
            {
                return;
            }

            bool replayed = false;
            _updatingSelectionChecks = true;
            try
            {
                foreach (TreeViewItem parent in parents)
                {
                    if (SelectionMode is not TreeViewSelectionMode.Multiple)
                    {
                        return;
                    }

                    if (!parent.NeedsDeferredChildReconciliation || !ReferenceEquals(FindOwningTreeView(parent), this))
                    {
                        continue;
                    }

                    replayed = true;
                    ReplayPendingChildChecks(parent);
                    if (SelectionMode is TreeViewSelectionMode.Multiple && ReferenceEquals(FindOwningTreeView(parent), this))
                    {
                        parent.NeedsDeferredChildReconciliation = parent.PendingChildChecks is not null
                            || HasUnrealizedChildren(parent);
                        parent.SetCurrentValue(TreeViewItem.IsSelectionCheckedProperty, GetChildSelectionState(parent));
                        if (SelectionMode is TreeViewSelectionMode.Multiple)
                        {
                            UpdateAncestorSelectionStates(parent);
                        }
                    }
                }

                if (replayed && SelectionMode is TreeViewSelectionMode.Multiple)
                {
                    RebuildMultipleSelectedItems();
                }
            }
            finally
            {
                EndSelectionUpdate();
            }
        }

        private void ReplayPendingChildChecks(TreeViewItem parent)
        {
            for (int index = 0;
                SelectionMode is TreeViewSelectionMode.Multiple && parent.PendingChildChecks is { } pending
                    && index < pending.Count && index < parent.Items.Count;
                index++)
            {
                if (pending[index] is bool isChecked && GetChildContainer(parent, index) is TreeViewItem child)
                {
                    pending[index] = null;
                    ApplySelectionToChild(parent, child, GetSelectedItemValue(child), isChecked);
                }
            }

            if (parent.PendingChildChecks is { } remaining && !remaining.Exists(static value => value is not null))
            {
                parent.PendingChildChecks = null;
            }
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "VSTHRD001", Justification = "The control retains the native dispatcher operation to coalesce or cancel pending UI work.")]
        private void OnContainerStatusChanged(object? sender, EventArgs e)
        {
            // A checked-state binding can be evaluated before its new container has an
            // owner. Reconcile once generation completes, including after retemplating.
            if (SelectionMode is TreeViewSelectionMode.Multiple
                && DataSelectionAdapter is null
                && ItemContainerGenerator.Status is GeneratorStatus.ContainersGenerated
                && !_updatingSelectionChecks
                && _pendingSelectionRefresh is not { Status: DispatcherOperationStatus.Pending })
            {
                _pendingSelectionRefresh = Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(RefreshBoundSelection));
            }
        }

        private void RefreshBoundSelection()
        {
            _pendingSelectionRefresh = null;
            if (DataSelectionAdapter is not null)
            {
                return;
            }
            if (!IsLoaded || SelectionMode is not TreeViewSelectionMode.Multiple)
            {
                return;
            }

            _updatingSelectionChecks = true;
            try
            {
                foreach (object item in Items)
                {
                    if (ItemContainerGenerator.ContainerFromItem(item) is TreeViewItem container)
                    {
                        container.GetBindingExpression(TreeViewItem.IsSelectionCheckedProperty)?.UpdateTarget();
                    }
                }
                RebuildMultipleSelectedItems();
            }
            finally
            {
                EndSelectionUpdate();
            }
        }

        private static void OnSelectionModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is TreeView treeView)
            {
                treeView.UpdateDataSelectionActive();
                treeView.ApplySelectionModeToItems();
            }
        }

        private bool ToggleMultipleSelectionItem(DependencyObject? source)
        {
            if (SelectionMode is not TreeViewSelectionMode.Multiple)
            {
                return false;
            }

            TreeViewItem? item = FindTreeViewItemFromSource(source);
            if (item is null)
            {
                return false;
            }

            item.SetCurrentValue(TreeViewItem.IsSelectionCheckedProperty, item.IsSelectionChecked is not true);
            return true;
        }

        private static TreeViewItem? FindTreeViewItemFromSource(DependencyObject? source)
        {
            DependencyObject? current = source;
            while (current is not null)
            {
                if (current is TreeViewItem item)
                {
                    return item;
                }

                current = LogicalTreeHelper.GetParent(current) ?? GetVisualParent(current);
            }

            return null;
        }

        private static DependencyObject? GetVisualParent(DependencyObject source)
        {
            return source is Visual or Visual3D
                ? VisualTreeHelper.GetParent(source)
                : null;
        }

        private static void ApplySelectionModeToContainers(ItemsControl owner)
        {
            foreach (object item in owner.Items)
            {
                TreeViewItem? container = owner.ItemContainerGenerator.ContainerFromItem(item) as TreeViewItem;
                container ??= item as TreeViewItem;

                if (container is null)
                {
                    continue;
                }

                TreeView? treeView = FindOwningTreeView(container);
                if (treeView is not null && treeView.SelectionMode is not TreeViewSelectionMode.Multiple)
                {
                    container.PendingChildChecks = null;
                    container.NeedsDeferredChildReconciliation = false;
                    container.SetCurrentValue(TreeViewItem.IsSelectionCheckedProperty, value: false);
                }

                container.CoerceSelectionForOwner(treeView);
                ApplySelectionModeToContainers(container);
            }
        }

        private static TreeView? FindOwningTreeView(DependencyObject item)
        {
            ItemsControl? owner = ItemsControlFromItemContainer(item);

            while (owner is TreeViewItem treeViewItem)
            {
                owner = ItemsControlFromItemContainer(treeViewItem);
            }

            return owner as TreeView;
        }

        private static TreeViewItem? GetChildContainer(ItemsControl parent, int index)
        {
            return parent.ItemContainerGenerator.ContainerFromIndex(index) as TreeViewItem
                ?? parent.Items[index] as TreeViewItem;
        }

        private static bool HasUnrealizedChildren(TreeViewItem parent)
        {
            for (int index = 0; index < parent.Items.Count; index++)
            {
                if (GetChildContainer(parent, index) is null)
                {
                    return true;
                }
            }

            return false;
        }

        private void ApplySelectionStateToDescendants(TreeViewItem item, bool isSelected)
        {
            List<(TreeViewItem Container, object Item)>? realized = null;
            List<bool?>? pending = null;
            for (int index = 0; index < item.Items.Count; index++)
            {
                if (GetChildContainer(item, index) is TreeViewItem container)
                {
                    realized ??= [];
                    realized.Add((container, GetSelectedItemValue(container)));
                }
                else
                {
                    pending ??= [.. new bool?[item.Items.Count]];
                    pending[index] = isSelected;
                }
            }

            // Register by occurrence before updating TwoWay bindings, which can change Items.
            item.PendingChildChecks = pending;
            item.NeedsDeferredChildReconciliation = pending is not null;
            if (realized is not null)
            {
                foreach ((TreeViewItem child, object dataItem) in realized)
                {
                    ApplySelectionToChild(item, child, dataItem, isSelected);
                }
            }
        }

        private void ApplySelectionToChild(TreeViewItem parent, TreeViewItem child, object dataItem, bool isChecked)
        {
            if (SelectionMode is TreeViewSelectionMode.Multiple && IsCurrentChild(parent, child, dataItem))
            {
                child.SetCurrentValue(TreeViewItem.IsSelectionCheckedProperty, isChecked);
                if (SelectionMode is TreeViewSelectionMode.Multiple && IsCurrentChild(parent, child, dataItem))
                {
                    ApplySelectionStateToDescendants(child, isChecked);
                }
            }
        }

        private static bool IsCurrentChild(TreeViewItem parent, TreeViewItem child, object dataItem)
        {
            // A binding setter may remove or replace a sibling, reusing its container.
            return ReferenceEquals(GetSelectedItemValue(child), dataItem)
                && (ReferenceEquals(ItemsControlFromItemContainer(child), parent)
                    || (ReferenceEquals(child, dataItem) && parent.Items.Contains(child)));
        }

        private void UpdateAncestorSelectionStates(TreeViewItem item)
        {
            ItemsControl? owner = ItemsControlFromItemContainer(item);
            while (SelectionMode is TreeViewSelectionMode.Multiple && owner is TreeViewItem parent)
            {
                parent.SetCurrentValue(TreeViewItem.IsSelectionCheckedProperty, GetChildSelectionState(parent));
                owner = ItemsControlFromItemContainer(parent);
            }
        }

        private static bool? GetChildSelectionState(TreeViewItem parent)
        {
            int childCount = 0;
            int checkedCount = 0;
            bool hasPartialChild = false;

            for (int index = 0; index < parent.Items.Count; index++)
            {
                bool? pending = parent.PendingChildChecks is { } checks && index < checks.Count
                    ? checks[index] : null;
                TreeViewItem? container = GetChildContainer(parent, index);
                if (pending is null && container is null)
                {
                    continue;
                }

                childCount++;
                bool? state = pending ?? container?.IsSelectionChecked;
                if (state is true)
                {
                    checkedCount++;
                }
                else if (state is null)
                {
                    hasPartialChild = true;
                }
            }

            return childCount switch
            {
                0 => parent.Items.Count is 0 ? false : parent.IsSelectionChecked,
                _ when checkedCount == childCount => true,
                _ when checkedCount is 0 && !hasPartialChild => false,
                _ => null,
            };
        }

        private static bool ContainsSelectionState(ItemsControl owner, IList items)
        {
            foreach (object item in items)
            {
                TreeViewItem? container = item as TreeViewItem
                    ?? owner.ItemContainerGenerator.ContainerFromItem(item) as TreeViewItem;
                if (container is not null
                    && (container.IsSelectionChecked is not false || ContainsSelectionState(container, container.Items)))
                {
                    return true;
                }
            }

            return false;
        }

        private void RebuildMultipleSelectedItems()
        {
            ArrayList current = [];
            AddCheckedItems(this, current);
            if (MatchesSelectedItems(current))
            {
                return;
            }
            _selectedItems.Clear();
            _selectedItems.AddRange(current);
        }

        private bool MatchesSelectedItems(IList current)
        {
            if (current.Count != _selectedItems.Count)
            {
                return false;
            }
            for (int index = 0; index < current.Count; index++)
            {
                if (!ReferenceEquals(current[index], _selectedItems[index]))
                {
                    return false;
                }
            }
            return true;
        }

        private static void AddCheckedItems(ItemsControl owner, IList selection)
        {
            foreach (object item in owner.Items)
            {
                TreeViewItem? container = owner.ItemContainerGenerator.ContainerFromItem(item) as TreeViewItem;
                container ??= item as TreeViewItem;

                if (container is null)
                {
                    continue;
                }

                if (container.IsSelectionChecked is true)
                {
                    object selectedItem = GetSelectedItemValue(container);
                    if (!selection.Contains(selectedItem))
                    {
                        _ = selection.Add(selectedItem);
                    }
                }

                AddCheckedItems(container, selection);
            }
        }

        private static object GetSelectedItemValue(TreeViewItem item)
        {
            ItemsControl? owner = ItemsControlFromItemContainer(item);
            object? generatedItem = owner?.ItemContainerGenerator.ItemFromContainer(item);

            return generatedItem is not null && generatedItem != DependencyProperty.UnsetValue
                ? generatedItem
                : item;
        }
    }
}
