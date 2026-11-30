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

namespace Fluence.Wpf.Controls
{
    /// <summary>
    /// Places successive children in the shortest available column.
    /// </summary>
    public sealed class StaggeredPanel : Panel
    {
        /// <summary>
        /// Identifies the <see cref="DesiredColumnWidth"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty DesiredColumnWidthProperty = DependencyProperty.Register(
            nameof(DesiredColumnWidth), typeof(double), typeof(StaggeredPanel),
            new FrameworkPropertyMetadata(160.0, FrameworkPropertyMetadataOptions.AffectsMeasure),
            static value => (double)value > 0.0 && !double.IsInfinity((double)value));

        /// <summary>
        /// Identifies the <see cref="ColumnSpacing"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty ColumnSpacingProperty = DependencyProperty.Register(
            nameof(ColumnSpacing), typeof(double), typeof(StaggeredPanel),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsMeasure), IsSpacing);

        /// <summary>
        /// Identifies the <see cref="RowSpacing"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty RowSpacingProperty = DependencyProperty.Register(
            nameof(RowSpacing), typeof(double), typeof(StaggeredPanel),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsMeasure), IsSpacing);

        /// <summary>
        /// Gets or sets the target width used to determine how many equal-width columns fit.
        /// </summary>
        public double DesiredColumnWidth
        {
            get => (double)GetValue(DesiredColumnWidthProperty);
            set => SetValue(DesiredColumnWidthProperty, value);
        }

        /// <summary>
        /// Gets or sets the horizontal space between columns.
        /// </summary>
        public double ColumnSpacing
        {
            get => (double)GetValue(ColumnSpacingProperty);
            set => SetValue(ColumnSpacingProperty, value);
        }

        /// <summary>
        /// Gets or sets the vertical space between successive children in a column.
        /// </summary>
        public double RowSpacing
        {
            get => (double)GetValue(RowSpacingProperty);
            set => SetValue(RowSpacingProperty, value);
        }

        /// <inheritdoc />
        protected override Size MeasureOverride(Size availableSize)
        {
            return Layout(availableSize.Width, arrange: false);
        }

        /// <inheritdoc />
        protected override Size ArrangeOverride(Size finalSize)
        {
            _ = Layout(finalSize.Width, arrange: true);
            return finalSize;
        }

        private Size Layout(double width, bool arrange)
        {
            int visibleChildren = 0;
            foreach (UIElement child in InternalChildren)
            {
                if (child.Visibility is not Visibility.Collapsed)
                {
                    visibleChildren++;
                }
            }

            if (visibleChildren is 0)
            {
                return default;
            }

            double spacing = ColumnSpacing;
            double calculatedColumns = double.IsPositiveInfinity(width)
                ? 1.0
                : Math.Max(1.0, Math.Floor((width + spacing) / (DesiredColumnWidth + spacing)));
            int columnCount = (int)Math.Min(visibleChildren, calculatedColumns);
            double columnWidth = double.IsPositiveInfinity(width)
                ? DesiredColumnWidth
                : Math.Max(0.0, (width - ((columnCount - 1) * spacing)) / columnCount);
            double[] bottoms = new double[columnCount];
            Size childConstraint = new(columnWidth, double.PositiveInfinity);
            double height = 0.0;
            bool hasChild = false;

            foreach (UIElement child in InternalChildren)
            {
                if (child.Visibility is Visibility.Collapsed)
                {
                    continue;
                }

                int column = 0;
                for (int index = 1; index < columnCount; index++)
                {
                    if (bottoms[index] < bottoms[column])
                    {
                        column = index;
                    }
                }

                child.Measure(childConstraint);
                double top = bottoms[column];
                double bottom = top + child.DesiredSize.Height;
                bottoms[column] = bottom + RowSpacing;
                height = Math.Max(height, bottom);
                hasChild = true;
                if (arrange)
                {
                    double left = column * (columnWidth + spacing);
                    child.Arrange(new Rect(left, top, columnWidth, child.DesiredSize.Height));
                }
            }

            return hasChild ? new Size(double.IsPositiveInfinity(width) ? columnWidth : width, height) : default;
        }

        private static bool IsSpacing(object value)
        {
            return (double)value >= 0.0 && !double.IsInfinity((double)value);
        }
    }
}
