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
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Fluence.Wpf.Controls;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;
using static Fluence.Wpf.Tests.Infrastructure.VisualTree;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Fluent <see cref="RatingControl"/> control.
    /// Authority: WinUI 3 RatingControl_themeresources.xaml + RatingControl.xaml.
    /// </summary>
    public sealed class RatingControlTests : IAsyncLifetime
    {
        /// <inheritdoc/>
        public ValueTask InitializeAsync()
        {
            return new ValueTask(WpfTestSta.RunOnStaAsync(static () => _ = TestApp.EnsureLibraryTheme()));
        }

        /// <inheritdoc/>
        public ValueTask DisposeAsync()
        {
            return new ValueTask(WpfTestSta.RunOnStaAsync(static () => _ = TestApp.EnsureLibraryTheme()));
        }

        // ---------------------------------------------------------------------------
        // WI-6  RatingControl
        // ---------------------------------------------------------------------------

        /// <summary>
        /// The default rating control style resolves and applies.
        /// </summary>
        [Fact]
        public Task RatingControl_DefaultStyle_AppliesAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                RatingControl rc = new();
                Window w = new() { Content = rc, Width = 300, Height = 100 };
                w.Show();
                WpfTestSta.DrainDispatcher(w.Dispatcher);

                // PART_StarsPanel must be present after template is applied.
                System.Windows.Controls.StackPanel panel = Assert.IsType<System.Windows.Controls.StackPanel>(FindVisualChildByName<System.Windows.Controls.StackPanel>(rc, "PART_StarsPanel"), exactMatch: false);
                w.Close();
            });
        }

        /// <summary>
        /// A rating control with its default maximum generates five stars.
        /// </summary>
        [Fact]
        public Task RatingControl_DefaultMaxRating_GeneratesFiveStarsAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                RatingControl rc = new();
                Window w = new() { Content = rc, Width = 300, Height = 100 };
                w.Show();
                WpfTestSta.DrainDispatcher(w.Dispatcher);

                System.Windows.Controls.StackPanel panel = Assert.IsType<System.Windows.Controls.StackPanel>(FindVisualChildByName<System.Windows.Controls.StackPanel>(rc, "PART_StarsPanel"), exactMatch: false);
                Assert.Equal(5, panel.Children.Count);
                Assert.Equal(112, panel.ActualWidth);
                Assert.Equal(32, panel.ActualHeight);
                Grid star = Assert.IsType<Grid>(panel.Children[0]);
                Assert.Equal(new Thickness(0, 0, 8, 0), star.Margin);
                Assert.Equal(16, GetOutline(panel, 0).FontSize);
                Assert.Equal(16, star.ActualWidth);
                w.Close();
            });
        }

        /// <summary>
        /// Changing the rating updates the number of filled stars.
        /// </summary>
        [Fact]
        public Task RatingControl_Value_UpdatesFilledStarsAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                RatingControl rc = new() { Value = 2.5 };
                Window w = new() { Content = rc, Width = 300, Height = 100 };
                w.Show();
                WpfTestSta.DrainDispatcher(w.Dispatcher);

                System.Windows.Controls.StackPanel panel = Assert.IsType<System.Windows.Controls.StackPanel>(FindVisualChildByName<System.Windows.Controls.StackPanel>(rc, "PART_StarsPanel"), exactMatch: false);

                Assert.Equal("\uE734", GetOutline(panel, 2).Text, StringComparer.Ordinal);
                Assert.Equal("\uE735", GetFill(panel, 2).Text, StringComparer.Ordinal);
                Assert.Equal(16, GetFillWidth(panel, 0));
                Assert.Equal(16, GetFillWidth(panel, 1));
                Assert.Equal(8, GetFillWidth(panel, 2));
                Assert.Equal(0, GetFillWidth(panel, 3));
                Assert.Equal(0, GetFillWidth(panel, 4));
                w.Close();
            });
        }

        /// <summary>
        /// Filled rating stars use the accent brush.
        /// </summary>
        [Fact]
        public Task RatingControl_FilledStars_UseAccentBrushAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Application app = WpfTestSta.EnsureApplication();

                RatingControl rc = new() { Value = 2 };
                Window w = new() { Content = rc, Width = 300, Height = 100 };
                w.Show();
                WpfTestSta.DrainDispatcher(w.Dispatcher);

                System.Windows.Controls.StackPanel panel = Assert.IsType<System.Windows.Controls.StackPanel>(FindVisualChildByName<System.Windows.Controls.StackPanel>(rc, "PART_StarsPanel"), exactMatch: false);

                SolidColorBrush accentBrush = Assert.IsType<SolidColorBrush>(app.TryFindResource("AccentFillColorDefaultBrush"));

                // First two stars (filled) must use AccentFillColorDefaultBrush.
                SolidColorBrush star1Fg = Assert.IsType<SolidColorBrush>(GetFill(panel, 0).Foreground);
                Assert.Equal(accentBrush.Color, star1Fg.Color);
                w.Close();
            });
        }

        /// <summary>
        /// Empty rating stars use the secondary text brush.
        /// </summary>
        [Fact]
        public Task RatingControl_EmptyStars_UseSecondaryTextBrushAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Application app = WpfTestSta.EnsureApplication();

                RatingControl rc = new() { Value = 0 };
                Window w = new() { Content = rc, Width = 300, Height = 100 };
                w.Show();
                WpfTestSta.DrainDispatcher(w.Dispatcher);

                System.Windows.Controls.StackPanel panel = Assert.IsType<System.Windows.Controls.StackPanel>(FindVisualChildByName<System.Windows.Controls.StackPanel>(rc, "PART_StarsPanel"), exactMatch: false);

                SolidColorBrush secondaryBrush = Assert.IsType<SolidColorBrush>(app.TryFindResource("TextFillColorSecondaryBrush"));

                SolidColorBrush starFg = Assert.IsType<SolidColorBrush>(GetOutline(panel, 0).Foreground);
                Assert.Equal(secondaryBrush.Color, starFg.Color);
                w.Close();
            });
        }

        /// <summary>
        /// Assigning a rating caption makes it visible.
        /// </summary>
        [Fact]
        public Task RatingControl_Caption_ShowsWhenSetAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                RatingControl rc = new() { Value = 4, Caption = "4.0" };
                Window w = new() { Content = rc, Width = 300, Height = 100 };
                w.Show();
                WpfTestSta.DrainDispatcher(w.Dispatcher);

                System.Windows.Controls.TextBlock caption = Assert.IsType<System.Windows.Controls.TextBlock>(FindVisualChildByName<System.Windows.Controls.TextBlock>(rc, "PART_Caption"), exactMatch: false);
                Assert.Equal(Visibility.Visible, caption.Visibility);
                Assert.Equal("4.0", caption.Text, StringComparer.Ordinal);
                w.Close();
            });
        }

        /// <summary>
        /// An empty rating caption takes no layout space.
        /// </summary>
        [Fact]
        public Task RatingControl_Caption_CollapsedWhenEmptyAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                RatingControl rc = new() { Caption = string.Empty };
                Window w = new() { Content = rc, Width = 300, Height = 100 };
                w.Show();
                WpfTestSta.DrainDispatcher(w.Dispatcher);

                System.Windows.Controls.TextBlock caption = Assert.IsType<System.Windows.Controls.TextBlock>(FindVisualChildByName<System.Windows.Controls.TextBlock>(rc, "PART_Caption"), exactMatch: false);
                Assert.Equal(Visibility.Collapsed, caption.Visibility);
                w.Close();
            });
        }

        /// <summary>
        /// Assigning a rating above the maximum clamps the value.
        /// </summary>
        [Fact]
        public Task RatingControl_Value_CoercedToMaxRatingAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                RatingControl rc = new() { MaxRating = 3 };
                Window w = new() { Content = rc, Width = 300, Height = 100 };
                w.Show();
                WpfTestSta.DrainDispatcher(w.Dispatcher);

                // Setting Value above MaxRating must clamp it.
                rc.Value = 10.0;
                WpfTestSta.DrainDispatcher(w.Dispatcher);

                Assert.Equal(3.0, rc.Value);
                w.Close();
            });
        }

        /// <summary>
        /// The rating style remains applied after a theme cycle.
        /// </summary>
        [Fact]
        public Task RatingControl_ThemeCycle_StyleRemainsAppliedAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                RatingControl rc = new() { Value = 3 };
                Window w = new() { Content = rc, Width = 300, Height = 100 };
                w.Show();
                WpfTestSta.DrainDispatcher(w.Dispatcher);

                System.Windows.Controls.StackPanel panel = Assert.IsType<System.Windows.Controls.StackPanel>(FindVisualChildByName<System.Windows.Controls.StackPanel>(rc, "PART_StarsPanel"), exactMatch: false);
                try
                {
                    ThemeTestHelpers.ApplyStandardThemeCycle(theme =>
                    {
                        WpfTestSta.DrainDispatcher(w.Dispatcher);
                        Color expectedSelected = theme is ApplicationTheme.HighContrast
                            ? SystemColors.HighlightColor : GetThemeColor(rc, "AccentFillColorDefaultBrush");
                        Color expectedOutline = theme is ApplicationTheme.HighContrast
                            ? SystemColors.ControlTextColor : GetThemeColor(rc, "TextFillColorSecondaryBrush");
                        Assert.Equal(expectedSelected, Assert.IsType<SolidColorBrush>(GetFill(panel, 0).Foreground).Color);
                        Assert.Equal(expectedOutline, Assert.IsType<SolidColorBrush>(GetOutline(panel, 0).Foreground).Color);
                        rc.Value = 0;
                        rc.UpdatePointerPreview(new Point(60, 16));
                        Color expectedPreview = theme is ApplicationTheme.HighContrast
                            ? SystemColors.ControlTextColor : GetThemeColor(rc, "ControlAltFillColorTertiaryBrush");
                        Assert.Equal(expectedPreview, Assert.IsType<SolidColorBrush>(GetFill(panel, 0).Foreground).Color);
                        rc.ResetPointerPreview();
                        rc.Value = 3;
                    });
                }
                finally
                {
                    CloseWindowAndDrain(w);
                }
            });
        }

        /// <summary>
        /// The rating peer exposes a range value that can be changed from the keyboard.
        /// </summary>
        [Fact]
        public Task RatingControl_AutomationPeer_ExposesRangeValueAndIsKeyboardSettableAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                RatingControl rating = new() { Value = 2 };
                Window window = new() { Content = rating, Width = 300, Height = 100 };
                window.Show();
                _ = rating.ApplyTemplate();
                WpfTestSta.DrainDispatcher(window.Dispatcher);

                AutomationPeer peer = UIElementAutomationPeer.CreatePeerForElement(rating);
                _ = Assert.IsType<Automation.RatingControlAutomationPeer>(peer, exactMatch: false);
                Assert.Equal(AutomationControlType.Slider, peer.GetAutomationControlType());

                IRangeValueProvider range = (IRangeValueProvider)peer.GetPattern(PatternInterface.RangeValue);
                Assert.Equal(2.0, range.Value, 0.001);

                // Keyboard: Right arrow raises the rating.
                Assert.True(rating.Focusable, "RatingControl must be focusable.");
                Assert.True(rating.IsTabStop, "RatingControl must be a tab stop.");
                _ = rating.Focus();
                WpfTestSta.DrainDispatcher(window.Dispatcher);

                PresentationSource source = Assert.IsType<PresentationSource>(PresentationSource.FromVisual(rating), exactMatch: false);
                rating.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.Right)
                {
                    RoutedEvent = Keyboard.KeyDownEvent,
                });
                WpfTestSta.DrainDispatcher(window.Dispatcher);
                Assert.Equal(3.0, rating.Value, 0.001);

                window.Close();
            });
        }

        /// <summary>
        /// The rating provider respects the control's read-only and disabled states when setting a value.
        /// </summary>
        [Fact]
        public Task RatingControl_Peer_SetValue_RespectsReadOnlyAndDisabledAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                RatingControl rating = new() { Value = 2 };
                Window window = new() { Content = rating, Width = 300, Height = 100 };
                window.Show();
                _ = rating.ApplyTemplate();
                WpfTestSta.DrainDispatcher(window.Dispatcher);

                AutomationPeer peer = UIElementAutomationPeer.CreatePeerForElement(rating);
                IRangeValueProvider range = (IRangeValueProvider)peer.GetPattern(PatternInterface.RangeValue);

                // Read-only: SetValue must throw and leave the value unchanged.
                rating.IsReadOnly = true;
                WpfTestSta.DrainDispatcher(window.Dispatcher);
                Assert.True(range.IsReadOnly, "Peer must report read-only when the control is read-only.");
                _ = Assert.Throws<InvalidOperationException>(() => range.SetValue(4.0));
                Assert.Equal(2.0, rating.Value, 0.001);

                // Disabled: SetValue must throw ElementNotEnabledException.
                rating.IsReadOnly = false;
                rating.IsEnabled = false;
                WpfTestSta.DrainDispatcher(window.Dispatcher);
                _ = Assert.Throws<System.Windows.Automation.ElementNotEnabledException>(() => range.SetValue(4.0));
                Assert.Equal(2.0, rating.Value, 0.001);

                // Enabled and writable: SetValue applies.
                rating.IsEnabled = true;
                WpfTestSta.DrainDispatcher(window.Dispatcher);
                range.SetValue(4.0);
                Assert.Equal(4.0, rating.Value, 0.001);

                window.Close();
            });
        }

        /// <summary>
        /// Disabling the rating control dims the filled stars only.
        /// </summary>
        [Fact]
        public Task RatingControl_Disabled_OnlySetStarsDimAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Application app = WpfTestSta.EnsureApplication();

                RatingControl rc = new() { Value = 2, IsEnabled = false };
                Window w = new() { Content = rc, Width = 300, Height = 100 };
                w.Show();
                WpfTestSta.DrainDispatcher(w.Dispatcher);

                System.Windows.Controls.StackPanel panel = Assert.IsType<System.Windows.Controls.StackPanel>(FindVisualChildByName<System.Windows.Controls.StackPanel>(rc, "PART_StarsPanel"), exactMatch: false);

                SolidColorBrush disabledBrush = Assert.IsType<SolidColorBrush>(app.TryFindResource("TextFillColorDisabledBrush"));
                SolidColorBrush secondaryBrush = Assert.IsType<SolidColorBrush>(app.TryFindResource("TextFillColorSecondaryBrush"));

                // Stars 1-2 are set: dimmed. Stars 3-5 are unset: unchanged secondary text color.
                System.Windows.Controls.TextBlock setStar = GetFill(panel, 0);
                System.Windows.Controls.TextBlock unsetStar = GetOutline(panel, 2);
                Assert.Equal(disabledBrush.Color, ((SolidColorBrush)setStar.Foreground).Color);
                Assert.Equal(secondaryBrush.Color, ((SolidColorBrush)unsetStar.Foreground).Color);
                w.Close();
            });
        }

        /// <summary>
        /// Hovering previews the rating with one fill color and leaving restores the committed value.
        /// </summary>
        [Fact]
        public Task RatingControl_HoverUsesOneFillColor_AndRestoresCommittedValueAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                RatingControl rc = new() { Value = 1 };
                Window w = new() { Content = rc, Width = 300, Height = 100 };
                w.Show();
                WpfTestSta.DrainDispatcher(w.Dispatcher);

                System.Windows.Controls.StackPanel panel = Assert.IsType<System.Windows.Controls.StackPanel>(FindVisualChildByName<System.Windows.Controls.StackPanel>(rc, "PART_StarsPanel"), exactMatch: false);
                try
                {
                    // WinUI 3 updates all three fills immediately and keeps the selected value at one.
                    rc.UpdatePointerPreview(new Point(56, 16));
                    Color accent = GetThemeColor(rc, "AccentFillColorDefaultBrush");
                    for (int index = 0; index < 3; index++)
                    {
                        Assert.Equal(accent, Assert.IsType<SolidColorBrush>(GetFill(panel, index).Foreground).Color);
                        Assert.Equal(16, GetFillWidth(panel, index));
                        Assert.True(Assert.IsType<Grid>(panel.Children[index]).RenderTransform.Value.IsIdentity);
                    }

                    Assert.Equal(1d, rc.Value);
                    Assert.Equal(0, GetFillWidth(panel, 3));
                    rc.UpdatePointerPreview(new Point(56, -1));
                    Assert.Equal(16, GetFillWidth(panel, 0));
                    Assert.Equal(0, GetFillWidth(panel, 2));
                    rc.UpdatePointerPreview(new Point(56, panel.ActualHeight + 1));
                    Assert.Equal(0, GetFillWidth(panel, 2));

                    rc.Value = 0;
                    rc.UpdatePointerPreview(new Point(56, 16));
                    Color preview = GetThemeColor(rc, "ControlAltFillColorTertiaryBrush");
                    Assert.Equal(preview, Assert.IsType<SolidColorBrush>(GetFill(panel, 0).Foreground).Color);
                    Assert.Equal(preview, Assert.IsType<SolidColorBrush>(GetFill(panel, 2).Foreground).Color);
                    Assert.Equal(16, GetFillWidth(panel, 2));

                    rc.IsReadOnly = true;
                    rc.UpdatePointerPreview(new Point(56, 16));
                    Assert.Equal(0, GetFillWidth(panel, 2));
                }
                finally
                {
                    CloseWindowAndDrain(w);
                }
            });
        }

        private static Color GetThemeColor(RatingControl rating, string key)
        {
            return Assert.IsType<SolidColorBrush>(rating.TryFindResource(key)).Color;
        }

        private static System.Windows.Controls.TextBlock GetOutline(System.Windows.Controls.StackPanel panel, int index)
        {
            return Assert.IsType<System.Windows.Controls.TextBlock>(Assert.IsType<Grid>(panel.Children[index]).Children[0]);
        }

        private static System.Windows.Controls.Border GetForegroundLayer(System.Windows.Controls.StackPanel panel, int index)
        {
            return Assert.IsType<System.Windows.Controls.Border>(Assert.IsType<Grid>(panel.Children[index]).Children[1]);
        }

        private static System.Windows.Controls.TextBlock GetFill(System.Windows.Controls.StackPanel panel, int index)
        {
            return Assert.IsType<System.Windows.Controls.TextBlock>(GetForegroundLayer(panel, index).Child);
        }

        private static double GetFillWidth(System.Windows.Controls.StackPanel panel, int index)
        {
            return Assert.IsType<RectangleGeometry>(GetForegroundLayer(panel, index).Clip).Rect.Width;
        }
    }
}
