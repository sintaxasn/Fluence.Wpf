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
using System.Windows.Media;

namespace Fluence.Wpf.Controls
{
    internal sealed class ButtonBorderBrushConverter : IMultiValueConverter
    {
        public static readonly DependencyProperty SourceBrushProperty =
            DependencyProperty.RegisterAttached(
                "SourceBrush",
                typeof(Brush),
                typeof(ButtonBorderBrushConverter));

        public static Brush? GetSourceBrush(DependencyObject element)
        {
            return (Brush?)element.GetValue(SourceBrushProperty);
        }

        public static void SetSourceBrush(DependencyObject element, Brush? value)
        {
            element.SetValue(SourceBrushProperty, value);
        }

        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values is not [Brush source, double height, Button button])
            {
                return DependencyProperty.UnsetValue;
            }

            if (height <= 0 || double.IsNaN(height) || double.IsInfinity(height) ||
                source is not LinearGradientBrush gradient)
            {
                return source;
            }

            bool control = ReferenceEquals(source, button.TryFindResource("ControlElevationBorderBrush"));
            bool accent = ReferenceEquals(source, button.TryFindResource("AccentControlElevationBorderBrush"));
            if ((!control && !accent) ||
                gradient.MappingMode is not BrushMappingMode.Absolute ||
                gradient.StartPoint != new Point(0, 0) ||
                gradient.EndPoint != new Point(0, 3) ||
                !gradient.Transform.Value.IsIdentity ||
                gradient.RelativeTransform is not ScaleTransform { CenterX: 0, CenterY: 0.5, ScaleX: 1, ScaleY: -1 } ||
                gradient.Opacity is not 1 ||
                gradient.GradientStops.Count is not 2 ||
                gradient.GradientStops[0].Offset is not 0.33 ||
                gradient.GradientStops[1].Offset is not 1 ||
                button.TryFindResource(control ? "ControlStrokeColorSecondary" : "ControlStrokeColorOnAccentSecondary") is not Color firstColor ||
                button.TryFindResource(control ? "ControlStrokeColorDefault" : "ControlStrokeColorOnAccentDefault") is not Color lastColor ||
                gradient.GradientStops[0].Color != firstColor ||
                gradient.GradientStops[1].Color != lastColor)
            {
                return source;
            }

            // The WinUI absolute gradient is flipped by a relative transform. WPF maps that
            // transform through the border geometry and changes the side stroke too early on
            // tall buttons. Anchor the same stops to the actual bottom edge in WPF coordinates.
            LinearGradientBrush adjusted = gradient.CloneCurrentValue();
            adjusted.RelativeTransform = Transform.Identity;
            adjusted.StartPoint = new Point(0, height);
            adjusted.EndPoint = new Point(0, height - gradient.EndPoint.Y);
            adjusted.Freeze();
            return adjusted;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
