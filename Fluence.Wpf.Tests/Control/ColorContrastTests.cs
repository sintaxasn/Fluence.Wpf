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
using System.Windows.Media;
using Fluence.Wpf.Helpers;
using Xunit;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests contrast calculations for the palette and foreground roles.
    /// </summary>
    public sealed class ColorContrastTests
    {
        /// <summary>
        /// Calculates the WCAG contrast ratio for opaque colors.
        /// </summary>
        [Fact]
        public void GetRatio_CalculatesOpaqueWcagValues()
        {
            Assert.Equal(21, ColorContrast.GetRatio(Colors.White, Colors.Black), precision: 10);
            Assert.Equal(1, ColorContrast.GetRatio(Colors.CornflowerBlue, Colors.CornflowerBlue), precision: 10);
            Assert.Equal(0.2126, ColorContrast.GetRelativeLuminance(Colors.Red), precision: 10);
            Assert.Equal(ColorContrast.GetRatio(Colors.Navy, Colors.Gold), ColorContrast.GetRatio(Colors.Gold, Colors.Navy));
        }

        /// <summary>
        /// Composites a translucent foreground over the visible background before calculating contrast.
        /// </summary>
        [Fact]
        public void GetRatio_CompositesTheForegroundOverTheVisibleBackground()
        {
            Color translucentBlack = Color.FromArgb(128, 0, 0, 0);
            Color translucentWhite = Color.FromArgb(128, 255, 255, 255);
            Assert.Equal(
                ColorContrast.GetRatio(Color.FromRgb(127, 127, 127), Colors.White),
                ColorContrast.GetRatio(translucentBlack, Colors.Transparent, Colors.White),
                precision: 10);
            Assert.Equal(
                ColorContrast.GetRatio(Colors.Black, Color.FromRgb(128, 128, 128)),
                ColorContrast.GetRatio(Colors.Black, translucentWhite, Colors.Black),
                precision: 10);
            Assert.Equal(1, ColorContrast.GetRatio(Colors.Transparent, translucentWhite, Colors.Black), precision: 10);
        }

        /// <summary>
        /// Picks the first qualifying foreground and falls back deterministically when none qualifies.
        /// </summary>
        [Fact]
        public void ChooseForeground_UsesPreferenceOrderAndDeterministicBestFallback()
        {
            Assert.Equal(Colors.Navy, ColorContrast.ChooseForeground(Colors.White, Colors.Black, [Colors.Gray, Colors.Navy, Colors.Black], 7));
            Assert.Equal(Colors.White, ColorContrast.ChooseForeground(Colors.Gray, Colors.Black, [Colors.Silver, Colors.White], 21));
            Assert.Equal(Colors.Transparent, ColorContrast.ChooseForeground(Colors.Black, Colors.White, [Colors.Transparent, Colors.Black], 21));

            _ = Assert.Throws<ArgumentException>(static () => ColorContrast.GetRatio(Colors.Transparent, Colors.White));
            _ = Assert.Throws<ArgumentException>(static () => ColorContrast.GetRatio(Colors.Black, Colors.White, Colors.Transparent));
            _ = Assert.Throws<ArgumentException>(static () => ColorContrast.ChooseForeground(Colors.Black, Colors.White, [], 4.5));
            _ = Assert.Throws<ArgumentOutOfRangeException>(static () => ColorContrast.ChooseForeground(Colors.Black, Colors.White, [Colors.Black], double.NaN));
        }
    }
}
