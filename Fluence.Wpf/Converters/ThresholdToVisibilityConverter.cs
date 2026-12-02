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
    /// Converts a finite number to a visibility by comparing it with an inclusive threshold.
    /// </summary>
    public sealed class ThresholdToVisibilityConverter : IValueConverter
    {
        /// <summary>
        /// Gets or sets the threshold. A numeric converter parameter overrides this value.
        /// </summary>
        public double Threshold { get; set; }

        /// <summary>
        /// Gets or sets whether values strictly below the threshold are visible instead.
        /// </summary>
        public bool Invert { get; set; }

        /// <inheritdoc />
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (ReferenceEquals(value, Binding.DoNothing))
            {
                return Binding.DoNothing;
            }

            if (!TryReadNumber(value, culture, out double number) ||
                !TryReadNumber(parameter ?? Threshold, culture, out double threshold))
            {
                return DependencyProperty.UnsetValue;
            }

            bool aboveThreshold = number >= threshold;
            return aboveThreshold != Invert ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <inheritdoc />
        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }

        private static bool TryReadNumber(object? value, CultureInfo culture, out double result)
        {
            switch (value)
            {
                case sbyte or byte or short or ushort or int or uint or long or ulong or float or double or decimal:
                    {
                        result = System.Convert.ToDouble(value, culture);
                        break;
                    }

                case string text when double.TryParse(text, NumberStyles.Float, culture, out result):
                    break;
                default:
                    {
                        result = 0;
                        return false;
                    }
            }

            return !double.IsNaN(result) && !double.IsInfinity(result);
        }
    }
}
