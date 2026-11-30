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

using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Fluence.Wpf.Helpers
{
    internal static class InputAncestry
    {
        internal static T? FindNonInteractiveAncestor<T>(object source, DependencyObject boundary) where T : DependencyObject
        {
            for (DependencyObject? current = source as DependencyObject;
                current is not null && !ReferenceEquals(current, boundary);
                current = GetParent(current))
            {
                if (current is T target)
                {
                    return target;
                }

                if (IsInteractive(current))
                {
                    break;
                }
            }

            return null;
        }

        internal static bool IsOrdinaryDescendant(object source, DependencyObject owner)
        {
            for (DependencyObject? current = source as DependencyObject; current is not null; current = GetParent(current))
            {
                if (ReferenceEquals(current, owner))
                {
                    return true;
                }

                if (IsInteractive(current))
                {
                    break;
                }
            }

            return false;
        }

        internal static bool ReachedDragThreshold(Point origin, Point current)
        {
            return System.Math.Abs(origin.X - current.X) >= SystemParameters.MinimumHorizontalDragDistance ||
                System.Math.Abs(origin.Y - current.Y) >= SystemParameters.MinimumVerticalDragDistance;
        }

        private static bool IsInteractive(DependencyObject current)
        {
            return current is IInputElement { Focusable: true } or ICommandSource or TextBoxBase or ScrollBar or Thumb;
        }

        private static DependencyObject? GetParent(DependencyObject value)
        {
            return value switch
            {
                Visual or Visual3D => VisualTreeHelper.GetParent(value) ?? LogicalTreeHelper.GetParent(value),
                FrameworkContentElement content => content.Parent ?? ContentOperations.GetParent(content),
                ContentElement content => ContentOperations.GetParent(content),
                _ => LogicalTreeHelper.GetParent(value),
            };
        }
    }
}
