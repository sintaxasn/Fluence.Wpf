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

using System.Globalization;
using System.Windows;
using System.Windows.Data;
using Xunit;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests conversion between source values and WPF visibility.
    /// </summary>
    public sealed class VisibilityConverterTests
    {
        /// <summary>
        /// The boolean converter converts in both directions using the configured visibility states.
        /// </summary>
        /// <param name="value">The value supplied by the test case.</param>
        /// <param name="invert">Whether the conversion is inverted.</param>
        /// <param name="visible">The visibility used by the case.</param>
        [Theory]
        [InlineData(true, false, Visibility.Visible)]
        [InlineData(false, false, Visibility.Hidden)]
        [InlineData(true, true, Visibility.Hidden)]
        [InlineData(false, true, Visibility.Visible)]
        public void BooleanRoundTripsItsConfiguredStates(bool value, bool invert, Visibility visible)
        {
            Converters.BooleanToVisibilityConverter converter = new() { Invert = invert, FalseVisibility = Visibility.Hidden };
            CultureInfo culture = CultureInfo.InvariantCulture;
            Assert.Equal(visible, converter.Convert(value: value, targetType: typeof(Visibility), parameter: null, culture: culture));
            Assert.Equal(value, converter.ConvertBack(value: visible, targetType: typeof(bool), parameter: null, culture: culture));
            Assert.Same(Binding.DoNothing, converter.ConvertBack(value: Visibility.Collapsed, targetType: typeof(bool), parameter: null, culture: culture));
        }

        /// <summary>
        /// Missing and invalid values preserve binding fallback behavior.
        /// </summary>
        [Fact]
        public void MissingAndInvalidValuesKeepBindingFallbacks()
        {
            Converters.BooleanToVisibilityConverter converter = new();
            CultureInfo culture = CultureInfo.InvariantCulture;
            Assert.Same(DependencyProperty.UnsetValue, converter.Convert(value: null, targetType: typeof(Visibility), parameter: null, culture: culture));
            Assert.Same(DependencyProperty.UnsetValue, converter.Convert(value: true, targetType: typeof(Visibility), parameter: "inverse", culture: culture));
            Assert.Same(Binding.DoNothing, converter.Convert(value: Binding.DoNothing, targetType: typeof(Visibility), parameter: null, culture: culture));
        }

        /// <summary>
        /// The visibility threshold includes its boundary value and parses using the binding's culture.
        /// </summary>
        [Fact]
        public void ThresholdIsInclusiveAndParsesUsingTheBindingCulture()
        {
            Converters.ThresholdToVisibilityConverter converter = new() { Threshold = 1.5 };
            CultureInfo culture = CultureInfo.GetCultureInfo("de-DE");
            Assert.Equal(Visibility.Visible, converter.Convert(value: "1,5", targetType: typeof(Visibility), parameter: null, culture: culture));
            Assert.Equal(Visibility.Collapsed, converter.Convert(value: 1.5m, targetType: typeof(Visibility), parameter: "1,6", culture: culture));
            Assert.Same(DependencyProperty.UnsetValue, converter.Convert(value: double.NaN, targetType: typeof(Visibility), parameter: null, culture: culture));
            Assert.Same(DependencyProperty.UnsetValue, converter.Convert(value: true, targetType: typeof(Visibility), parameter: null, culture: culture));
            Assert.Same(DependencyProperty.UnsetValue, converter.Convert(value: 1, targetType: typeof(Visibility), parameter: "bad", culture: culture));
            Assert.Same(Binding.DoNothing, converter.ConvertBack(value: Visibility.Visible, targetType: typeof(double), parameter: null, culture: culture));
        }
    }
}
