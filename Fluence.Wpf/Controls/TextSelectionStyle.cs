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
 * ARISING IN ANY WAY OUT OF THE USE OF THIS SOFTWARE, EVEN IF ADVISED OF THE
 * POSSIBILITY OF SUCH DAMAGE.
 */

using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using Fluence.Wpf.Helpers;

namespace Fluence.Wpf.Controls
{
    internal sealed class TextSelectionStyle : Style
    {
#if NETFRAMEWORK
        private static readonly DependencyProperty? ForegroundProperty =
            typeof(TextBoxBase).GetField("SelectionTextBrushProperty")?.GetValue(null) as DependencyProperty;
#else
        private static readonly DependencyProperty? ForegroundProperty = TextBoxBase.SelectionTextBrushProperty;
#endif

        public TextSelectionStyle()
        {
            // WPF uses this brush only in its non-adorner selection renderer. Apps can
            // continue to set the native property on their controls or in a derived style.
            if (ForegroundProperty is { } property)
            {
                Setters.Add(new Setter(property, new Binding(nameof(TextBoxBase.SelectionBrush))
                {
                    RelativeSource = RelativeSource.Self,
                    Converter = new SelectionForegroundConverter(),
                }));
            }
        }

        private sealed class SelectionForegroundConverter : IValueConverter
        {
            public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            {
                if (value is SolidColorBrush { Color.A: byte.MaxValue } fill)
                {
                    Color color = fill.Color;
                    return color == SystemColors.HighlightColor
                        ? SystemColors.HighlightTextBrush
                        : HsvColorHelper.ShouldUseWhiteText(color) ? Brushes.White : Brushes.Black;
                }

                return DependencyProperty.UnsetValue;
            }

            public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            {
                throw new NotSupportedException();
            }
        }
    }
}
