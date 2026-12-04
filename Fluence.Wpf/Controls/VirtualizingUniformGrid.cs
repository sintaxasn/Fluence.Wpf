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
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Fluence.Wpf.Controls
{
    /// <summary>
    /// Lays out fixed-size item containers in rows and realizes the visible rows and a small cache.
    /// </summary>
    /// <remarks>
    /// Use this panel in an ungrouped items control with a finite viewport and
    /// <see cref="ScrollViewer.CanContentScroll"/> enabled. Scroll offsets are in device-independent
    /// pixels. Unbounded width uses one column. Grouped items, disabled virtualization, and
    /// an unbounded or independently scrolled height use ordinary nonvirtualized layout.
    /// </remarks>
    public sealed class VirtualizingUniformGrid : VirtualizingPanel, IScrollInfo
    {
        private const int CachedRows = 1;

        private ScrollViewer? _scrollOwner;
        private Size _extent;
        private Size _viewport;
        private double _horizontalOffset;
        private double _verticalOffset;
        private double _measuredItemHeight;
        private int _columns = 1;
        private int _itemCount;
        private bool _canHorizontallyScroll;
        private bool _canVerticallyScroll;

        /// <summary>
        /// Identifies the fixed cell width dependency property.
        /// </summary>
        public static readonly DependencyProperty ItemWidthProperty = DependencyProperty.Register(
            nameof(ItemWidth), typeof(double), typeof(VirtualizingUniformGrid),
            new FrameworkPropertyMetadata(120.0, FrameworkPropertyMetadataOptions.AffectsMeasure), IsPositiveFinite);

        /// <summary>
        /// Identifies the fixed cell height dependency property.
        /// </summary>
        public static readonly DependencyProperty ItemHeightProperty = DependencyProperty.Register(
            nameof(ItemHeight), typeof(double), typeof(VirtualizingUniformGrid),
            new FrameworkPropertyMetadata(48.0, FrameworkPropertyMetadataOptions.AffectsMeasure), IsPositiveFinite);

        static VirtualizingUniformGrid()
        {
            ClipToBoundsProperty.OverrideMetadata(typeof(VirtualizingUniformGrid), new FrameworkPropertyMetadata(defaultValue: true));
        }

        /// <summary>
        /// Gets or sets the fixed cell width in device-independent pixels.
        /// </summary>
        public double ItemWidth
        {
            get => (double)GetValue(ItemWidthProperty);
            set => SetValue(ItemWidthProperty, value);
        }

        /// <summary>
        /// Gets or sets the fixed cell height in device-independent pixels.
        /// </summary>
        public double ItemHeight
        {
            get => (double)GetValue(ItemHeightProperty);
            set => SetValue(ItemHeightProperty, value);
        }

        bool IScrollInfo.CanHorizontallyScroll
        {
            get => _canHorizontallyScroll;
            set
            {
                if (_canHorizontallyScroll != value)
                {
                    _canHorizontallyScroll = value;
                    InvalidateMeasure();
                }
            }
        }

        bool IScrollInfo.CanVerticallyScroll
        {
            get => _canVerticallyScroll;
            set
            {
                if (_canVerticallyScroll != value)
                {
                    _canVerticallyScroll = value;
                    InvalidateMeasure();
                }
            }
        }

        ScrollViewer? IScrollInfo.ScrollOwner
        {
            get => _scrollOwner;
            set
            {
                if (!ReferenceEquals(_scrollOwner, value))
                {
                    _scrollOwner = value;
                    InvalidateMeasure();
                }
            }
        }

        double IScrollInfo.ExtentWidth => _extent.Width;
        double IScrollInfo.ExtentHeight => _extent.Height;
        double IScrollInfo.ViewportWidth => _viewport.Width;
        double IScrollInfo.ViewportHeight => _viewport.Height;
        double IScrollInfo.HorizontalOffset => _horizontalOffset;
        double IScrollInfo.VerticalOffset => _verticalOffset;

        /// <inheritdoc />
        protected override Size MeasureOverride(Size availableSize)
        {
            // Access the children first so WPF connects the panel's item container generator.
            UIElementCollection children = InternalChildren;
            ItemsControl? owner = ItemsControl.GetItemsOwner(this);
            IItemContainerGenerator? generator = owner is null ? null : ItemContainerGenerator;
            int count = generator is ItemContainerGenerator itemsGenerator
                ? itemsGenerator.Items.Count
                : owner?.Items.Count ?? children.Count;
            int columns = ColumnCount(availableSize.Width);
            int rows = count is 0 ? 0 : ((count - 1) / columns) + 1;
            UpdateScrollInfo(availableSize, count, columns, rows);

            Size cell = new(ItemWidth, ItemHeight);
            if (generator is not null)
            {
                bool virtualize = owner is not null && GetIsVirtualizing(owner) && !owner.IsGrouping
                    && _scrollOwner is not null && _canVerticallyScroll && !double.IsPositiveInfinity(availableSize.Height);
                int first = 0;
                int last = count - 1;
                if (virtualize && rows > 0)
                {
                    int firstRow = (int)Math.Min(rows - 1, Math.Floor(_verticalOffset / ItemHeight));
                    int lastRow = (int)Math.Min(rows - 1, Math.Max(firstRow, Math.Ceiling((_verticalOffset + _viewport.Height) / ItemHeight) - 1.0));
                    first = Math.Max(0, firstRow - CachedRows) * columns;
                    long cachedEndRow = (long)lastRow + 1 + CachedRows;
                    long exclusiveEnd = cachedEndRow * columns;
                    last = (int)Math.Min(last, exclusiveEnd - 1);
                }

                CleanUp(generator, owner, first, last);
                if (first <= last)
                {
                    Realize(generator, first, last);
                }
            }

            foreach (UIElement child in children)
            {
                child.Measure(cell);
            }

            return new Size(Math.Min(_extent.Width, availableSize.Width), Math.Min(_extent.Height, availableSize.Height));
        }

        /// <inheritdoc />
        protected override Size ArrangeOverride(Size finalSize)
        {
            IItemContainerGenerator? generator = ItemsControl.GetItemsOwner(this) is null ? null : ItemContainerGenerator;
            for (int index = 0; index < InternalChildren.Count; index++)
            {
                int itemIndex = generator is null ? index : generator.IndexFromGeneratorPosition(new GeneratorPosition(index, 0));
                if (itemIndex >= 0)
                {
                    Rect slot = GetSlot(itemIndex);
                    slot.Offset(-_horizontalOffset, -_verticalOffset);
                    InternalChildren[index].Arrange(slot);
                }
            }

            return finalSize;
        }

        /// <inheritdoc />
        protected override void OnItemsChanged(object sender, ItemsChangedEventArgs args)
        {
            base.OnItemsChanged(sender, args);
            if (args.ItemUICount > 0 && args.Action is NotifyCollectionChangedAction.Remove or
                NotifyCollectionChangedAction.Replace or NotifyCollectionChangedAction.Move)
            {
                int index = args.Action is NotifyCollectionChangedAction.Move ? args.OldPosition.Index : args.Position.Index;
                if (index >= 0 && index < InternalChildren.Count)
                {
                    RemoveInternalChildRange(index, Math.Min(args.ItemUICount, InternalChildren.Count - index));
                }
            }

            InvalidateMeasure();
        }

        /// <inheritdoc />
        protected override void BringIndexIntoView(int index)
        {
            if (index < 0 || index >= _itemCount)
            {
                return;
            }

            ScrollToSlot(GetSlot(index));
            UpdateLayout();
            if (_scrollOwner is null && ItemContainerGenerator is ItemContainerGenerator generator
                && generator.ContainerFromIndex(index) is FrameworkElement element)
            {
                element.BringIntoView();
            }
        }

        private static bool IsPositiveFinite(object value)
        {
            return (double)value > 0.0 && !double.IsInfinity((double)value);
        }

        private int ColumnCount(double width)
        {
            return double.IsPositiveInfinity(width) ? 1 : (int)Math.Max(1.0, Math.Min(int.MaxValue, Math.Floor(width / ItemWidth)));
        }

        private void UpdateScrollInfo(Size availableSize, int count, int columns, int rows)
        {
            Size oldExtent = _extent;
            Size oldViewport = _viewport;
            double oldVerticalOffset = _verticalOffset;
            double oldHorizontalOffset = _horizontalOffset;
            double verticalTarget = _verticalOffset;
            if (count > 0 && _itemCount > 0 && _measuredItemHeight > 0.0
                && (columns != _columns || !ItemHeight.Equals(_measuredItemHeight)))
            {
                double oldRow = _verticalOffset / _measuredItemHeight;
                double wholeRow = Math.Floor(oldRow);
                int anchorItem = (int)Math.Min(count - 1, wholeRow * _columns);
                verticalTarget = ((anchorItem / columns) + (oldRow - wholeRow)) * ItemHeight;
            }

            _itemCount = count;
            _columns = columns;
            _measuredItemHeight = ItemHeight;
            _extent = new Size(
                Math.Min(double.MaxValue, Math.Min(count, columns) * ItemWidth),
                Math.Min(double.MaxValue, rows * ItemHeight));
            _viewport = new Size(
                double.IsPositiveInfinity(availableSize.Width) ? _extent.Width : availableSize.Width,
                double.IsPositiveInfinity(availableSize.Height) ? _extent.Height : availableSize.Height);
            _horizontalOffset = CoerceOffset(_horizontalOffset, _canHorizontallyScroll, _extent.Width, _viewport.Width);
            _verticalOffset = CoerceOffset(verticalTarget, _canVerticallyScroll, _extent.Height, _viewport.Height);
            if (_extent != oldExtent || _viewport != oldViewport || !_verticalOffset.Equals(oldVerticalOffset)
                || !_horizontalOffset.Equals(oldHorizontalOffset))
            {
                _scrollOwner?.InvalidateScrollInfo();
            }
        }

        private void CleanUp(IItemContainerGenerator generator, ItemsControl? owner, int first, int last)
        {
            bool recycle = owner is not null && GetVirtualizationMode(owner) is VirtualizationMode.Recycling;
            for (int index = InternalChildren.Count - 1; index >= 0; index--)
            {
                GeneratorPosition position = new(index, 0);
                int itemIndex = generator.IndexFromGeneratorPosition(position);
                UIElement child = InternalChildren[index];
                if ((itemIndex >= first && itemIndex <= last) || child.IsKeyboardFocusWithin || !GetIsContainerVirtualizable(child))
                {
                    continue;
                }

                if (recycle && generator is IRecyclingItemContainerGenerator recyclingGenerator)
                {
                    recyclingGenerator.Recycle(position, 1);
                }
                else
                {
                    generator.Remove(position, 1);
                }

                RemoveInternalChildRange(index, 1);
            }
        }

        private void Realize(IItemContainerGenerator generator, int first, int last)
        {
            GeneratorPosition position = generator.GeneratorPositionFromIndex(first);
            int childIndex = position.Offset is 0 ? position.Index : position.Index + 1;
            using IDisposable generation = generator.StartAt(position, GeneratorDirection.Forward, allowStartAtRealizedItem: true);
            for (int itemIndex = first; itemIndex <= last; itemIndex++, childIndex++)
            {
                if (generator.GenerateNext(out bool newlyRealized) is not UIElement child)
                {
                    break;
                }

                if (newlyRealized || childIndex >= InternalChildren.Count || !ReferenceEquals(InternalChildren[childIndex], child))
                {
                    InsertInternalChild(childIndex, child);
                    generator.PrepareItemContainer(child);
                }
            }
        }

        private Rect GetSlot(int index)
        {
            double x = index % _columns * ItemWidth;
            double y = index / _columns * ItemHeight;
            return new Rect(x, y, ItemWidth, ItemHeight);
        }

        private void ScrollToSlot(Rect slot)
        {
            SetHorizontalOffset(VisibleOffset(slot.Left, slot.Right, _horizontalOffset, _viewport.Width));
            SetVerticalOffset(VisibleOffset(slot.Top, slot.Bottom, _verticalOffset, _viewport.Height));
        }

        private static double VisibleOffset(double start, double end, double offset, double viewport)
        {
            return start < offset || end - start > viewport ? start : Math.Max(offset, end - viewport);
        }

        private static double CoerceOffset(double value, bool canScroll, double extent, double viewport)
        {
            return canScroll && !double.IsNaN(value) ? Math.Max(0.0, Math.Min(value, extent - viewport)) : 0.0;
        }

        private void SetHorizontalOffset(double offset)
        {
            double result = CoerceOffset(offset, _canHorizontallyScroll, _extent.Width, _viewport.Width);
            if (!_horizontalOffset.Equals(result))
            {
                _horizontalOffset = result;
                InvalidateArrange();
                _scrollOwner?.InvalidateScrollInfo();
            }
        }

        private void SetVerticalOffset(double offset)
        {
            double result = CoerceOffset(offset, _canVerticallyScroll, _extent.Height, _viewport.Height);
            if (!_verticalOffset.Equals(result))
            {
                _verticalOffset = result;
                InvalidateMeasure();
                _scrollOwner?.InvalidateScrollInfo();
            }
        }

        void IScrollInfo.SetHorizontalOffset(double offset)
        {
            SetHorizontalOffset(offset);
        }

        void IScrollInfo.SetVerticalOffset(double offset)
        {
            SetVerticalOffset(offset);
        }

        void IScrollInfo.LineUp()
        {
            SetVerticalOffset(_verticalOffset - ItemHeight);
        }

        void IScrollInfo.LineDown()
        {
            SetVerticalOffset(_verticalOffset + ItemHeight);
        }

        void IScrollInfo.LineLeft()
        {
            SetHorizontalOffset(_horizontalOffset - ItemWidth);
        }

        void IScrollInfo.LineRight()
        {
            SetHorizontalOffset(_horizontalOffset + ItemWidth);
        }

        void IScrollInfo.PageUp()
        {
            SetVerticalOffset(_verticalOffset - _viewport.Height);
        }

        void IScrollInfo.PageDown()
        {
            SetVerticalOffset(_verticalOffset + _viewport.Height);
        }

        void IScrollInfo.PageLeft()
        {
            SetHorizontalOffset(_horizontalOffset - _viewport.Width);
        }

        void IScrollInfo.PageRight()
        {
            SetHorizontalOffset(_horizontalOffset + _viewport.Width);
        }

        void IScrollInfo.MouseWheelUp()
        {
            SetVerticalOffset(_verticalOffset - WheelDistance(ItemHeight, _viewport.Height));
        }

        void IScrollInfo.MouseWheelDown()
        {
            SetVerticalOffset(_verticalOffset + WheelDistance(ItemHeight, _viewport.Height));
        }

        void IScrollInfo.MouseWheelLeft()
        {
            SetHorizontalOffset(_horizontalOffset - WheelDistance(ItemWidth, _viewport.Width));
        }

        void IScrollInfo.MouseWheelRight()
        {
            SetHorizontalOffset(_horizontalOffset + WheelDistance(ItemWidth, _viewport.Width));
        }

        private static double WheelDistance(double cell, double viewport)
        {
            int lines = SystemParameters.WheelScrollLines;
            return lines < 0 ? viewport : lines * cell;
        }

        Rect IScrollInfo.MakeVisible(Visual visual, Rect rectangle)
        {
            if (rectangle.IsEmpty || !IsAncestorOf(visual))
            {
                return Rect.Empty;
            }

            Rect contentRect = visual.TransformToAncestor(this).TransformBounds(rectangle);
            contentRect.Offset(_horizontalOffset, _verticalOffset);
            ScrollToSlot(contentRect);
            contentRect.Offset(-_horizontalOffset, -_verticalOffset);
            contentRect.Intersect(new Rect(_viewport));
            return contentRect;
        }
    }
}
