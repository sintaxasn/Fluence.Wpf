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

using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;
using static Fluence.Wpf.Tests.Infrastructure.DispatcherWaits;
using static Fluence.Wpf.Tests.Infrastructure.VisualTree;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// ListBoxItem selection indicator tests.
    /// Authority: WinUI 3 ListViewItem_themeresources.xaml (the ListBox indicator mirrors the
    /// in-tree ListViewItem indicator: canonical 3x16 accent bar, CornerRadius 1.5, vertically
    /// centered, translate slide-in animation).
    /// </summary>
    public sealed class ListBoxTests : IClassFixture<LightThemeFixture>
    {
        /// <summary>
        /// Clears the item's pressed state on release, pointer exit, disable or unload.
        /// </summary>
        [Fact]
        public Task ItemPressState_ClearsOnReleaseLeaveDisableAndUnloadAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.ListBoxItem item = new() { Content = "Press target" };
                Window window = new() { Content = item, Width = 240, Height = 100 };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    item.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
                    {
                        RoutedEvent = UIElement.PreviewMouseLeftButtonDownEvent,
                    });
                    Assert.True(Controls.ItemPressState.GetIsPressed(item));

                    item.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
                    {
                        RoutedEvent = UIElement.PreviewMouseLeftButtonUpEvent,
                    });
                    Assert.False(Controls.ItemPressState.GetIsPressed(item));

                    item.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
                    {
                        RoutedEvent = UIElement.PreviewMouseLeftButtonDownEvent,
                    });
                    item.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0)
                    {
                        RoutedEvent = UIElement.MouseLeaveEvent,
                    });
                    Assert.False(Controls.ItemPressState.GetIsPressed(item));

                    item.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
                    {
                        RoutedEvent = UIElement.PreviewMouseLeftButtonDownEvent,
                    });
                    item.IsEnabled = false;
                    Assert.False(Controls.ItemPressState.GetIsPressed(item));

                    item.IsEnabled = true;
                    item.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
                    {
                        RoutedEvent = UIElement.PreviewMouseLeftButtonDownEvent,
                    });
                    Assert.True(Controls.ItemPressState.GetIsPressed(item));
                    item.DataContext = new object();
                    Assert.False(Controls.ItemPressState.GetIsPressed(item));

                    item.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
                    {
                        RoutedEvent = UIElement.PreviewMouseLeftButtonDownEvent,
                    });
                    Assert.True(Controls.ItemPressState.GetIsPressed(item));
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
                Assert.False(Controls.ItemPressState.GetIsPressed(item));
            });
        }

        /// <summary>
        /// Creates a test instance using the light-theme fixture shared by this class.
        /// </summary>
        /// <param name="fixture">The light-theme fixture shared by this test class.</param>
        public ListBoxTests(LightThemeFixture fixture)
        {
            _ = fixture;
        }

        /// <summary>
        /// Centers a three-by-sixteen accent pill at the leading edge and excludes it from hit testing.
        /// </summary>
        [Fact]
        public Task ListBox_SelectionIndicator_CanonicalGeometryAndCenteredAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Application app = WpfTestSta.EnsureApplication();

                Controls.ListBox lb = new();
                _ = lb.Items.Add(new Controls.ListBoxItem { Content = "Item A" });
                _ = lb.Items.Add(new Controls.ListBoxItem { Content = "Item B" });
                Window w = new() { Content = lb, Width = 300, Height = 200 };
                try
                {
                    w.Show();
                    WpfTestSta.DrainDispatcher(w.Dispatcher);

                    Controls.ListBoxItem item = Assert.IsType<Controls.ListBoxItem>(FindVisualChild<Controls.ListBoxItem>(lb), exactMatch: false);

                    System.Windows.Controls.Border indicator = Assert.IsType<System.Windows.Controls.Border>(FindVisualChildByName<System.Windows.Controls.Border>(item, "SelectionIndicator"), exactMatch: false);

                    Assert.Equal(3.0, indicator.Width, 0.01);
                    Assert.Equal(16.0, indicator.Height, 0.01);
                    Assert.Equal(new CornerRadius(1.5), indicator.CornerRadius);
                    Assert.Equal(VerticalAlignment.Center, indicator.VerticalAlignment);
                    Assert.Equal(HorizontalAlignment.Left, indicator.HorizontalAlignment);

                    // WinUI insets the pill 2 px from the left edge and takes it out of hit testing so it
                    // cannot claim a press aimed at the item (TableView.xaml PART_SelectionIndicator).
                    Assert.Equal(new Thickness(2, 0, 0, 0), indicator.Margin);
                    Assert.False(indicator.IsHitTestVisible);

                    SolidColorBrush expected = Assert.IsType<SolidColorBrush>(app.TryFindResource("AccentFillColorDefaultBrush"));
                    SolidColorBrush actual = Assert.IsType<SolidColorBrush>(indicator.Background);
                    Assert.Equal(expected.Color, actual.Color);
                }
                finally
                {
                    w.Close();
                }
            });
        }

        /// <summary>
        /// Fades the selection indicator in at its full size.
        /// </summary>
        [Fact]
        public Task ListBox_SelectionIndicator_FadesInAtFullSizeWhenSelectedAsync()
        {
            return WpfTestSta.RunOnStaAsync(static async () =>
            {
                Controls.ListBox lb = new();
                _ = lb.Items.Add(new Controls.ListBoxItem { Content = "Item A" });
                _ = lb.Items.Add(new Controls.ListBoxItem { Content = "Item B" });
                Window w = new() { Content = lb, Width = 300, Height = 200 };
                try
                {
                    w.Show();
                    WpfTestSta.DrainDispatcher(w.Dispatcher);

                    Controls.ListBoxItem item = Assert.IsType<Controls.ListBoxItem>(FindVisualChild<Controls.ListBoxItem>(lb), exactMatch: false);
                    System.Windows.Controls.Border indicator = Assert.IsType<System.Windows.Controls.Border>(FindVisualChildByName<System.Windows.Controls.Border>(item, "SelectionIndicator"), exactMatch: false);
                    Assert.Equal(0.0, indicator.Opacity, 0.01);

                    lb.SelectedIndex = 0;
                    bool shown = await WaitUntilAsync(w.Dispatcher, 1000, () => indicator.Opacity >= 0.99).ConfigureAwait(true);
                    Assert.True(shown, "SelectionIndicator must animate to full opacity when the item is selected.");

                    // WinUI fades the pill in and never moves it, so the reveal must not add a transform.
                    Assert.Null(indicator.RenderTransform as TranslateTransform);
                    Assert.Equal(16.0, indicator.ActualHeight, 0.5);
                }
                finally
                {
                    w.Close();
                }
            });
        }

        /// <summary>
        /// Creates a Fluent list box item container for each data item.
        /// </summary>
        [Fact]
        public Task ListBox_GetContainerForItemOverride_ReturnsFluentListBoxItemAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.ListBox list = new();
                MethodInfo m = Assert.IsType<MethodInfo>(typeof(Controls.ListBox).GetMethod(
                    "GetContainerForItemOverride",
                    BindingFlags.Instance | BindingFlags.NonPublic), exactMatch: false);
                object? container = m.Invoke(list, []);
                _ = Assert.IsType<Controls.ListBoxItem>(container, exactMatch: false);
            });
        }
    }
}
