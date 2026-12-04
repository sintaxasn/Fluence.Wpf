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
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace Fluence.Wpf.Converters
{
    /// <summary>
    /// Converts a Boolean to a visible, hidden, or collapsed state.
    /// </summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0104", Justification = "The published XAML converter name is part of the Fluence namespace contract.")]
    public sealed class BooleanToVisibilityConverter : IValueConverter
    {
        /// <summary>
        /// Gets or sets whether to reverse the Boolean before conversion.
        /// </summary>
        public bool Invert { get; set; }

        /// <summary>
        /// Gets or sets the nonvisible state, which must be Hidden or Collapsed.
        /// </summary>
        public Visibility FalseVisibility { get; set; } = Visibility.Collapsed;

        /// <inheritdoc />
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (ReferenceEquals(value, Binding.DoNothing))
            {
                return Binding.DoNothing;
            }

            bool configured = parameter is null && FalseVisibility is Visibility.Hidden or Visibility.Collapsed;
            return value switch
            {
                bool flag when configured && flag != Invert => Visibility.Visible,
                bool when configured => FalseVisibility,
                _ => DependencyProperty.UnsetValue,
            };
        }

        /// <inheritdoc />
        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            bool configured = parameter is null && FalseVisibility is Visibility.Hidden or Visibility.Collapsed;
            return value switch
            {
                Visibility.Visible when configured => !Invert,
                Visibility other when configured && other == FalseVisibility => Invert,
                _ => Binding.DoNothing,
            };
        }
    }
}
