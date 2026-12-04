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
using System.Windows.Media;

namespace Fluence.Wpf.Helpers
{
    /// <summary>
    /// Calculates WCAG contrast between sRGB colors without changing a theme or brush.
    /// </summary>
    public static class ColorContrast
    {
        /// <summary>
        /// Gets the relative luminance of an opaque sRGB color on a scale from zero to one.
        /// </summary>
        /// <param name="color">The opaque sRGB color.</param>
        /// <returns>The relative luminance.</returns>
        /// <exception cref="ArgumentException">The color is translucent.</exception>
        public static double GetRelativeLuminance(Color color)
        {
            RequireOpaque(color, nameof(color));
            return Luminance(color.R, color.G, color.B);
        }

        /// <summary>
        /// Gets the contrast ratio of two opaque colors.
        /// </summary>
        /// <param name="foreground">The opaque foreground color.</param>
        /// <param name="background">The opaque background color.</param>
        /// <returns>The contrast ratio, from one to twenty-one.</returns>
        /// <exception cref="ArgumentException">Either color is translucent.</exception>
        public static double GetRatio(Color foreground, Color background)
        {
            RequireOpaque(foreground, nameof(foreground));
            RequireOpaque(background, nameof(background));
            return Ratio(Luminance(foreground.R, foreground.G, foreground.B), Luminance(background.R, background.G, background.B));
        }

        /// <summary>
        /// Gets the contrast ratio after compositing the background over an opaque backing and the foreground over that background.
        /// </summary>
        /// <param name="foreground">The foreground color, which can be translucent.</param>
        /// <param name="background">The background color, which can be translucent.</param>
        /// <param name="backing">The opaque backing color below both colors.</param>
        /// <returns>The contrast ratio, from one to twenty-one.</returns>
        /// <exception cref="ArgumentException">The backing is translucent.</exception>
        public static double GetRatio(Color foreground, Color background, Color backing)
        {
            RequireOpaque(backing, nameof(backing));
            (double red, double green, double blue) = Composite(background, backing.R, backing.G, backing.B);
            (double textRed, double textGreen, double textBlue) = Composite(foreground, red, green, blue);
            return Ratio(Luminance(textRed, textGreen, textBlue), Luminance(red, green, blue));
        }

        /// <summary>
        /// Selects the first candidate that meets the minimum ratio, or the earliest candidate with the highest available contrast.
        /// </summary>
        /// <param name="background">The background color.</param>
        /// <param name="backing">The opaque backing color below the background.</param>
        /// <param name="candidates">A nonempty, finite set of foreground colors in preference order.</param>
        /// <param name="minimumRatio">The desired contrast, from one to twenty-one.</param>
        /// <returns>The selected foreground color.</returns>
        /// <exception cref="ArgumentNullException">The candidates argument is null.</exception>
        /// <exception cref="ArgumentException">The backing is translucent or there are no candidates.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The minimum ratio falls outside the supported range.</exception>
        public static Color ChooseForeground(Color background, Color backing, IEnumerable<Color> candidates, double minimumRatio)
        {
            ArgumentNullException.ThrowIfNull(candidates);
            RequireOpaque(backing, nameof(backing));
            if (minimumRatio is not (>= 1 and <= 21))
            {
                throw new ArgumentOutOfRangeException(nameof(minimumRatio));
            }

            Color? best = null;
            double bestRatio = 0;
            (double red, double green, double blue) = Composite(background, backing.R, backing.G, backing.B);
            double backgroundLuminance = Luminance(red, green, blue);
            foreach (Color candidate in candidates)
            {
                (double textRed, double textGreen, double textBlue) = Composite(candidate, red, green, blue);
                double ratio = Ratio(Luminance(textRed, textGreen, textBlue), backgroundLuminance);
                if (ratio >= minimumRatio)
                {
                    return candidate;
                }

                if (ratio > bestRatio)
                {
                    best = candidate;
                    bestRatio = ratio;
                }
            }

            return best ?? throw new ArgumentException("Provide at least one foreground candidate.", nameof(candidates));
        }

        private static (double Red, double Green, double Blue) Composite(Color color, double red, double green, double blue)
        {
            double alpha = color.A / 255.0;
            double remaining = 1 - alpha;
            return ((alpha * color.R) + (remaining * red), (alpha * color.G) + (remaining * green), (alpha * color.B) + (remaining * blue));
        }

        private static double Luminance(double red, double green, double blue)
        {
            return (0.2126 * HsvColorHelper.LinearizeSrgb(red))
                + (0.7152 * HsvColorHelper.LinearizeSrgb(green))
                + (0.0722 * HsvColorHelper.LinearizeSrgb(blue));
        }

        private static double Ratio(double first, double second)
        {
            return (Math.Max(first, second) + 0.05) / (Math.Min(first, second) + 0.05);
        }

        private static void RequireOpaque(Color color, string parameter)
        {
            if (color.A is not byte.MaxValue)
            {
                throw new ArgumentException("This color must be opaque.", parameter);
            }
        }
    }
}
