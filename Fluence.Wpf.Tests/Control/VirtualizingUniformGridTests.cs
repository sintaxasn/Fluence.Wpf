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
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests uniform grid layout and virtualization.
    /// </summary>
    public sealed class VirtualizingUniformGridTests
    {
        /// <summary>
        /// Recycling keeps grid containers associated with the right items during scrolling and collection changes.
        /// </summary>
        [Fact]
        public Task RecyclingPreservesItemIdentityDuringScrollingAndCollectionChangesAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                ObservableCollection<int> items = new(Enumerable.Range(0, 10000));
                CountingListBox list = CreateList(items);
                list.FlowDirection = FlowDirection.RightToLeft;
                Window window = new() { Content = list, Width = 360, Height = 255, ShowActivated = false };

                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Controls.VirtualizingUniformGrid panel = FindPanel(list);
                    IScrollInfo scroll = panel;
                    Assert.InRange(panel.Children.Count, 2, 40);
                    Assert.InRange(list.CreatedContainers, 2, 72);
                    Assert.True(scroll.ExtentHeight > scroll.ViewportHeight);
                    Assert.Null(list.ItemContainerGenerator.ContainerFromIndex(400));
                    HashSet<UIElement> firstContainers = [.. panel.Children.Cast<UIElement>()];

                    panel.BringIndexIntoViewPublic(400);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    ListBoxItem destination = Assert.IsType<ListBoxItem>(list.ItemContainerGenerator.ContainerFromIndex(400));
                    Assert.Equal(400, Assert.IsType<int>(destination.Content));
                    Assert.Null(list.ItemContainerGenerator.ContainerFromIndex(0));
                    Assert.Contains(panel.Children.Cast<UIElement>(), firstContainers.Contains);
                    Assert.InRange(panel.Children.Count, 2, 40);

                    items.RemoveAt(400);
                    items.Insert(400, -4);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    destination = Assert.IsType<ListBoxItem>(list.ItemContainerGenerator.ContainerFromIndex(400));
                    Assert.Equal(-4, Assert.IsType<int>(destination.Content));

                    scroll.SetVerticalOffset(0);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Equal(0, Assert.IsType<int>(Assert.IsType<ListBoxItem>(list.ItemContainerGenerator.ContainerFromIndex(0)).Content));

                    items.Clear();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Empty(panel.Children);
                    Assert.Equal(0.0, scroll.ExtentHeight);
                    Assert.Equal(0.0, scroll.VerticalOffset);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Changing the column count keeps the leading visible grid item in view.
        /// </summary>
        [Fact]
        public Task ChangingColumnCountKeepsTheLeadingVisibleItemInViewAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                CountingListBox list = CreateList(new ObservableCollection<int>(Enumerable.Range(0, 400)));
                Window window = new() { Content = list, Width = 360, Height = 255, ShowActivated = false };

                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Controls.VirtualizingUniformGrid panel = FindPanel(list);
                    IScrollInfo scroll = panel;
                    int oldColumns = (int)(scroll.ViewportWidth / panel.ItemWidth);
                    scroll.SetVerticalOffset((20 * panel.ItemHeight) + 5);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    int leadingItem = 20 * oldColumns;
                    list.Width = 165;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    int newColumns = (int)(scroll.ViewportWidth / panel.ItemWidth);
                    Assert.NotEqual(oldColumns, newColumns);
                    Assert.Equal((leadingItem / newColumns * panel.ItemHeight) + 5, scroll.VerticalOffset, precision: 6);
                    Assert.NotNull(list.ItemContainerGenerator.ContainerFromIndex(leadingItem));
                    Assert.InRange(panel.Children.Count, 2, 40);
                    _ = Assert.Throws<ArgumentException>(() => panel.ItemWidth = 0.0);
                    _ = Assert.Throws<ArgumentException>(() => panel.ItemHeight = double.PositiveInfinity);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// A container that opts out of virtualization remains realized outside the viewport.
        /// </summary>
        [Fact]
        public Task ContainersThatOptOutStayRealizedOutsideTheViewportAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                CountingListBox list = CreateList(new ObservableCollection<int>(Enumerable.Range(0, 400)));
                list.Template = new ControlTemplate(typeof(ListBox))
                {
                    VisualTree = new FrameworkElementFactory(typeof(ItemsPresenter)),
                };
                _ = list.ApplyTemplate();
                ItemsPresenter presenter = Assert.Single(WpfTestSta.FindVisualDescendants<ItemsPresenter>(list));
                _ = presenter.ApplyTemplate();
                Controls.VirtualizingUniformGrid panel = FindPanel(list);
                IScrollInfo scroll = panel;
                scroll.ScrollOwner = new ScrollViewer();
                scroll.CanVerticallyScroll = true;
                Size viewport = new(240, 140);
                list.Measure(viewport);
                list.Arrange(new Rect(viewport));
                Assert.True(scroll.ExtentHeight > scroll.ViewportHeight);
                ListBoxItem retained = Assert.IsType<ListBoxItem>(list.ItemContainerGenerator.ContainerFromIndex(0));
                Assert.NotNull(list.ItemContainerGenerator.ContainerFromIndex(1));
                Assert.Null(list.ItemContainerGenerator.ContainerFromIndex(399));
                VirtualizingPanel.SetIsContainerVirtualizable(retained, value: false);

                scroll.SetVerticalOffset(scroll.ExtentHeight);
                panel.Measure(viewport);
                panel.Arrange(new Rect(viewport));

                Assert.Same(retained, list.ItemContainerGenerator.ContainerFromIndex(0));
                Assert.Equal(0, Assert.IsType<int>(retained.Content));
                Assert.Null(list.ItemContainerGenerator.ContainerFromIndex(1));
                Assert.NotNull(list.ItemContainerGenerator.ContainerFromIndex(399));
            });
        }

        private static CountingListBox CreateList(ObservableCollection<int> items)
        {
            FrameworkElementFactory panel = new(typeof(Controls.VirtualizingUniformGrid));
            panel.SetValue(Controls.VirtualizingUniformGrid.ItemWidthProperty, 50.0);
            panel.SetValue(Controls.VirtualizingUniformGrid.ItemHeightProperty, 24.0);
            CountingListBox list = new() { ItemsSource = items, Width = 240, Height = 140, ItemsPanel = new ItemsPanelTemplate(panel) };
            ScrollViewer.SetCanContentScroll(list, canContentScroll: true);
            ScrollViewer.SetHorizontalScrollBarVisibility(list, ScrollBarVisibility.Disabled);
            ScrollViewer.SetVerticalScrollBarVisibility(list, ScrollBarVisibility.Visible);
            VirtualizingPanel.SetVirtualizationMode(list, VirtualizationMode.Recycling);
            return list;
        }

        private static Controls.VirtualizingUniformGrid FindPanel(ListBox list)
        {
            return Assert.Single(WpfTestSta.FindVisualDescendants<Controls.VirtualizingUniformGrid>(list));
        }

        private sealed class CountingListBox : ListBox
        {
            public int CreatedContainers { get; private set; }

            protected override DependencyObject GetContainerForItemOverride()
            {
                CreatedContainers++;
                return base.GetContainerForItemOverride();
            }
        }
    }
}
