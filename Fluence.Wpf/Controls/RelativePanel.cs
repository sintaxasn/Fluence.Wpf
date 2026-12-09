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
    /// Positions children using panel edges, centers, and relationships with siblings.
    /// </summary>
    /// <remarks>
    /// Sibling targets are element references. In XAML, supply them with an ElementName binding.
    /// Panel-edge constraints take precedence over sibling alignment, followed by adjacency.
    /// Centering applies when neither edge is constrained. Two opposing edges determine the child's
    /// slot. If the trailing edge is before the leading edge, the slot has zero length.
    /// An unconstrained measure uses the minimum panel size that fits the children's measured
    /// lengths and satisfiable relationships. Unconstrained children start at the logical leading
    /// corner. Horizontal relationships mirror through WPF's normal right-to-left layout.
    /// Cycles and references outside the panel are invalid.
    /// </remarks>
    public sealed class RelativePanel : Panel
    {
        private const FrameworkPropertyMetadataOptions LayoutFlags =
            FrameworkPropertyMetadataOptions.AffectsParentMeasure | FrameworkPropertyMetadataOptions.AffectsParentArrange;

        /// <summary>
        /// Identifies the AlignLeftWithPanel attached property.
        /// </summary>
        public static readonly DependencyProperty AlignLeftWithPanelProperty = RegisterPanelAnchor("AlignLeftWithPanel");

        /// <summary>
        /// Identifies the AlignRightWithPanel attached property.
        /// </summary>
        public static readonly DependencyProperty AlignRightWithPanelProperty = RegisterPanelAnchor("AlignRightWithPanel");

        /// <summary>
        /// Identifies the AlignTopWithPanel attached property.
        /// </summary>
        public static readonly DependencyProperty AlignTopWithPanelProperty = RegisterPanelAnchor("AlignTopWithPanel");

        /// <summary>
        /// Identifies the AlignBottomWithPanel attached property.
        /// </summary>
        public static readonly DependencyProperty AlignBottomWithPanelProperty = RegisterPanelAnchor("AlignBottomWithPanel");

        /// <summary>
        /// Identifies the AlignHorizontalCenterWithPanel attached property.
        /// </summary>
        public static readonly DependencyProperty AlignHorizontalCenterWithPanelProperty = RegisterPanelAnchor("AlignHorizontalCenterWithPanel");

        /// <summary>
        /// Identifies the AlignVerticalCenterWithPanel attached property.
        /// </summary>
        public static readonly DependencyProperty AlignVerticalCenterWithPanelProperty = RegisterPanelAnchor("AlignVerticalCenterWithPanel");

        /// <summary>
        /// Identifies the AlignLeftWith attached property.
        /// </summary>
        public static readonly DependencyProperty AlignLeftWithProperty = RegisterSiblingAnchor("AlignLeftWith");

        /// <summary>
        /// Identifies the AlignRightWith attached property.
        /// </summary>
        public static readonly DependencyProperty AlignRightWithProperty = RegisterSiblingAnchor("AlignRightWith");

        /// <summary>
        /// Identifies the AlignTopWith attached property.
        /// </summary>
        public static readonly DependencyProperty AlignTopWithProperty = RegisterSiblingAnchor("AlignTopWith");

        /// <summary>
        /// Identifies the AlignBottomWith attached property.
        /// </summary>
        public static readonly DependencyProperty AlignBottomWithProperty = RegisterSiblingAnchor("AlignBottomWith");

        /// <summary>
        /// Identifies the AlignHorizontalCenterWith attached property.
        /// </summary>
        public static readonly DependencyProperty AlignHorizontalCenterWithProperty = RegisterSiblingAnchor("AlignHorizontalCenterWith");

        /// <summary>
        /// Identifies the AlignVerticalCenterWith attached property.
        /// </summary>
        public static readonly DependencyProperty AlignVerticalCenterWithProperty = RegisterSiblingAnchor("AlignVerticalCenterWith");

        /// <summary>
        /// Identifies the LeftOf attached property.
        /// </summary>
        public static readonly DependencyProperty LeftOfProperty = RegisterSiblingAnchor("LeftOf");

        /// <summary>
        /// Identifies the RightOf attached property.
        /// </summary>
        public static readonly DependencyProperty RightOfProperty = RegisterSiblingAnchor("RightOf");

        /// <summary>
        /// Identifies the Above attached property.
        /// </summary>
        public static readonly DependencyProperty AboveProperty = RegisterSiblingAnchor("Above");

        /// <summary>
        /// Identifies the Below attached property.
        /// </summary>
        public static readonly DependencyProperty BelowProperty = RegisterSiblingAnchor("Below");

        private static readonly Axis HorizontalAxis = new(
            AlignLeftWithPanelProperty, AlignRightWithPanelProperty, AlignHorizontalCenterWithPanelProperty,
            AlignLeftWithProperty, AlignRightWithProperty, AlignHorizontalCenterWithProperty, RightOfProperty, LeftOfProperty);

        private static readonly Axis VerticalAxis = new(
            AlignTopWithPanelProperty, AlignBottomWithPanelProperty, AlignVerticalCenterWithPanelProperty,
            AlignTopWithProperty, AlignBottomWithProperty, AlignVerticalCenterWithProperty, BelowProperty, AboveProperty);

        /// <summary>
        /// Gets whether this constraint applies. Aligns the leading edge of the child with the panel’s leading edge.
        /// </summary>
        /// <param name="element">The constrained child.</param>
        /// <returns>Whether the constraint is enabled.</returns>
        public static bool GetAlignLeftWithPanel(UIElement element)
        {
            return (bool)element.GetValue(AlignLeftWithPanelProperty);
        }

        /// <summary>
        /// Enables or disables this constraint. Aligns the leading edge of the child with the panel’s leading edge.
        /// </summary>
        /// <param name="element">The constrained child.</param>
        /// <param name="value">Whether the constraint is enabled.</param>
        public static void SetAlignLeftWithPanel(UIElement element, bool value)
        {
            element.SetValue(AlignLeftWithPanelProperty, value);
        }

        /// <summary>
        /// Gets whether this constraint applies. Aligns the trailing edge of the child with the panel’s trailing edge.
        /// </summary>
        /// <param name="element">The constrained child.</param>
        /// <returns>Whether the constraint is enabled.</returns>
        public static bool GetAlignRightWithPanel(UIElement element)
        {
            return (bool)element.GetValue(AlignRightWithPanelProperty);
        }

        /// <summary>
        /// Enables or disables this constraint. Aligns the trailing edge of the child with the panel’s trailing edge.
        /// </summary>
        /// <param name="element">The constrained child.</param>
        /// <param name="value">Whether the constraint is enabled.</param>
        public static void SetAlignRightWithPanel(UIElement element, bool value)
        {
            element.SetValue(AlignRightWithPanelProperty, value);
        }

        /// <summary>
        /// Gets whether this constraint applies. Aligns the top of the child with the top of the panel.
        /// </summary>
        /// <param name="element">The constrained child.</param>
        /// <returns>Whether the constraint is enabled.</returns>
        public static bool GetAlignTopWithPanel(UIElement element)
        {
            return (bool)element.GetValue(AlignTopWithPanelProperty);
        }

        /// <summary>
        /// Enables or disables this constraint. Aligns the top of the child with the top of the panel.
        /// </summary>
        /// <param name="element">The constrained child.</param>
        /// <param name="value">Whether the constraint is enabled.</param>
        public static void SetAlignTopWithPanel(UIElement element, bool value)
        {
            element.SetValue(AlignTopWithPanelProperty, value);
        }

        /// <summary>
        /// Gets whether this constraint applies. Aligns the bottom of the child with the bottom of the panel.
        /// </summary>
        /// <param name="element">The constrained child.</param>
        /// <returns>Whether the constraint is enabled.</returns>
        public static bool GetAlignBottomWithPanel(UIElement element)
        {
            return (bool)element.GetValue(AlignBottomWithPanelProperty);
        }

        /// <summary>
        /// Enables or disables this constraint. Aligns the bottom of the child with the bottom of the panel.
        /// </summary>
        /// <param name="element">The constrained child.</param>
        /// <param name="value">Whether the constraint is enabled.</param>
        public static void SetAlignBottomWithPanel(UIElement element, bool value)
        {
            element.SetValue(AlignBottomWithPanelProperty, value);
        }

        /// <summary>
        /// Gets whether this constraint applies. Centers the child horizontally in the panel.
        /// </summary>
        /// <param name="element">The constrained child.</param>
        /// <returns>Whether the constraint is enabled.</returns>
        public static bool GetAlignHorizontalCenterWithPanel(UIElement element)
        {
            return (bool)element.GetValue(AlignHorizontalCenterWithPanelProperty);
        }

        /// <summary>
        /// Enables or disables this constraint. Centers the child horizontally in the panel.
        /// </summary>
        /// <param name="element">The constrained child.</param>
        /// <param name="value">Whether the constraint is enabled.</param>
        public static void SetAlignHorizontalCenterWithPanel(UIElement element, bool value)
        {
            element.SetValue(AlignHorizontalCenterWithPanelProperty, value);
        }

        /// <summary>
        /// Gets whether this constraint applies. Centers the child vertically in the panel.
        /// </summary>
        /// <param name="element">The constrained child.</param>
        /// <returns>Whether the constraint is enabled.</returns>
        public static bool GetAlignVerticalCenterWithPanel(UIElement element)
        {
            return (bool)element.GetValue(AlignVerticalCenterWithPanelProperty);
        }

        /// <summary>
        /// Enables or disables this constraint. Centers the child vertically in the panel.
        /// </summary>
        /// <param name="element">The constrained child.</param>
        /// <param name="value">Whether the constraint is enabled.</param>
        public static void SetAlignVerticalCenterWithPanel(UIElement element, bool value)
        {
            element.SetValue(AlignVerticalCenterWithPanelProperty, value);
        }

        /// <summary>
        /// Gets the sibling whose leading edge aligns with the child’s leading edge.
        /// </summary>
        /// <param name="element">The constrained child.</param>
        /// <returns>The sibling, or null when there is no target.</returns>
        public static UIElement? GetAlignLeftWith(UIElement element)
        {
            return (UIElement?)element.GetValue(AlignLeftWithProperty);
        }

        /// <summary>
        /// Sets the sibling whose leading edge aligns with the child’s leading edge.
        /// </summary>
        /// <param name="element">The constrained child.</param>
        /// <param name="value">A sibling in the same panel, or null to clear the constraint.</param>
        public static void SetAlignLeftWith(UIElement element, UIElement? value)
        {
            element.SetValue(AlignLeftWithProperty, value);
        }

        /// <summary>
        /// Gets the sibling whose trailing edge aligns with the child’s trailing edge.
        /// </summary>
        /// <param name="element">The constrained child.</param>
        /// <returns>The sibling, or null when there is no target.</returns>
        public static UIElement? GetAlignRightWith(UIElement element)
        {
            return (UIElement?)element.GetValue(AlignRightWithProperty);
        }

        /// <summary>
        /// Sets the sibling whose trailing edge aligns with the child’s trailing edge.
        /// </summary>
        /// <param name="element">The constrained child.</param>
        /// <param name="value">A sibling in the same panel, or null to clear the constraint.</param>
        public static void SetAlignRightWith(UIElement element, UIElement? value)
        {
            element.SetValue(AlignRightWithProperty, value);
        }

        /// <summary>
        /// Gets the sibling whose top aligns with the top of the child.
        /// </summary>
        /// <param name="element">The constrained child.</param>
        /// <returns>The sibling, or null when there is no target.</returns>
        public static UIElement? GetAlignTopWith(UIElement element)
        {
            return (UIElement?)element.GetValue(AlignTopWithProperty);
        }

        /// <summary>
        /// Sets the sibling whose top aligns with the top of the child.
        /// </summary>
        /// <param name="element">The constrained child.</param>
        /// <param name="value">A sibling in the same panel, or null to clear the constraint.</param>
        public static void SetAlignTopWith(UIElement element, UIElement? value)
        {
            element.SetValue(AlignTopWithProperty, value);
        }

        /// <summary>
        /// Gets the sibling whose bottom aligns with the bottom of the child.
        /// </summary>
        /// <param name="element">The constrained child.</param>
        /// <returns>The sibling, or null when there is no target.</returns>
        public static UIElement? GetAlignBottomWith(UIElement element)
        {
            return (UIElement?)element.GetValue(AlignBottomWithProperty);
        }

        /// <summary>
        /// Sets the sibling whose bottom aligns with the bottom of the child.
        /// </summary>
        /// <param name="element">The constrained child.</param>
        /// <param name="value">A sibling in the same panel, or null to clear the constraint.</param>
        public static void SetAlignBottomWith(UIElement element, UIElement? value)
        {
            element.SetValue(AlignBottomWithProperty, value);
        }

        /// <summary>
        /// Gets the sibling whose horizontal center aligns with the child’s horizontal center.
        /// </summary>
        /// <param name="element">The constrained child.</param>
        /// <returns>The sibling, or null when there is no target.</returns>
        public static UIElement? GetAlignHorizontalCenterWith(UIElement element)
        {
            return (UIElement?)element.GetValue(AlignHorizontalCenterWithProperty);
        }

        /// <summary>
        /// Sets the sibling whose horizontal center aligns with the child’s horizontal center.
        /// </summary>
        /// <param name="element">The constrained child.</param>
        /// <param name="value">A sibling in the same panel, or null to clear the constraint.</param>
        public static void SetAlignHorizontalCenterWith(UIElement element, UIElement? value)
        {
            element.SetValue(AlignHorizontalCenterWithProperty, value);
        }

        /// <summary>
        /// Gets the sibling whose vertical center aligns with the child’s vertical center.
        /// </summary>
        /// <param name="element">The constrained child.</param>
        /// <returns>The sibling, or null when there is no target.</returns>
        public static UIElement? GetAlignVerticalCenterWith(UIElement element)
        {
            return (UIElement?)element.GetValue(AlignVerticalCenterWithProperty);
        }

        /// <summary>
        /// Sets the sibling whose vertical center aligns with the child’s vertical center.
        /// </summary>
        /// <param name="element">The constrained child.</param>
        /// <param name="value">A sibling in the same panel, or null to clear the constraint.</param>
        public static void SetAlignVerticalCenterWith(UIElement element, UIElement? value)
        {
            element.SetValue(AlignVerticalCenterWithProperty, value);
        }

        /// <summary>
        /// Gets the sibling on the trailing side of the child.
        /// </summary>
        /// <param name="element">The constrained child.</param>
        /// <returns>The sibling, or null when there is no target.</returns>
        public static UIElement? GetLeftOf(UIElement element)
        {
            return (UIElement?)element.GetValue(LeftOfProperty);
        }

        /// <summary>
        /// Sets the sibling on the trailing side of the child.
        /// </summary>
        /// <param name="element">The constrained child.</param>
        /// <param name="value">A sibling in the same panel, or null to clear the constraint.</param>
        public static void SetLeftOf(UIElement element, UIElement? value)
        {
            element.SetValue(LeftOfProperty, value);
        }

        /// <summary>
        /// Gets the sibling on the leading side of the child.
        /// </summary>
        /// <param name="element">The constrained child.</param>
        /// <returns>The sibling, or null when there is no target.</returns>
        public static UIElement? GetRightOf(UIElement element)
        {
            return (UIElement?)element.GetValue(RightOfProperty);
        }

        /// <summary>
        /// Sets the sibling on the leading side of the child.
        /// </summary>
        /// <param name="element">The constrained child.</param>
        /// <param name="value">A sibling in the same panel, or null to clear the constraint.</param>
        public static void SetRightOf(UIElement element, UIElement? value)
        {
            element.SetValue(RightOfProperty, value);
        }

        /// <summary>
        /// Gets the sibling below the child.
        /// </summary>
        /// <param name="element">The constrained child.</param>
        /// <returns>The sibling, or null when there is no target.</returns>
        public static UIElement? GetAbove(UIElement element)
        {
            return (UIElement?)element.GetValue(AboveProperty);
        }

        /// <summary>
        /// Sets the sibling below the child.
        /// </summary>
        /// <param name="element">The constrained child.</param>
        /// <param name="value">A sibling in the same panel, or null to clear the constraint.</param>
        public static void SetAbove(UIElement element, UIElement? value)
        {
            element.SetValue(AboveProperty, value);
        }

        /// <summary>
        /// Gets the sibling above the child.
        /// </summary>
        /// <param name="element">The constrained child.</param>
        /// <returns>The sibling, or null when there is no target.</returns>
        public static UIElement? GetBelow(UIElement element)
        {
            return (UIElement?)element.GetValue(BelowProperty);
        }

        /// <summary>
        /// Sets the sibling above the child.
        /// </summary>
        /// <param name="element">The constrained child.</param>
        /// <param name="value">A sibling in the same panel, or null to clear the constraint.</param>
        public static void SetBelow(UIElement element, UIElement? value)
        {
            element.SetValue(BelowProperty, value);
        }

        /// <inheritdoc />
        protected override Size MeasureOverride(Size availableSize)
        {
            foreach (UIElement child in InternalChildren)
            {
                child.Measure(availableSize);
            }

            double width = availableSize.Width;
            double height = availableSize.Height;
            bool unboundedWidth = double.IsPositiveInfinity(width);
            bool unboundedHeight = double.IsPositiveInfinity(height);

            // A narrower measure can change a child's height and the available space for its
            // dependents. Allow one pass per child so each constraint in a chain can update.
            // Keep the pass count finite when opposite axes depend on each other's desired size.
            int count = InternalChildren.Count;
            for (int pass = 0; pass < count; pass++)
            {
                AxisNode[] horizontal = ResolveAxis(HorizontalAxis, unboundedWidth ? 0.0 : width,
                    horizontal: true, intrinsic: unboundedWidth);
                AxisNode[] vertical = ResolveAxis(VerticalAxis, unboundedHeight ? 0.0 : height,
                    horizontal: false, intrinsic: unboundedHeight);
                bool desiredSizeChanged = false;
                for (int index = 0; index < count; index++)
                {
                    UIElement child = InternalChildren[index];
                    Size previous = child.DesiredSize;
                    child.Measure(new Size(GetMeasureLength(horizontal[index], width),
                        GetMeasureLength(vertical[index], height)));
                    desiredSizeChanged |= child.DesiredSize != previous;
                }

                if (!desiredSizeChanged)
                {
                    break;
                }
            }

            return new Size(
                GetDesiredExtent(HorizontalAxis, horizontal: true),
                GetDesiredExtent(VerticalAxis, horizontal: false));
        }

        /// <inheritdoc />
        protected override Size ArrangeOverride(Size finalSize)
        {
            AxisNode[] horizontal = ResolveAxis(HorizontalAxis, finalSize.Width, horizontal: true);
            AxisNode[] vertical = ResolveAxis(VerticalAxis, finalSize.Height, horizontal: false);
            for (int index = 0; index < InternalChildren.Count; index++)
            {
                InternalChildren[index].Arrange(new Rect(horizontal[index].Position, vertical[index].Position,
                    horizontal[index].Length, vertical[index].Length));
            }

            return finalSize;
        }

        private static double GetMeasureLength(AxisNode node, double extent)
        {
            if (double.IsPositiveInfinity(extent))
            {
                // Let the natural size grow after reflow, unless sibling anchors
                // leave a fixed span even as the containing panel grows.
                return node switch
                {
                    { HasBothEdges: true, LengthFactor: <= 0.0 } => Math.Max(0.0, node.Length),
                    { Start.IsSet: true, PositionFactor: >= 1.0 } => Math.Max(0.0, -node.Position),
                    { End.IsSet: true } when node.PositionFactor + node.LengthFactor <= 0.0 =>
                        Math.Max(0.0, node.Position + node.Length),
                    _ => extent,
                };
            }

            double length = extent;
            if (node.HasBothEdges)
            {
                length = node.Length;
            }
            else if (node.Start.IsSet)
            {
                length = extent - node.Position;
            }
            else if (node.End.IsSet)
            {
                length = node.Position + node.Length;
            }

            return Math.Max(0.0, Math.Min(extent, length));
        }

        private AxisNode[] ResolveAxis(Axis axis, double extent, bool horizontal, bool intrinsic = false)
        {
            int count = InternalChildren.Count;
            AxisNode[] nodes = new AxisNode[count];
            Dictionary<UIElement, int> childIndices = new(count);
            for (int index = 0; index < count; index++)
            {
                UIElement child = InternalChildren[index];
                childIndices.Add(child, index);
                nodes[index] = CreateNode(axis, child, index, horizontal);
            }

            Queue<int> ready = new(count);
            for (int index = 0; index < count; index++)
            {
                AxisNode node = nodes[index];
                node.ResolveLinks(childIndices);
                AddDependency(nodes, index, node.Start);
                AddDependency(nodes, index, node.End);
                AddDependency(nodes, index, node.Center);
                if (node.Pending is 0)
                {
                    ready.Enqueue(index);
                }
            }

            int resolved = 0;
            while (ready.Count > 0)
            {
                int index = ready.Dequeue();
                AxisNode node = nodes[index];
                SolveNode(nodes, node, extent, intrinsic);
                resolved++;
                if (node.Dependents is not null)
                {
                    foreach (int dependent in node.Dependents)
                    {
                        if (--nodes[dependent].Pending is 0)
                        {
                            ready.Enqueue(dependent);
                        }
                    }
                }
            }

            if (resolved != count)
            {
                throw new InvalidOperationException(horizontal
                    ? $"RelativePanel contains a cycle in its {nameof(horizontal)} sibling constraints."
                    : "RelativePanel contains a cycle in its vertical sibling constraints.");
            }

            MoveUnanchoredGroupsToOrigin(nodes);
            return nodes;
        }

        private static AxisNode CreateNode(Axis axis, UIElement child, int index, bool horizontal)
        {
            bool collapsed = child.Visibility is Visibility.Collapsed;
            double desiredLength = collapsed ? 0.0 : horizontal ? child.DesiredSize.Width : child.DesiredSize.Height;
            UIElement? alignStart = ReadSibling(child, axis.AlignStart);
            UIElement? alignEnd = ReadSibling(child, axis.AlignEnd);
            UIElement? alignCenter = ReadSibling(child, axis.AlignCenter);
            UIElement? after = ReadSibling(child, axis.After);
            UIElement? before = ReadSibling(child, axis.Before);
            Link start = (bool)child.GetValue(axis.PanelStart)
                ? new Link(Anchor.PanelStart)
                : alignStart is not null ? new Link(Anchor.SiblingStart, alignStart) : new Link(Anchor.SiblingEnd, after);
            Link end = (bool)child.GetValue(axis.PanelEnd)
                ? new Link(Anchor.PanelEnd)
                : alignEnd is not null ? new Link(Anchor.SiblingEnd, alignEnd) : new Link(Anchor.SiblingStart, before);
            Link center = default;
            if (!start.IsSet && !end.IsSet)
            {
                center = (bool)child.GetValue(axis.PanelCenter) ? new Link(Anchor.PanelCenter) : new Link(Anchor.SiblingCenter, alignCenter);
            }

            return new AxisNode(index, desiredLength, collapsed, start, end, center);
        }

        private static UIElement? ReadSibling(UIElement child, DependencyProperty property)
        {
            return (UIElement?)child.GetValue(property);
        }

        private static void AddDependency(AxisNode[] nodes, int index, Link link)
        {
            if (link.TargetIndex < 0)
            {
                return;
            }

            nodes[index].Pending++;
            (nodes[link.TargetIndex].Dependents ??= []).Add(index);
            int root = Root(nodes, index);
            int targetRoot = Root(nodes, link.TargetIndex);
            if (root != targetRoot)
            {
                nodes[root].Group = targetRoot;
            }
        }

        private static void SolveNode(AxisNode[] nodes, AxisNode node, double extent, bool intrinsic)
        {
            double? start = Coordinate(nodes, node.Start, extent);
            double? end = Coordinate(nodes, node.End, extent);
            double? center = Coordinate(nodes, node.Center, extent);
            node.Position = start ?? (end - node.DesiredLength) ?? (center - (node.DesiredLength / 2.0)) ?? 0.0;
            double length = (end - start) ?? node.DesiredLength;
            node.Length = intrinsic ? length : Math.Max(0.0, length);
            if (node.Collapsed)
            {
                node.Length = 0.0;
            }

            if (!intrinsic)
            {
                return;
            }

            // An edge is an offset plus a fraction of the same panel extent. Keep opposing
            // edges signed until intrinsic sizing solves for that extent.
            double startFactor = ExtentFactor(nodes, node.Start);
            double endFactor = ExtentFactor(nodes, node.End);
            node.PositionFactor = node.Start.IsSet ? startFactor
                : node.End.IsSet ? endFactor : ExtentFactor(nodes, node.Center);
            node.LengthFactor = node.HasBothEdges && !node.Collapsed ? endFactor - startFactor : 0.0;
        }

        private static double? Coordinate(AxisNode[] nodes, Link link, double extent)
        {
            return link.Kind switch
            {
                Anchor.None => null,
                Anchor.PanelStart => 0.0,
                Anchor.PanelEnd => extent,
                Anchor.PanelCenter => extent / 2.0,
                Anchor.SiblingStart => nodes[link.TargetIndex].Position,
                Anchor.SiblingEnd => nodes[link.TargetIndex].Position + nodes[link.TargetIndex].Length,
                Anchor.SiblingCenter => nodes[link.TargetIndex].Position + (nodes[link.TargetIndex].Length / 2.0),
                _ => null,
            };
        }

        private static double ExtentFactor(AxisNode[] nodes, Link link)
        {
            return link.Kind switch
            {
                Anchor.None or Anchor.PanelStart => 0.0,
                Anchor.PanelEnd => 1.0,
                Anchor.PanelCenter => 0.5,
                Anchor.SiblingStart => nodes[link.TargetIndex].PositionFactor,
                Anchor.SiblingEnd => nodes[link.TargetIndex].PositionFactor + nodes[link.TargetIndex].LengthFactor,
                Anchor.SiblingCenter => nodes[link.TargetIndex].PositionFactor + (nodes[link.TargetIndex].LengthFactor / 2.0),
                _ => 0.0,
            };
        }

        private static void MoveUnanchoredGroupsToOrigin(AxisNode[] nodes)
        {
            double[] minimum = new double[nodes.Length];
            bool[] pinned = new bool[nodes.Length];
            for (int index = 0; index < nodes.Length; index++)
            {
                AxisNode node = nodes[index];
                int group = Root(nodes, index);
                minimum[group] = Math.Min(minimum[group], node.Position);
                pinned[group] |= node.Start.IsPanel || node.End.IsPanel || node.Center.IsPanel;
            }

            for (int index = 0; index < nodes.Length; index++)
            {
                int group = Root(nodes, index);
                if (!pinned[group])
                {
                    nodes[index].Position -= minimum[group];
                }
            }
        }

        private static int Root(AxisNode[] nodes, int index)
        {
            while (nodes[index].Group != index)
            {
                nodes[index].Group = nodes[nodes[index].Group].Group;
                index = nodes[index].Group;
            }

            return index;
        }

        private double GetDesiredExtent(Axis axis, bool horizontal)
        {
            double extent = 0.0;
            foreach (AxisNode node in ResolveAxis(axis, extent: 0.0, horizontal: horizontal, intrinsic: true))
            {
                extent = Math.Max(extent, node.DesiredLength);
                extent = Math.Max(extent, MinimumExtent(-node.Position, node.PositionFactor));
                extent = Math.Max(extent, MinimumExtent(node.Position + node.Length,
                    1.0 - node.PositionFactor - node.LengthFactor));
                extent = Math.Max(extent, MinimumExtent(node.DesiredLength - node.Length, node.LengthFactor));
            }

            return extent;
        }

        private static double MinimumExtent(double deficit, double factor)
        {
            // Growing a panel cannot resolve a relationship whose deficit grows with it.
            // The finite arrange pass retains the existing zero-length slot in that case.
            return deficit > 0.0 && factor > 0.0 ? Math.Min(double.MaxValue, deficit / factor) : 0.0;
        }

        private static DependencyProperty RegisterPanelAnchor(string name)
        {
            return DependencyProperty.RegisterAttached(name, typeof(bool), typeof(RelativePanel), new FrameworkPropertyMetadata(defaultValue: false, LayoutFlags));
        }

        private static DependencyProperty RegisterSiblingAnchor(string name)
        {
            return DependencyProperty.RegisterAttached(name, typeof(UIElement), typeof(RelativePanel), new FrameworkPropertyMetadata(defaultValue: null, LayoutFlags));
        }

        private enum Anchor
        {
            None = 0,
            PanelStart = 1,
            PanelEnd = 2,
            PanelCenter = 3,
            SiblingStart = 4,
            SiblingEnd = 5,
            SiblingCenter = 6,
        }

        [StructLayout(LayoutKind.Auto)]
        private readonly struct Axis(DependencyProperty panelStart, DependencyProperty panelEnd, DependencyProperty panelCenter,
            DependencyProperty alignStart, DependencyProperty alignEnd, DependencyProperty alignCenter,
            DependencyProperty after, DependencyProperty before)
        {
            internal DependencyProperty PanelStart { get; } = panelStart;
            internal DependencyProperty PanelEnd { get; } = panelEnd;
            internal DependencyProperty PanelCenter { get; } = panelCenter;
            internal DependencyProperty AlignStart { get; } = alignStart;
            internal DependencyProperty AlignEnd { get; } = alignEnd;
            internal DependencyProperty AlignCenter { get; } = alignCenter;
            internal DependencyProperty After { get; } = after;
            internal DependencyProperty Before { get; } = before;
        }

        [StructLayout(LayoutKind.Auto)]
        private readonly struct Link(Anchor kind, UIElement? target = null, int targetIndex = -1)
        {
            internal Anchor Kind { get; } = target is null && kind is Anchor.SiblingStart or Anchor.SiblingEnd or Anchor.SiblingCenter
                ? Anchor.None
                : kind;
            internal UIElement? Target { get; } = target;
            internal int TargetIndex { get; } = targetIndex;
            internal bool IsSet => Kind is not Anchor.None;
            internal bool IsPanel => Kind is Anchor.PanelStart or Anchor.PanelEnd or Anchor.PanelCenter;

            internal Link Resolve(Dictionary<UIElement, int> childIndices)
            {
                if (Target is null)
                {
                    return new Link(Kind);
                }

                int index = childIndices.TryGetValue(Target, out int childIndex)
                    ? childIndex
                    : throw new InvalidOperationException("A RelativePanel sibling target must be a child of the same panel.");
                return new Link(Kind, Target, index);
            }
        }

        private sealed class AxisNode(int index, double desiredLength, bool collapsed, Link start, Link end, Link center)
        {
            internal Link Start { get; private set; } = start;
            internal Link End { get; private set; } = end;
            internal Link Center { get; private set; } = center;
            internal List<int>? Dependents { get; set; }
            internal int Group { get; set; } = index;
            internal int Pending { get; set; }
            internal double DesiredLength { get; } = desiredLength;
            internal bool Collapsed { get; } = collapsed;
            internal bool HasBothEdges => Start.IsSet && End.IsSet;
            internal double Position { get; set; }
            internal double Length { get; set; }
            internal double PositionFactor { get; set; }
            internal double LengthFactor { get; set; }

            internal void ResolveLinks(Dictionary<UIElement, int> childIndices)
            {
                Start = Start.Resolve(childIndices);
                End = End.Resolve(childIndices);
                Center = Center.Resolve(childIndices);
            }
        }
    }
}
