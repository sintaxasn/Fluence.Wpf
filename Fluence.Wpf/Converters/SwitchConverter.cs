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
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Markup;
using Fluence.Wpf.Controls;

namespace Fluence.Wpf.Converters
{
    /// <summary>
    /// Converts a value to the content of its first equal case.
    /// </summary>
    [ContentProperty(nameof(Cases))]
    public sealed class SwitchConverter : IValueConverter
    {
        /// <summary>
        /// Gets the cases in evaluation order.
        /// </summary>
        public IList<SwitchCase> Cases { get; } = [];

        /// <summary>
        /// Gets or sets the result returned when no case matches.
        /// </summary>
        public object? DefaultValue { get; set; }

        /// <summary>
        /// Returns the matched data value or the default value.
        /// Element content uses the fallback value to avoid sharing one element across binding targets.
        /// </summary>
        /// <param name="value">The value to match.</param>
        /// <param name="targetType">The binding target type.</param>
        /// <param name="parameter">The unused binding parameter.</param>
        /// <param name="culture">The unused binding culture. Matches use object equality.</param>
        /// <returns>The matched data, the default data, or <see cref="DependencyProperty.UnsetValue"/> if the default is an element.</returns>
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (!ReferenceEquals(value, DependencyProperty.UnsetValue) && !ReferenceEquals(value, Binding.DoNothing))
            {
                foreach (SwitchCase entry in Cases)
                {
                    if (Equals(value, entry.Value))
                    {
                        if (entry.Content is not (UIElement or ContentElement))
                        {
                            return entry.Content;
                        }

                        break;
                    }
                }
            }

            return DefaultValue is UIElement or ContentElement ? DependencyProperty.UnsetValue : DefaultValue;
        }

        /// <summary>
        /// Leaves the source untouched because multiple cases may have the same content.
        /// </summary>
        /// <param name="value">The binding target value.</param>
        /// <param name="targetType">The binding source type.</param>
        /// <param name="parameter">The unused binding parameter.</param>
        /// <param name="culture">The unused binding culture.</param>
        /// <returns><see cref="Binding.DoNothing"/>.</returns>
        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }
}
