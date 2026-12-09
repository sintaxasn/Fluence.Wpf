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
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests tab reordering while retaining selection and item identity.
    /// </summary>
    public sealed class TabViewReorderTests
    {
        /// <summary>
        /// Pressing for a transfer captures the pointer before movement and cancellation releases capture.
        /// </summary>
        [Fact]
        public Task TransferPressCapturesBeforeMovementAndReleasesOnCancellationAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                _ = TestApp.EnsureLibraryTheme();
                ObservableCollection<string> items = ["First", "Second"];
                Controls.TabView view = new() { ItemsSource = items, CanTransferTabs = true };
                Window window = new() { Content = view, Width = 400, Height = 200 };
                // Changing real mouse capture makes WPF send a move from the desktop pointer.
                // This test supplies presses and releases only, so keep that incidental move
                // out of the TabView's drag gesture while exercising native capture normally.
                window.PreviewMouseMove += static (_, e) => e.Handled = true;
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    _ = Mouse.Capture(element: null);
                    Controls.TabViewItem header = Assert.IsType<Controls.TabViewItem>(view.ItemContainerGenerator.ContainerFromIndex(1));

                    MouseButtonEventArgs press = RaiseButton(header, Mouse.PreviewMouseDownEvent);
                    Assert.False(press.Handled);
                    Assert.Same(view, Mouse.Captured);
                    Assert.True(view.IsMouseCaptured);

                    // Leaving the view before the first move must retain native capture.
                    view.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = UIElement.MouseLeaveEvent });
                    Assert.Same(view, Mouse.Captured);

                    _ = RaiseButton(header, Mouse.PreviewMouseUpEvent);
                    Assert.False(view.IsMouseCaptured);

                    _ = RaiseButton(header, Mouse.PreviewMouseDownEvent);
                    Assert.Same(view, Mouse.Captured);
                    _ = Mouse.Capture(element: null);
                    Assert.False(view.IsMouseCaptured);

                    _ = RaiseButton(header, Mouse.PreviewMouseDownEvent);
                    Assert.Same(view, Mouse.Captured);
                    view.CanTransferTabs = false;
                    Assert.False(view.IsMouseCaptured);

                    view.CanReorderTabs = true;
                    _ = RaiseButton(header, Mouse.PreviewMouseDownEvent);
                    Assert.False(view.IsMouseCaptured);
                    _ = RaiseButton(header, Mouse.PreviewMouseUpEvent);

                    view.CanTransferTabs = true;
                    _ = header.ApplyTemplate();
                    Button close = Assert.IsType<Button>(header.Template.FindName("PART_CloseButton", header), exactMatch: false);
                    _ = RaiseButton(close, Mouse.PreviewMouseDownEvent);
                    Assert.False(view.IsMouseCaptured);
                }
                finally
                {
                    _ = Mouse.Capture(element: null);
                    window.Close();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                }
            });
        }

        private static MouseButtonEventArgs RaiseButton(UIElement source, RoutedEvent routedEvent)
        {
            MouseButtonEventArgs args = new(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = routedEvent };
            source.RaiseEvent(args);
            return args;
        }

        /// <summary>
        /// Reordering inline tabs requires opt-in and preserves selection.
        /// </summary>
        [Fact]
        public Task InlineReorderRequiresOptInAndPreservesSelectionAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.TabViewItem first = new() { Header = "First" };
                Controls.TabViewItem second = new() { Header = "Second" };
                Controls.TabViewItem third = new() { Header = "Third" };
                Controls.TabView view = new();
                _ = view.Items.Add(first);
                _ = view.Items.Add(second);
                _ = view.Items.Add(third);
                view.SelectedIndex = 0;

                Assert.False(view.TryReorderTab(0, 2));
                view.CanReorderTabs = true;
                Assert.True(view.TryReorderTab(0, 2));
                Assert.Same(second, view.Items[0]);
                Assert.Same(third, view.Items[1]);
                Assert.Same(first, view.Items[2]);
                Assert.Same(first, view.SelectedItem);
                Assert.Equal(2, view.SelectedIndex);
                Assert.False(view.TryReorderTab(2, -1));
                Assert.False(view.TryReorderTab(0, 0));
            });
        }

        /// <summary>
        /// A derived observable collection raises one move notification and preserves the selected tab.
        /// </summary>
        [Fact]
        public Task DerivedObservableSourceRaisesOneMoveAndPreservesSelectionAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Version first = new(1, 0);
                Version second = new(2, 0);
                Version third = new(3, 0);
                VersionTabs items = [first, second, third];
                List<NotifyCollectionChangedEventArgs> changes = [];
                items.CollectionChanged += (_, args) => changes.Add(args);
                Controls.TabView view = new() { CanReorderTabs = true, ItemsSource = items, SelectedIndex = 1 };
                TabViewTabReorderRequestedEventArgs? request = null;
                void Cancel(object? sender, TabViewTabReorderRequestedEventArgs args)
                {
                    request = args;
                    args.Cancel = true;
                }

                view.TabReorderRequested += Cancel;
                Assert.False(view.TryReorderTab(0, 2));
                Assert.NotNull(request);
                Assert.Same(first, request.Item);
                Assert.Equal(0, request.OldIndex);
                Assert.Equal(2, request.NewIndex);
                Assert.Same(first, items[0]);
                Assert.Empty(changes);

                view.TabReorderRequested -= Cancel;
                Assert.True(view.TryReorderTab(0, 2));
                Assert.Equal(new[] { second, third, first }, items);
                NotifyCollectionChangedEventArgs change = Assert.Single(changes);
                Assert.Equal(NotifyCollectionChangedAction.Move, change.Action);
                Assert.Equal(0, change.OldStartingIndex);
                Assert.Equal(2, change.NewStartingIndex);
                Assert.NotNull(change.NewItems);
                Assert.Same(first, Assert.Single(change.NewItems));
                Assert.Same(second, view.SelectedItem);
                Assert.Equal(0, view.SelectedIndex);
            });
        }

        /// <summary>
        /// Moving an item in a plain list refreshes the tab view.
        /// </summary>
        [Fact]
        public Task PlainListRefreshesTheViewAfterMoveAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                List<string> items = ["One", "Two", "Three"];
                Controls.TabView view = new() { CanReorderTabs = true, ItemsSource = items, SelectedIndex = 0 };
                Assert.True(view.TryReorderTab(0, 2));
                Assert.Equal(["Two", "Three", "One"], items, StringComparer.Ordinal);
                Assert.Equal("One", view.Items[2]);
                Assert.Equal("One", view.SelectedItem);
            });
        }

        /// <summary>
        /// A notifying source without a native move operation leaves reordering to the caller.
        /// </summary>
        [Fact]
        public Task NotifyingListWithoutNativeMoveLeavesReorderingToTheCallerAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                BindingList<string> items = ["One", "Two", "Three"];
                List<ListChangedEventArgs> changes = [];
                items.ListChanged += (_, args) => changes.Add(args);
                Controls.TabView view = new() { CanReorderTabs = true, ItemsSource = items };

                Assert.False(view.TryReorderTab(0, 2));
                Assert.Equal(["One", "Two", "Three"], items, StringComparer.Ordinal);
                Assert.Empty(changes);

                view.TabReorderRequested += static (_, args) => args.Handled = true;
                Assert.True(view.TryReorderTab(0, 2));
                Assert.Empty(changes);
            });
        }

        /// <summary>
        /// Default reordering preserves a read-only source.
        /// </summary>
        [Fact]
        public Task ReadOnlySourceIsNeverMutatedByDefaultAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                object first = new();
                object second = new();
                ReadOnlyCollection<object> items = Array.AsReadOnly([first, second]);
                Controls.TabView view = new() { CanReorderTabs = true, ItemsSource = items };
                Assert.False(view.TryReorderTab(0, 1));
                Assert.Same(first, items[0]);

                view.TabReorderRequested += static (_, args) => args.Handled = true;
                Assert.True(view.TryReorderTab(0, 1));
                Assert.Same(first, items[0]);
            });
        }

        /// <summary>
        /// Reordering a custom-sorted view leaves the move to the caller.
        /// </summary>
        [Fact]
        public Task CustomSortedViewLeavesReorderingToTheCallerAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                ObservableCollection<string> items = ["C", "B", "A"];
                ListCollectionView sorted = Assert.IsType<ListCollectionView>(CollectionViewSource.GetDefaultView(items));
                sorted.CustomSort = Comparer.DefaultInvariant;
                Controls.TabView view = new() { CanReorderTabs = true, ItemsSource = items, SelectedIndex = 1 };
                int moveNotifications = 0;
                items.CollectionChanged += (_, _) => moveNotifications++;

                Assert.Empty(view.Items.SortDescriptions);
                Assert.Equal("B", view.SelectedItem);
                Assert.False(view.TryReorderTab(1, 0));
                Assert.Equal(["C", "B", "A"], items, StringComparer.Ordinal);
                Assert.Equal("A", view.Items[0]);
                Assert.Equal("B", view.SelectedItem);
                Assert.Equal(0, moveNotifications);

                view.TabReorderRequested += static (_, args) => args.Handled = true;
                Assert.True(view.TryReorderTab(1, 0));
                Assert.Equal(["C", "B", "A"], items, StringComparer.Ordinal);
                Assert.Equal("B", view.SelectedItem);
            });
        }

        private sealed class VersionTabs : ObservableCollection<Version>;

        /// <summary>
        /// A transfer requires participation by both views and acceptance by the destination.
        /// </summary>
        [Fact]
        public Task TransferRequiresBothViewsAndDestinationAcceptanceAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                object first = new();
                object second = new();
                ObservableCollection<object> sourceItems = [first, second];
                ObservableCollection<object> targetItems = [];
                Controls.TabView source = new() { ItemsSource = sourceItems, SelectedItem = first };
                Controls.TabView target = new() { ItemsSource = targetItems };
                Assert.False(source.TryTransferTabTo(0, target, 0));
                source.CanTransferTabs = true;
                target.CanTransferTabs = true;
                target.TabTransferRequested += Reject;
                Assert.False(source.TryTransferTabTo(0, target, 0));
                Assert.Equal([first, second], sourceItems);
                Assert.Empty(targetItems);
                Assert.Same(first, source.SelectedItem);
                target.TabTransferRequested -= Reject;

                ObservableCollection<object> replacement = [];
                target.TabTransferRequested += Replace;
                Assert.False(source.TryTransferTabTo(0, target, 0));
                Assert.Equal([first, second], sourceItems);
                Assert.Empty(targetItems);
                Assert.Empty(replacement);
                target.TabTransferRequested -= Replace;
                target.ItemsSource = targetItems;

                Assert.True(source.TryTransferTabTo(0, target, 0));
                Assert.Equal([second], sourceItems);
                Assert.Equal([first], targetItems);
                Assert.Same(first, target.SelectedItem);

                static void Reject(object? sender, TabViewTabTransferRequestedEventArgs args)
                {
                    args.Cancel = true;
                }

                void Replace(object? sender, TabViewTabTransferRequestedEventArgs args)
                {
                    target.ItemsSource = replacement;
                }
            });
        }

        /// <summary>
        /// A transfer cancels if a destination notification reorders the source.
        /// </summary>
        [Fact]
        public Task TransferAbortsWhenDestinationNotificationReordersSourceAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                object first = new();
                object second = new();
                object existing = new();
                ObservableCollection<object> sourceItems = [first, second];
                ObservableCollection<object> targetItems = [existing];
                Controls.TabView source = new() { ItemsSource = sourceItems, CanTransferTabs = true };
                Controls.TabView target = new() { ItemsSource = targetItems, CanTransferTabs = true };
                targetItems.CollectionChanged += (_, args) =>
                {
                    if (args.Action is NotifyCollectionChangedAction.Add)
                    {
                        sourceItems.Move(0, 1);
                    }
                };

                Assert.False(source.TryTransferTabTo(0, target, 1));
                Assert.Equal([second, first], sourceItems);
                Assert.Equal([existing], targetItems);
            });
        }

        /// <summary>
        /// A transfer cancels if a destination notification replaces the items source.
        /// </summary>
        /// <param name="replaceSource">Whether to replace the current item source.</param>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public Task TransferAbortsWhenDestinationNotificationReplacesItemsSourceAsync(bool replaceSource)
        {
            return WpfTestSta.RunOnStaAsync(() =>
            {
                object first = new();
                object second = new();
                ObservableCollection<object> sourceItems = [first, second];
                ObservableCollection<object> targetItems = [];
                ObservableCollection<object> replacement = [];
                Controls.TabView source = new() { ItemsSource = sourceItems, CanTransferTabs = true };
                Controls.TabView target = new() { ItemsSource = targetItems, CanTransferTabs = true };
                Controls.TabView changedView = replaceSource ? source : target;
                targetItems.CollectionChanged += (_, args) =>
                {
                    if (args.Action is NotifyCollectionChangedAction.Add)
                    {
                        changedView.ItemsSource = replacement;
                    }
                };

                Assert.False(source.TryTransferTabTo(0, target, 0));
                Assert.Equal([first, second], sourceItems);
                Assert.Empty(targetItems);
                Assert.Empty(replacement);
                Assert.Same(replacement, changedView.ItemsSource);
            });
        }

        /// <summary>
        /// A transfer preserves changes made by an observer even when the observer throws.
        /// </summary>
        /// <param name="throwOnDestination">Whether the destination raises an exception during the operation.</param>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public Task TransferPreservesObserverChangesWhenNotificationThrowsAsync(bool throwOnDestination)
        {
            return WpfTestSta.RunOnStaAsync(() =>
            {
                object first = new();
                object second = new();
                object other = new();
                ObservableCollection<object> sourceItems = [first, second];
                ObservableCollection<object> targetItems = [];
                Controls.TabView source = new() { ItemsSource = sourceItems, CanTransferTabs = true };
                Controls.TabView target = new() { ItemsSource = targetItems, CanTransferTabs = true };
                InvalidOperationException failure = new("Observer failed");

                if (throwOnDestination)
                {
                    targetItems.CollectionChanged += (_, args) =>
                    {
                        if (args.Action is NotifyCollectionChangedAction.Add)
                        {
                            sourceItems.Move(0, 1);
                            throw failure;
                        }
                    };
                }
                else
                {
                    sourceItems.CollectionChanged += (_, args) =>
                    {
                        if (args.Action is NotifyCollectionChangedAction.Remove)
                        {
                            targetItems.Add(other);
                            throw failure;
                        }
                    };
                }

                Assert.Same(failure, Assert.Throws<InvalidOperationException>(() => source.TryTransferTabTo(0, target, 0)));
                if (throwOnDestination)
                {
                    Assert.Equal([second, first], sourceItems);
                    Assert.Empty(targetItems);
                }
                else
                {
                    Assert.Equal([first, second], sourceItems);
                    Assert.Equal([other], targetItems);
                }
            });
        }

        /// <summary>
        /// A transfer restores the source item if a removal notification deletes the destination copy.
        /// </summary>
        [Fact]
        public Task TransferRestoresSourceWhenRemovalNotificationRemovesDestinationCopyAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                object first = new();
                object second = new();
                object existing = new();
                ObservableCollection<object> sourceItems = [first, second];
                ObservableCollection<object> targetItems = [existing];
                Controls.TabView source = new() { ItemsSource = sourceItems, CanTransferTabs = true };
                Controls.TabView target = new() { ItemsSource = targetItems, CanTransferTabs = true };
                sourceItems.CollectionChanged += (_, args) =>
                {
                    if (args.Action is NotifyCollectionChangedAction.Remove)
                    {
                        Assert.True(targetItems.Remove(first));
                    }
                };

                Assert.False(source.TryTransferTabTo(0, target, 1));
                Assert.Equal([first, second], sourceItems);
                Assert.Equal([existing], targetItems);
            });
        }

        /// <summary>
        /// A transfer cancels if the removal notification replaces the source.
        /// </summary>
        [Fact]
        public Task TransferAbortsWhenRemovalNotificationReplacesSourceAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                object first = new();
                object second = new();
                ObservableCollection<object> sourceItems = [first, second];
                ObservableCollection<object> targetItems = [];
                ObservableCollection<object> replacement = [first];
                Controls.TabView source = new() { ItemsSource = sourceItems, CanTransferTabs = true };
                Controls.TabView target = new() { ItemsSource = targetItems, CanTransferTabs = true };
                sourceItems.CollectionChanged += (_, args) =>
                {
                    if (args.Action is NotifyCollectionChangedAction.Remove)
                    {
                        source.ItemsSource = replacement;
                    }
                };

                Assert.False(source.TryTransferTabTo(0, target, 0));
                Assert.Equal([first, second], sourceItems);
                Assert.Empty(targetItems);
                Assert.Same(first, Assert.Single(replacement));
                Assert.Same(replacement, source.ItemsSource);
            });
        }

        /// <summary>
        /// Transferring between plain lists refreshes both views.
        /// </summary>
        [Fact]
        public Task TransferRefreshesPlainListsAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                List<int> sourceItems = [1, 2];
                List<int> targetItems = [3];
                Controls.TabView source = new() { ItemsSource = sourceItems, CanTransferTabs = true };
                Controls.TabView target = new() { ItemsSource = targetItems, CanTransferTabs = true };

                Assert.True(source.TryTransferTabTo(0, target, 1));
                Assert.Equal([2], sourceItems);
                Assert.Equal([3, 1], targetItems);
                Assert.Equal(2, source.Items[0]);
                Assert.Equal(1, target.SelectedItem);
            });
        }

        /// <summary>
        /// Tab transfer rejects visual items and sources with a shaped collection view.
        /// </summary>
        [Fact]
        public Task TransferRejectsVisualItemsAndShapedSourceAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.TabView source = new() { CanTransferTabs = true };
                Controls.TabView target = new() { CanTransferTabs = true };
                Controls.TabViewItem visual = new() { Header = "Visual" };
                _ = source.Items.Add(visual);
                Assert.False(source.TryTransferTabTo(0, target, 0));
                Assert.Same(visual, source.Items[0]);
                Assert.Empty(target.Items);

                ObservableCollection<string> items = ["B", "A"];
                Controls.TabView shaped = new() { CanTransferTabs = true, ItemsSource = items };
                shaped.Items.SortDescriptions.Add(new SortDescription(string.Empty, ListSortDirection.Ascending));
                Assert.False(shaped.TryTransferTabTo(0, target, 0));
                Assert.Equal(["B", "A"], items);
            });
        }
    }
}
