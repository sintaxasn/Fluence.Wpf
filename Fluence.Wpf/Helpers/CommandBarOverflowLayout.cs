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
using System.Linq;
using Fluence.Wpf.Controls;

namespace Fluence.Wpf.Helpers
{
    internal static class CommandBarOverflowLayout
    {
        internal const double CommandWidth = 40;
        internal const double SeparatorWidth = 9;

        internal static (List<CommandBarItem> Primary, List<CommandBarItem> Overflow) Partition(
            IReadOnlyList<CommandBarItem> primary,
            IReadOnlyList<CommandBarItem> secondary,
            double width)
        {
            List<CommandBarItem> visible = NormalizeSeparators(primary);
            List<CommandBarItem> overflow = NormalizeSeparators(secondary);
            double initialBudget = overflow.Count is 0 ? width : Math.Max(0, width - CommandWidth);
            if (GetWidth(visible) <= initialBudget)
            {
                return (visible, overflow);
            }

            double primaryBudget = Math.Max(0, width - CommandWidth);
            HashSet<int> moved = [];
            // Move less important items first. Equal priorities leave from the trailing edge.
            IEnumerable<int> moveOrder = Enumerable.Range(0, primary.Count)
                .Where(index => !primary[index].IsSeparator)
                .OrderBy(index => primary[index].OverflowPriority)
                .ThenByDescending(static index => index);
            foreach (int index in moveOrder)
            {
                _ = moved.Add(index);
                visible = NormalizeSeparators(primary.Where((_, position) => !moved.Contains(position)));
                if (GetWidth(visible) <= primaryBudget)
                {
                    break;
                }
            }

            IEnumerable<CommandBarItem> movedItems = primary.Where((item, index) => item.IsSeparator || moved.Contains(index));
            overflow = [.. NormalizeSeparators(movedItems), .. overflow];
            return (visible, overflow);
        }

        private static List<CommandBarItem> NormalizeSeparators(IEnumerable<CommandBarItem> items)
        {
            List<CommandBarItem> normalized = [];
            CommandBarItem? pendingSeparator = null;
            foreach (CommandBarItem item in items)
            {
                if (item.IsSeparator)
                {
                    if (normalized.Count > 0)
                    {
                        pendingSeparator ??= item;
                    }

                    continue;
                }

                if (pendingSeparator is not null)
                {
                    normalized.Add(pendingSeparator);
                    pendingSeparator = null;
                }

                normalized.Add(item);
            }

            return normalized;
        }

        private static double GetWidth(IEnumerable<CommandBarItem> items)
        {
            return items.Sum(static item => item.IsSeparator ? SeparatorWidth : CommandWidth);
        }
    }
}
