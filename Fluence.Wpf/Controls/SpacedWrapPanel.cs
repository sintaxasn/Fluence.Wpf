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
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;

namespace Fluence.Wpf.Controls
{
    /// <summary>
    /// Wraps children into rows or columns with independent spacing and padding.
    /// </summary>
    public sealed class SpacedWrapPanel : Panel
    {
        /// <summary>
        /// Identifies the <see cref="Orientation"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(
            nameof(Orientation), typeof(Orientation), typeof(SpacedWrapPanel),
            new FrameworkPropertyMetadata(Orientation.Horizontal, FrameworkPropertyMetadataOptions.AffectsMeasure),
            static value => value is Orientation.Horizontal or Orientation.Vertical);

        /// <summary>
        /// Identifies the <see cref="HorizontalSpacing"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty HorizontalSpacingProperty = DependencyProperty.Register(
            nameof(HorizontalSpacing), typeof(double), typeof(SpacedWrapPanel),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsMeasure),
            static value => IsSpacing((double)value));

        /// <summary>
        /// Identifies the <see cref="VerticalSpacing"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty VerticalSpacingProperty = DependencyProperty.Register(
            nameof(VerticalSpacing), typeof(double), typeof(SpacedWrapPanel),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsMeasure),
            static value => IsSpacing((double)value));

        /// <summary>
        /// Identifies the <see cref="Padding"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty PaddingProperty = DependencyProperty.Register(
            nameof(Padding), typeof(Thickness), typeof(SpacedWrapPanel),
            new FrameworkPropertyMetadata(new Thickness(0.0), FrameworkPropertyMetadataOptions.AffectsMeasure),
            IsPadding);

        /// <summary>
        /// Identifies the <see cref="StretchMode"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty StretchModeProperty = DependencyProperty.Register(
            nameof(StretchMode), typeof(WrapPanelStretchMode), typeof(SpacedWrapPanel),
            new FrameworkPropertyMetadata(WrapPanelStretchMode.None, FrameworkPropertyMetadataOptions.AffectsArrange),
            static value => value is WrapPanelStretchMode.None or WrapPanelStretchMode.Last);

        /// <summary>
        /// Gets or sets the direction in which children are added to each line.
        /// </summary>
        public Orientation Orientation
        {
            get => (Orientation)GetValue(OrientationProperty);
            set => SetValue(OrientationProperty, value);
        }

        /// <summary>
        /// Gets or sets the horizontal spacing in device-independent pixels.
        /// </summary>
        public double HorizontalSpacing
        {
            get => (double)GetValue(HorizontalSpacingProperty);
            set => SetValue(HorizontalSpacingProperty, value);
        }

        /// <summary>
        /// Gets or sets the vertical spacing in device-independent pixels.
        /// </summary>
        public double VerticalSpacing
        {
            get => (double)GetValue(VerticalSpacingProperty);
            set => SetValue(VerticalSpacingProperty, value);
        }

        /// <summary>
        /// Gets or sets the space between the panel edges and its children.
        /// </summary>
        public Thickness Padding
        {
            get => (Thickness)GetValue(PaddingProperty);
            set => SetValue(PaddingProperty, value);
        }

        /// <summary>
        /// Gets or sets how the final visible child on each line uses remaining space.
        /// </summary>
        public WrapPanelStretchMode StretchMode
        {
            get => (WrapPanelStretchMode)GetValue(StretchModeProperty);
            set => SetValue(StretchModeProperty, value);
        }

        private bool IsHorizontal => Orientation is Orientation.Horizontal;
        private double MainSpacing => IsHorizontal ? HorizontalSpacing : VerticalSpacing;
        private double CrossSpacing => IsHorizontal ? VerticalSpacing : HorizontalSpacing;

        /// <inheritdoc />
        protected override Size MeasureOverride(Size availableSize)
        {
            Thickness padding = Padding;
            Size inner = GetInnerSize(availableSize, padding);
            foreach (UIElement child in InternalChildren)
            {
                if (child.Visibility is not Visibility.Collapsed)
                {
                    child.Measure(inner);
                }
            }

            double main = 0.0;
            double cross = 0.0;
            bool hasLine = false;
            foreach (Line line in GetLines(GetMain(inner)))
            {
                main = Math.Max(main, line.Main);
                cross += line.Cross + (hasLine ? CrossSpacing : 0.0);
                hasLine = true;
            }

            Size result = FromAxes(main, cross);
            return new Size(result.Width + padding.Left + padding.Right, result.Height + padding.Top + padding.Bottom);
        }

        /// <inheritdoc />
        protected override Size ArrangeOverride(Size finalSize)
        {
            Thickness padding = Padding;
            double mainLimit = GetMain(GetInnerSize(finalSize, padding));
            double cross = IsHorizontal ? padding.Top : padding.Left;
            foreach (Line line in GetLines(mainLimit))
            {
                double main = IsHorizontal ? padding.Left : padding.Top;
                double extra = StretchMode is WrapPanelStretchMode.Last ? Math.Max(0.0, mainLimit - line.Main) : 0.0;
                for (int index = line.First; index <= line.Last; index++)
                {
                    UIElement child = InternalChildren[index];
                    if (child.Visibility is Visibility.Collapsed)
                    {
                        continue;
                    }

                    double childMain = GetMain(child.DesiredSize) + (index == line.Last ? extra : 0.0);
                    Rect slot = IsHorizontal
                        ? new Rect(main, cross, childMain, line.Cross)
                        : new Rect(cross, main, line.Cross, childMain);
                    child.Arrange(slot);
                    main += childMain + MainSpacing;
                }

                cross += line.Cross + CrossSpacing;
            }

            return finalSize;
        }

        private IEnumerable<Line> GetLines(double mainLimit)
        {
            int first = -1;
            int last = -1;
            double main = 0.0;
            double cross = 0.0;
            for (int index = 0; index < InternalChildren.Count; index++)
            {
                UIElement child = InternalChildren[index];
                if (child.Visibility is Visibility.Collapsed)
                {
                    continue;
                }

                double childMain = GetMain(child.DesiredSize);
                if (first >= 0 && main + MainSpacing + childMain > mainLimit)
                {
                    yield return new Line(first, last, main, cross);
                    first = -1;
                    main = 0.0;
                    cross = 0.0;
                }

                if (first < 0)
                {
                    first = index;
                }
                else
                {
                    main += MainSpacing;
                }

                main += childMain;
                cross = Math.Max(cross, GetCross(child.DesiredSize));
                last = index;
            }

            if (first >= 0)
            {
                yield return new Line(first, last, main, cross);
            }
        }

        private double GetMain(Size size)
        {
            return IsHorizontal ? size.Width : size.Height;
        }
        private double GetCross(Size size)
        {
            return IsHorizontal ? size.Height : size.Width;
        }
        private Size FromAxes(double main, double cross)
        {
            return IsHorizontal ? new Size(main, cross) : new Size(cross, main);
        }

        private static Size GetInnerSize(Size size, Thickness padding)
        {
            return new(Math.Max(0.0, size.Width - padding.Left - padding.Right),
                Math.Max(0.0, size.Height - padding.Top - padding.Bottom));
        }

        private static bool IsSpacing(double value)
        {
            return value >= 0.0 && !double.IsInfinity(value);
        }

        private static bool IsPadding(object value)
        {
            return value is Thickness padding && IsSpacing(padding.Left) && IsSpacing(padding.Top)
            && IsSpacing(padding.Right) && IsSpacing(padding.Bottom);
        }

        [StructLayout(LayoutKind.Auto)]
        private readonly struct Line(int first, int last, double main, double cross)
        {
            internal int First { get; } = first;
            internal int Last { get; } = last;
            internal double Main { get; } = main;
            internal double Cross { get; } = cross;
        }
    }
}
