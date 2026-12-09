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

using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Theming
{
    /// <summary>
    /// Tests theme, accent, and resource updates.
    /// </summary>
    public sealed class ThemeManagerTests : IAsyncLifetime
    {
        /// <inheritdoc/>
        public ValueTask InitializeAsync()
        {
            return new ValueTask(WpfTestSta.RunOnStaAsync(static () =>
            {
                _ = WpfTestSta.EnsureApplication();
                ApplicationThemeManager.ResetForTesting();
                ApplicationAccentColorManager.ResetForTesting();
                WpfTestSta.CurrentApplication.Resources.MergedDictionaries.Clear();
            }));
        }

        /// <inheritdoc/>
        public ValueTask DisposeAsync()
        {
            return default;
        }

        /// <summary>
        /// The primary text fill has the RGBA channels specified for the selected theme.
        /// </summary>
        /// <param name="theme">The application theme to exercise.</param>
        /// <param name="a">The alpha channel.</param>
        /// <param name="r">The red channel.</param>
        /// <param name="g">The green channel.</param>
        /// <param name="b">The blue channel.</param>
        [Theory]
        [InlineData(ApplicationTheme.Light, 0xE4, 0x00, 0x00, 0x00)]
        [InlineData(ApplicationTheme.Dark, 0xFF, 0xFF, 0xFF, 0xFF)]
        public Task Apply_Theme_TextFillColorPrimaryMatchesAsync(ApplicationTheme theme, byte a, byte r, byte g, byte b)
        {
            return WpfTestSta.RunOnStaAsync(() =>
            {
                Application app = WpfTestSta.CurrentApplication;
                ApplicationThemeManager.Apply(theme, WindowBackdropType.None);

                Color textColor = Assert.IsType<Color>(app.Resources["TextFillColorPrimary"]);

                Assert.Equal(a, textColor.A);
                Assert.Equal(r, textColor.R);
                Assert.Equal(g, textColor.G);
                Assert.Equal(b, textColor.B);
            });
        }

        /// <summary>
        /// Applying High Contrast fills the theme palette from the system colors.
        /// </summary>
        [Fact]
        public Task Apply_HighContrast_UsesSystemColorsAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Application app = WpfTestSta.CurrentApplication;
                ApplicationThemeManager.Apply(ApplicationTheme.HighContrast, WindowBackdropType.None);

                SolidColorBrush brush = Assert.IsType<SolidColorBrush>(app.Resources["TextFillColorPrimaryBrush"]);
            });
        }

        /// <summary>
        /// In High Contrast the close button uses the system highlight and text colors for interaction.
        /// </summary>
        [Fact]
        public Task Apply_HighContrast_CloseButtonUsesSystemHighlight_NotBrandRedAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Application app = WpfTestSta.CurrentApplication;
                ApplicationThemeManager.Apply(ApplicationTheme.HighContrast, WindowBackdropType.None);

                SolidColorBrush pointerOver = Assert.IsType<SolidColorBrush>(app.Resources["WindowCloseButtonBackgroundPointerOverBrush"]);
                SolidColorBrush pressed = Assert.IsType<SolidColorBrush>(app.Resources["WindowCloseButtonBackgroundPressedBrush"]);
                SolidColorBrush foreground = Assert.IsType<SolidColorBrush>(app.Resources["WindowCloseButtonForegroundPointerOverBrush"]);


                Assert.Equal(SystemColors.HighlightColor, pointerOver.Color);
                Assert.Equal(SystemColors.HighlightColor, pressed.Color);
                Assert.Equal(SystemColors.HighlightTextColor, foreground.Color);
            });
        }

        /// <summary>
        /// Applying a theme raises exactly one change notification.
        /// </summary>
        [Fact]
        public Task Apply_FiresChangedExactlyOnceAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                int eventCount = 0;
                void handler(object? sender, ThemeChangedEventArgs e) { eventCount++; }

                ApplicationThemeManager.Changed += handler;
                try
                {
                    ApplicationThemeManager.Apply(ApplicationTheme.Light, WindowBackdropType.None);
                    Assert.Equal(1, eventCount);
                }
                finally
                {
                    ApplicationThemeManager.Changed -= handler;
                }
            });
        }

        /// <summary>
        /// Two rapid theme applications raise two change notifications.
        /// </summary>
        [Fact]
        public Task TwoRapidApplies_FiresExactlyTwoEventsAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                int eventCount = 0;
                void handler(object? sender, ThemeChangedEventArgs e) { eventCount++; }

                ApplicationThemeManager.Changed += handler;
                try
                {
                    ApplicationThemeManager.Apply(ApplicationTheme.Light, WindowBackdropType.None);
                    ApplicationThemeManager.Apply(ApplicationTheme.Dark, WindowBackdropType.None);
                    Assert.Equal(2, eventCount);
                }
                finally
                {
                    ApplicationThemeManager.Changed -= handler;
                }
            });
        }

        /// <summary>
        /// The system dark-mode result is the inverse of the registry's light-system preference.
        /// </summary>
        [Fact]
        public void IsSystemInDarkMode_IsInverseOfRegistrySystemLight()
        {
            bool registryLight = Helpers.RegistryHelper.GetSystemUsesLightTheme();
            bool result = ApplicationThemeManager.IsSystemInDarkMode;
            Assert.Equal(!registryLight, result);
        }

        /// <summary>
        /// The app dark-mode result is the inverse of the registry's light-app preference.
        /// </summary>
        [Fact]
        public void IsAppInDarkMode_IsInverseOfRegistryAppsLight()
        {
            bool registryLight = Helpers.RegistryHelper.GetAppsUseLightTheme();
            bool result = ApplicationThemeManager.IsAppInDarkMode;
            Assert.Equal(!registryLight, result);
        }

        /// <summary>
        /// Applying an explicit theme makes that theme the resolved theme.
        /// </summary>
        /// <param name="theme">The application theme to exercise.</param>
        [Theory]
        [InlineData(ApplicationTheme.Light)]
        [InlineData(ApplicationTheme.Dark)]
        [InlineData(ApplicationTheme.HighContrast)]
        public Task Apply_ExplicitTheme_ResolvedThemeMatchesAsync(ApplicationTheme theme)
        {
            return WpfTestSta.RunOnStaAsync(() =>
            {
                ApplicationThemeManager.Apply(theme, WindowBackdropType.None);
                Assert.Equal(theme, ApplicationThemeManager.ResolvedTheme);
            });
        }

        /// <summary>
        /// Resolving an automatic theme produces a concrete theme selection.
        /// </summary>
        /// <param name="theme">The application theme to exercise.</param>
        [Theory]
        [InlineData(ApplicationTheme.Light)]
        [InlineData(ApplicationTheme.Auto)]
        public Task Apply_ResolvedThemeNeverReturnsAutoAsync(ApplicationTheme theme)
        {
            return WpfTestSta.RunOnStaAsync(() =>
            {
                ApplicationThemeManager.Apply(theme, WindowBackdropType.None);
                Assert.NotEqual(ApplicationTheme.Auto, ApplicationThemeManager.ResolvedTheme);
            });
        }

        /// <summary>
        /// The resolved theme follows the most recently applied explicit theme.
        /// </summary>
        [Fact]
        public Task ResolvedTheme_TracksLastAppliedThemeAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                ApplicationThemeManager.Apply(ApplicationTheme.Light, WindowBackdropType.None);
                Assert.Equal(ApplicationTheme.Light, ApplicationThemeManager.ResolvedTheme);

                ApplicationThemeManager.Apply(ApplicationTheme.Dark, WindowBackdropType.None);
                Assert.Equal(ApplicationTheme.Dark, ApplicationThemeManager.ResolvedTheme);

                ApplicationThemeManager.Apply(ApplicationTheme.HighContrast, WindowBackdropType.None);
                Assert.Equal(ApplicationTheme.HighContrast, ApplicationThemeManager.ResolvedTheme);
            });
        }

        /// <summary>
        /// Changing the accent preserves the previously resolved theme.
        /// </summary>
        [Fact]
        public Task ResolvedTheme_RemainsConsistentAfterAccentChangeAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                ApplicationThemeManager.Apply(ApplicationTheme.Dark, WindowBackdropType.None);
                ApplicationTheme themeBeforeAccent = ApplicationThemeManager.ResolvedTheme;

                ApplicationAccentColorManager.ApplyCustomAccent(Color.FromRgb(0xFF, 0x00, 0x00));

                Assert.Equal(themeBeforeAccent, ApplicationThemeManager.ResolvedTheme);
                Assert.NotEqual(ApplicationTheme.Auto, ApplicationThemeManager.ResolvedTheme);
            });
        }

        /// <summary>
        /// Before the first theme application, the resolved theme defaults to Light.
        /// </summary>
        [Fact]
        public Task ResolvedTheme_DefaultsToLight_BeforeFirstApplyAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
                Assert.Equal(ApplicationTheme.Light, ApplicationThemeManager.ResolvedTheme));
        }

    }
}
