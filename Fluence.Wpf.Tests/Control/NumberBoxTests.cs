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
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;
using static Fluence.Wpf.Tests.Infrastructure.VisualTree;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests value editing, validation, and spin controls.
    /// </summary>
    public sealed class NumberBoxTests : IAsyncLifetime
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

        /// <summary>
        /// Clicking the up button adds SmallChange.
        /// </summary>
        [Fact]
        public Task NumberBox_UpButton_Click_IncrementsValueBySmallChangeAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Window window = new();

                try
                {
                    Controls.NumberBox numberBox = new()
                    {
                        Value = 5,
                        SmallChange = 1,
                        SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline,
                        Width = 160,
                    };
                    window.Content = numberBox;
                    window.Width = 240;
                    window.Height = 120;
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    _ = numberBox.ApplyTemplate();
                    RepeatButton upButton = Assert.IsType<RepeatButton>(numberBox.Template.FindName("PART_UpButton", numberBox));

                    // Use the UI Automation peer's IInvokeProvider.Invoke, which calls the
                    // button's protected OnClick() and raises ClickEvent through the proper
                    // channel - equivalent to what a user click does.
                    AutomationPeer peer = UIElementAutomationPeer.CreatePeerForElement(upButton);
                    IInvokeProvider invoke = (IInvokeProvider)peer.GetPattern(PatternInterface.Invoke);
                    invoke.Invoke();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    Assert.Equal(6.0, numberBox.Value);
                    Assert.Equal("6", numberBox.Text, StringComparer.Ordinal);
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Clicking the down button subtracts SmallChange.
        /// </summary>
        [Fact]
        public Task NumberBox_DownButton_Click_DecrementsValueBySmallChangeAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Window window = new();

                try
                {
                    Controls.NumberBox numberBox = new()
                    {
                        Value = 5,
                        SmallChange = 1,
                        SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline,
                        Width = 160,
                    };
                    window.Content = numberBox;
                    window.Width = 240;
                    window.Height = 120;
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    _ = numberBox.ApplyTemplate();
                    RepeatButton downButton = Assert.IsType<RepeatButton>(numberBox.Template.FindName("PART_DownButton", numberBox));

                    AutomationPeer peer = UIElementAutomationPeer.CreatePeerForElement(downButton);
                    IInvokeProvider invoke = (IInvokeProvider)peer.GetPattern(PatternInterface.Invoke);
                    invoke.Invoke();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    Assert.Equal(4.0, numberBox.Value);
                    Assert.Equal("4", numberBox.Text, StringComparer.Ordinal);
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Pressing a spin button invokes its click action immediately.
        /// </summary>
        [Fact]
        public Task NumberBox_SpinButton_UsesClickModePressAsync()
        {
            // Regression: the spin buttons must fire Click immediately on MouseDown so
            // a quick press-release updates the value. With the default ClickMode=Release
            // the internal RepeatButton timer only raises Click after Delay elapses
            // (~250 ms on most systems), which users perceive as "the button is broken."
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Window window = new();

                try
                {
                    Controls.NumberBox numberBox = new()
                    {
                        Value = 0,
                        SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline,
                        Width = 160,
                    };
                    window.Content = numberBox;
                    window.Width = 240;
                    window.Height = 120;
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    _ = numberBox.ApplyTemplate();
                    RepeatButton upButton = Assert.IsType<RepeatButton>(numberBox.Template.FindName("PART_UpButton", numberBox));
                    RepeatButton downButton = Assert.IsType<RepeatButton>(numberBox.Template.FindName("PART_DownButton", numberBox));

                    Assert.Equal(ClickMode.Press, upButton.ClickMode);
                    Assert.Equal(ClickMode.Press, downButton.ClickMode);
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Tab navigation skips the spin buttons.
        /// </summary>
        [Fact]
        public Task NumberBox_SpinButtons_AreNotTabStopsAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Window window = new();

                try
                {
                    Controls.NumberBox numberBox = new()
                    {
                        SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline,
                        Width = 160,
                    };
                    window.Content = numberBox;
                    window.Width = 240;
                    window.Height = 120;
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    _ = numberBox.ApplyTemplate();

                    RepeatButton upButton = Assert.IsType<RepeatButton>(numberBox.Template.FindName("PART_UpButton", numberBox));
                    RepeatButton downButton = Assert.IsType<RepeatButton>(numberBox.Template.FindName("PART_DownButton", numberBox));
                    Assert.False(upButton.IsTabStop,
                        "Inline spin increment button should not become a separate tab stop.");
                    Assert.False(downButton.IsTabStop,
                        "Inline spin decrement button should not become a separate tab stop.");
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// The spin panel uses the margin specified by the WinUI reference.
        /// </summary>
        [Fact]
        public Task NumberBox_SpinPanel_HasWinUiCanonicalMarginAsync()
        {
            // WinUI has no spin panel: NumberBox.xaml places UpSpinButton and DownSpinButton
            // directly in the template grid with Margin="4" and Margin="0,4,4,4", so the pair
            // sits 4px inside the field on every edge and the two buttons touch. Fluence keeps
            // the StackPanel for the compact-mode reveal, so the panel carries no inset of its
            // own and the two buttons carry WinUI's.
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Window window = new();

                try
                {
                    Controls.NumberBox numberBox = new()
                    {
                        SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline,
                        Width = 160,
                    };
                    window.Content = numberBox;
                    window.Width = 240;
                    window.Height = 120;
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    _ = numberBox.ApplyTemplate();

                    StackPanel spinPanel = Assert.IsType<StackPanel>(numberBox.Template.FindName("SpinPanel", numberBox));
                    Assert.Equal(new Thickness(0), spinPanel.Margin);
                    Assert.Equal(VerticalAlignment.Stretch, spinPanel.VerticalAlignment);

                    RepeatButton upButton = Assert.IsType<RepeatButton>(numberBox.Template.FindName("PART_UpButton", numberBox));
                    RepeatButton downButton = Assert.IsType<RepeatButton>(numberBox.Template.FindName("PART_DownButton", numberBox));
                    Assert.Equal(new Thickness(4), upButton.Margin);
                    Assert.Equal(new Thickness(0, 4, 4, 4), downButton.Margin);
                    Assert.Equal(VerticalAlignment.Stretch, upButton.VerticalAlignment);
                    Assert.Equal(VerticalAlignment.Stretch, downButton.VerticalAlignment);
                    Assert.Equal(32.0, upButton.MinWidth);
                    Assert.Equal(32.0, downButton.MinWidth);
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Compact mode shows an indicator at rest and opens the spin buttons on focus.
        /// </summary>
        [Fact]
        public Task NumberBox_CompactMode_ShowsIdleIndicatorAndFocusPopupAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Window window = new();

                try
                {
                    Controls.NumberBox numberBox = new()
                    {
                        SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact,
                        Width = 180,
                    };
                    window.Content = numberBox;
                    window.Width = 260;
                    window.Height = 120;
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    _ = numberBox.ApplyTemplate();
                    StackPanel spinPanel = Assert.IsType<StackPanel>(numberBox.Template.FindName("SpinPanel", numberBox));
                    TextBox textBox = Assert.IsType<TextBox>(numberBox.Template.FindName("PART_TextBox", numberBox));
                    Popup popup = Assert.IsType<Popup>(numberBox.Template.FindName("PART_CompactPopup", numberBox));
                    TextBlock indicator = Assert.IsType<TextBlock>(numberBox.Template.FindName("PopupIndicator", numberBox));
                    Border field = Assert.IsType<Border>(numberBox.Template.FindName("MainBorder", numberBox));
                    Assert.Equal(Visibility.Collapsed, spinPanel.Visibility);
                    Assert.Equal(Visibility.Visible, indicator.Visibility);
                    Assert.False(indicator.IsHitTestVisible);
                    Assert.Equal("\uEC8F", indicator.Text);
                    AutomationPeer indicatorPeer = UIElementAutomationPeer.CreatePeerForElement(indicator);
                    Assert.False(indicatorPeer.IsControlElement());
                    Assert.False(indicatorPeer.IsContentElement());
                    Assert.Equal(12, indicator.FontSize);
                    Assert.Equal(new Thickness(0, 0, 8, 0), indicator.Margin);
                    Assert.False(popup.IsOpen);
                    Assert.Equal(PlacementMode.Custom, popup.Placement);
                    Assert.Same(field, popup.PlacementTarget);
                    double indicatorX = indicator.TranslatePoint(new Point(indicator.ActualWidth / 2, 0), field).X;
                    Assert.InRange(indicatorX, field.ActualWidth - 32, field.ActualWidth - 8);
                    Point indicatorCenter = indicator.TranslatePoint(new Point(indicator.ActualWidth / 2, indicator.ActualHeight / 2), numberBox);
                    Assert.Same(field, numberBox.InputHitTest(indicatorCenter));

                    numberBox.FlowDirection = FlowDirection.RightToLeft;
                    window.UpdateLayout();
                    Point rtlIndicator = indicator.TranslatePoint(new Point(indicator.ActualWidth / 2, 0), window);
                    Point rtlFieldStart = field.TranslatePoint(default, window);
                    Point rtlFieldEnd = field.TranslatePoint(new Point(field.ActualWidth, 0), window);
                    Assert.InRange(rtlIndicator.X - Math.Min(rtlFieldStart.X, rtlFieldEnd.X), 8, 32);
                    numberBox.FlowDirection = FlowDirection.LeftToRight;
                    window.UpdateLayout();

                    double heightBeforeFocus = numberBox.ActualHeight;
                    Assert.Equal(0.0, spinPanel.ActualWidth);

                    _ = textBox.Focus();
                    _ = Keyboard.Focus(textBox);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    Assert.Equal(heightBeforeFocus, numberBox.ActualHeight, 0.1);
                    Assert.True(popup.IsOpen);
                    Assert.Equal(Visibility.Collapsed, spinPanel.Visibility);
                    Assert.Equal(Visibility.Visible, indicator.Visibility);
                    Border popupSurface = Assert.IsType<Border>(popup.Child);
                    StackPanel popupButtons = Assert.IsType<StackPanel>(popupSurface.Child);
                    Assert.Equal(Orientation.Vertical, popupButtons.Orientation);
                    RepeatButton upButton = Assert.IsType<RepeatButton>(numberBox.Template.FindName("PART_CompactUpButton", numberBox));
                    RepeatButton downButton = Assert.IsType<RepeatButton>(numberBox.Template.FindName("PART_CompactDownButton", numberBox));
                    Assert.Equal(upButton.TranslatePoint(default, popupButtons).X, downButton.TranslatePoint(default, popupButtons).X);
                    Assert.True(upButton.TranslatePoint(default, popupButtons).Y < downButton.TranslatePoint(default, popupButtons).Y);
                    Assert.True(upButton.IsEnabled);
                    upButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                    Assert.Equal(1.0, numberBox.Value);

                    numberBox.SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Hidden;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.False(popup.IsOpen);
                    Assert.Equal(Visibility.Collapsed, spinPanel.Visibility);
                    Assert.Equal(Visibility.Collapsed, indicator.Visibility);

                    numberBox.SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.False(popup.IsOpen);
                    Assert.Equal(Visibility.Visible, spinPanel.Visibility);
                    Assert.Equal(Visibility.Collapsed, indicator.Visibility);
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// The compact popup follows its field as it scrolls and closes when the field is clipped.
        /// </summary>
        [Fact]
        public Task NumberBox_CompactPopup_FollowsFieldThroughScrollAndClosesWhenClippedAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.NumberBox numberBox = new()
                {
                    SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact,
                    Width = 180,
                };
                StackPanel content = new();
                _ = content.Children.Add(new Border { Height = 80 });
                _ = content.Children.Add(numberBox);
                _ = content.Children.Add(new Border { Height = 400 });
                ScrollViewer scroller = new()
                {
                    Content = content,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
                };
                Window window = new() { Content = scroller, Width = 320, Height = 240 };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    TextBox editor = Assert.IsType<TextBox>(numberBox.Template.FindName("PART_TextBox", numberBox));
                    Border field = Assert.IsType<Border>(numberBox.Template.FindName("MainBorder", numberBox));
                    Popup popup = Assert.IsType<Popup>(numberBox.Template.FindName("PART_CompactPopup", numberBox));
                    _ = editor.Focus();
                    _ = Keyboard.Focus(editor);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.True(popup.IsOpen);

                    Point fieldBefore = field.PointToScreen(default);
                    Point popupBefore = popup.Child.PointToScreen(default);
                    DpiScale dpi = VisualTreeHelper.GetDpi(field);
                    Assert.InRange(Math.Abs(popupBefore.X - fieldBefore.X - ((field.ActualWidth - 21) * dpi.DpiScaleX)), 0, 2);
                    Assert.InRange(Math.Abs(popupBefore.Y - fieldBefore.Y + (27 * dpi.DpiScaleY)), 0, 2);
                    scroller.ScrollToVerticalOffset(30);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    Point fieldAfter = field.PointToScreen(default);
                    Point popupAfter = popup.Child.PointToScreen(default);
                    Assert.True(fieldAfter.Y < fieldBefore.Y - 10, "The field must have moved in screen coordinates.");
                    Assert.Equal(fieldAfter.Y - fieldBefore.Y, popupAfter.Y - popupBefore.Y, 2);
                    Assert.Equal(popupBefore.X - fieldBefore.X, popupAfter.X - fieldAfter.X, 2);

                    window.Left += 40;
                    window.Top += 20;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Point fieldAfterWindowMove = field.PointToScreen(default);
                    Point popupAfterWindowMove = popup.Child.PointToScreen(default);
                    Assert.InRange(Math.Abs(popupAfterWindowMove.X - popupAfter.X - (fieldAfterWindowMove.X - fieldAfter.X)), 0, 2);
                    Assert.InRange(Math.Abs(popupAfterWindowMove.Y - popupAfter.Y - (fieldAfterWindowMove.Y - fieldAfter.Y)), 0, 2);

                    scroller.ScrollToVerticalOffset(180);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    Assert.True(numberBox.TranslatePoint(default, scroller).Y + numberBox.ActualHeight <= 0);
                    Assert.False(popup.IsOpen);

                    scroller.ScrollToVerticalOffset(30);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    Assert.True(popup.IsOpen);
                    Point returnedField = field.PointToScreen(default);
                    Point returnedPopup = popup.Child.PointToScreen(default);
                    Assert.InRange(Math.Abs(returnedPopup.Y - returnedField.Y + (27 * dpi.DpiScaleY)), 0, 2);
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Unloading a focused number box closes its compact spin-button popup.
        /// </summary>
        [Fact]
        public Task NumberBox_CompactPopup_ClosesWhenFocusedControlUnloadsAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.NumberBox numberBox = new() { SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact };
                StackPanel content = new() { Children = { numberBox } };
                Window window = new() { Content = content, Width = 320, Height = 160 };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    TextBox editor = Assert.IsType<TextBox>(numberBox.Template.FindName("PART_TextBox", numberBox));
                    Popup popup = Assert.IsType<Popup>(numberBox.Template.FindName("PART_CompactPopup", numberBox));
                    _ = editor.Focus();
                    _ = Keyboard.Focus(editor);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.True(popup.IsOpen);

                    content.Children.Remove(numberBox);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.False(popup.IsOpen);
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// A custom compact popup without an explicit target follows its number box as it scrolls.
        /// </summary>
        [Fact]
        public Task NumberBox_CustomCompactPopup_WithoutPlacementTargetOpensAndFollowsScrollAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.NumberBox numberBox = new()
                {
                    Template = CreateCompactPopupTemplate(),
                    SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact,
                    Width = 180,
                    Height = 40,
                };
                StackPanel content = new();
                _ = content.Children.Add(new Border { Height = 80 });
                _ = content.Children.Add(numberBox);
                _ = content.Children.Add(new Border { Height = 400 });
                ScrollViewer scroller = new() { Content = content };
                Window window = new() { Content = scroller, Left = 200, Top = 200, Width = 320, Height = 240 };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    TextBox editor = Assert.IsType<TextBox>(numberBox.Template.FindName("PART_TextBox", numberBox));
                    Popup popup = Assert.IsType<Popup>(numberBox.Template.FindName("PART_CompactPopup", numberBox));
                    Assert.Null(popup.PlacementTarget);

                    _ = editor.Focus();
                    _ = Keyboard.Focus(editor);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.True(popup.IsOpen);

                    Point fieldBefore = numberBox.PointToScreen(default);
                    Point popupBefore = popup.Child.PointToScreen(default);
                    scroller.ScrollToVerticalOffset(25);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    Point fieldAfter = numberBox.PointToScreen(default);
                    Point popupAfter = popup.Child.PointToScreen(default);
                    Assert.True(fieldAfter.Y < fieldBefore.Y - 10);
                    Assert.InRange(Math.Abs(popupAfter.Y - popupBefore.Y - (fieldAfter.Y - fieldBefore.Y)), 0, 2);
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// A compact popup can open and follow an explicit placement target in another window.
        /// </summary>
        [Fact]
        public Task NumberBox_CustomCompactPopup_TargetInAnotherWindowOpensAndFollowsTargetAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Border externalTarget = new() { Width = 80, Height = 40, Background = Brushes.Gray };
                Window targetWindow = new() { Content = externalTarget, Left = 600, Top = 200, Width = 240, Height = 160 };
                Controls.NumberBox numberBox = new()
                {
                    Template = CreateCompactPopupTemplate(),
                    SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact,
                    Width = 180,
                    Height = 40,
                };
                Window hostWindow = new() { Content = numberBox, Left = 200, Top = 200, Width = 260, Height = 160 };
                try
                {
                    targetWindow.Show();
                    hostWindow.Show();
                    WpfTestSta.DrainDispatcher(hostWindow.Dispatcher);
                    TextBox editor = Assert.IsType<TextBox>(numberBox.Template.FindName("PART_TextBox", numberBox));
                    Popup popup = Assert.IsType<Popup>(numberBox.Template.FindName("PART_CompactPopup", numberBox));
                    popup.PlacementTarget = externalTarget;

                    _ = editor.Focus();
                    _ = Keyboard.Focus(editor);
                    WpfTestSta.DrainDispatcher(hostWindow.Dispatcher);
                    Assert.True(popup.IsOpen);

                    Point targetBefore = externalTarget.PointToScreen(default);
                    Point popupBefore = popup.Child.PointToScreen(default);
                    targetWindow.Left += 40;
                    WpfTestSta.DrainDispatcher(hostWindow.Dispatcher);
                    Point targetAfter = externalTarget.PointToScreen(default);
                    Point popupAfter = popup.Child.PointToScreen(default);
                    Assert.True(targetAfter.X > targetBefore.X + 10);
                    Assert.InRange(Math.Abs(popupAfter.X - popupBefore.X - (targetAfter.X - targetBefore.X)), 0, 2);
                }
                finally
                {
                    CloseWindowAndDrain(hostWindow);
                    CloseWindowAndDrain(targetWindow);
                }
            });
        }

        private static ControlTemplate CreateCompactPopupTemplate()
        {
            FrameworkElementFactory root = new(typeof(Grid));
            FrameworkElementFactory editor = new(typeof(TextBox)) { Name = "PART_TextBox" };
            root.AppendChild(editor);

            FrameworkElementFactory popup = new(typeof(Popup)) { Name = "PART_CompactPopup" };
            popup.SetValue(Popup.PlacementProperty, PlacementMode.Custom);
            popup.SetValue(Popup.StaysOpenProperty, value: true);
            FrameworkElementFactory surface = new(typeof(Border));
            surface.SetValue(FrameworkElement.WidthProperty, 48.0);
            surface.SetValue(FrameworkElement.HeightProperty, 88.0);
            surface.SetValue(Border.BackgroundProperty, Brushes.Gray);
            popup.AppendChild(surface);
            root.AppendChild(popup);

            return new ControlTemplate(typeof(Controls.NumberBox)) { VisualTree = root };
        }

        /// <summary>
        /// Assigning positive infinity clamps the value to the maximum.
        /// </summary>
        [Fact]
        public Task NumberBox_DirectValue_ClampsPositiveInfinityToMaximumAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.NumberBox numberBox = new()
                {
                    Minimum = 0,
                    Maximum = 5,
                    Value = double.PositiveInfinity,
                };

                Assert.Equal(5.0, numberBox.Value);
            });
        }

        /// <summary>
        /// Assigning NaN clears both the numeric value and its displayed text.
        /// </summary>
        [Fact]
        public Task NumberBox_DirectValue_NaN_ClearsTheValueAndTheTextAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                // NaN is the cleared state, not out-of-range input, so the bounds do not apply to it
                // and it survives coercion. WinUI reads NaN the same way (NumberBox.cpp:120, :463).
                // What the bounds do have to be protected from is stepping a cleared value, which
                // NumberBox_Click_OnACleared* below covers.
                Controls.NumberBox numberBox = new()
                {
                    Minimum = 0,
                    Maximum = 100,
                    Value = 42,
                };
                Assert.Equal(42.0, numberBox.Value);

                numberBox.Value = double.NaN;

                Assert.True(double.IsNaN(numberBox.Value));
                Assert.Equal(string.Empty, numberBox.Text);
            });
        }

        /// <summary>
        /// The placeholder becomes visible when the number box has no value.
        /// </summary>
        [Fact]
        public Task NumberBox_PlaceholderText_ShowsWhileTheValueIsClearedAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Window window = new();

                try
                {
                    // PlaceholderText was a declared property no template read. The cleared state is
                    // what it exists to label, so the template shows it for an empty field.
                    Controls.NumberBox numberBox = new()
                    {
                        PlaceholderText = "Quantity",
                        Value = double.NaN,
                        Width = 160,
                    };
                    window.Content = numberBox;
                    window.Width = 240;
                    window.Height = 120;
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    _ = numberBox.ApplyTemplate();
                    TextBlock placeholder = Assert.IsType<TextBlock>(numberBox.Template.FindName("PlaceholderTextBlock", numberBox));

                    Assert.Equal("Quantity", placeholder.Text);
                    Assert.Equal(Visibility.Visible, placeholder.Visibility);

                    numberBox.Value = 3;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    Assert.Equal(Visibility.Collapsed, placeholder.Visibility);
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Clearing the editor text clears the numeric value.
        /// </summary>
        [Fact]
        public Task NumberBox_EmptyText_ClearsTheValueAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                // An emptied field is the cleared state, so Value follows it to NaN rather than
                // keeping a number the field no longer shows (WinUI NumberBox.cpp:488). Nothing
                // parsed, so TryParseText still reports false.
                Controls.NumberBox numberBox = new()
                {
                    Minimum = 0,
                    Maximum = 100,
                    Value = 42,
                };
                Assert.Equal("42", numberBox.Text);

                numberBox.Text = string.Empty;

                Assert.False(numberBox.TryParseText());
                Assert.True(double.IsNaN(numberBox.Value));
            });
        }

        /// <summary>
        /// Clicking a spin button leaves a cleared number box empty.
        /// </summary>
        [Fact]
        public Task NumberBox_Click_OnAClearedValue_DoesNothingAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Window window = new();

                try
                {
                    // NaN plus SmallChange is NaN, so a cleared box cannot be stepped back into
                    // range. The spin buttons are disabled while it is cleared and the step itself
                    // is guarded, so neither the pointer nor a UIA client can strand the field.
                    Controls.NumberBox numberBox = new()
                    {
                        Minimum = 0,
                        Maximum = 100,
                        Value = double.NaN,
                        SmallChange = 1,
                        SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline,
                        Width = 160,
                    };
                    window.Content = numberBox;
                    window.Width = 240;
                    window.Height = 120;
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    _ = numberBox.ApplyTemplate();
                    RepeatButton upButton = Assert.IsType<RepeatButton>(numberBox.Template.FindName("PART_UpButton", numberBox));
                    RepeatButton downButton = Assert.IsType<RepeatButton>(numberBox.Template.FindName("PART_DownButton", numberBox));

                    Assert.False(upButton.IsEnabled, "A cleared value cannot be stepped up.");
                    Assert.False(downButton.IsEnabled, "A cleared value cannot be stepped down.");

                    AutomationPeer peer = UIElementAutomationPeer.CreatePeerForElement(upButton);
                    IInvokeProvider invoke = (IInvokeProvider)peer.GetPattern(PatternInterface.Invoke);
                    _ = Assert.Throws<ElementNotEnabledException>(invoke.Invoke);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    Assert.True(double.IsNaN(numberBox.Value));

                    numberBox.Value = 7;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    Assert.True(upButton.IsEnabled, "A number can be stepped again.");
                    Assert.True(downButton.IsEnabled, "A number can be stepped again.");
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Typing NaN follows the same rejection path as other invalid numeric input.
        /// </summary>
        [Fact]
        public Task NumberBox_TypedNaN_IsRejectedLikeAnyUnparseableTextAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                // NumberStyles.Any accepts the culture's NaN symbol, so "NaN" parses and used to
                // commit. It is not a number the bounds can place, so it is treated as text that did
                // not parse: TryParseText reports false and Value keeps what it had.
                Controls.NumberBox numberBox = new()
                {
                    Minimum = 0,
                    Maximum = 100,
                    Value = 42,
                };
                Assert.Equal(42.0, numberBox.Value);

                numberBox.Text = double.NaN.ToString(CultureInfo.CurrentCulture);

                Assert.False(numberBox.TryParseText());
                Assert.Equal(42.0, numberBox.Value);
            });
        }

        /// <summary>
        /// A NaN range bound preserves clamping at the other bound.
        /// </summary>
        [Fact]
        public Task NumberBox_NaNBound_DoesNotSwitchClampingOffAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                // Math.Max and Math.Min propagate NaN, so a NaN Minimum used to return NaN from the
                // clamp and the coercion then let every value through unclamped. A NaN bound is no
                // bound on that side, and the other side still holds.
                Controls.NumberBox numberBox = new()
                {
                    Minimum = double.NaN,
                    Maximum = 100,
                    Value = 500,
                };

                Assert.Equal(100.0, numberBox.Value);

                numberBox.Value = -500;
                Assert.Equal(-500.0, numberBox.Value);
            });
        }

        /// <summary>
        /// A reversed range is normalized before a directly assigned value is clamped.
        /// </summary>
        [Fact]
        public Task NumberBox_DirectValue_NormalizesReversedRangeBeforeClampingAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.NumberBox numberBox = new()
                {
                    Minimum = 10,
                    Maximum = 0,
                    Value = 12,
                };

                Assert.Equal(10.0, numberBox.Value);
            });
        }

        /// <summary>
        /// Clicking the increment button stops the value at the maximum.
        /// </summary>
        [Fact]
        public Task NumberBox_Click_ClampsToMaximumAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Window window = new();

                try
                {
                    Controls.NumberBox numberBox = new()
                    {
                        Minimum = 0,
                        Maximum = 5,
                        Value = 5,
                        SmallChange = 1,
                        SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline,
                        Width = 160,
                    };
                    window.Content = numberBox;
                    window.Width = 240;
                    window.Height = 120;
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    _ = numberBox.ApplyTemplate();
                    RepeatButton upButton = Assert.IsType<RepeatButton>(numberBox.Template.FindName("PART_UpButton", numberBox));

                    AutomationPeer peer = UIElementAutomationPeer.CreatePeerForElement(upButton);
                    IInvokeProvider invoke = (IInvokeProvider)peer.GetPattern(PatternInterface.Invoke);
                    invoke.Invoke();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    Assert.Equal(5.0, numberBox.Value);
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// The header supplies the accessible name of the number box.
        /// </summary>
        [Fact]
        public Task NumberBox_Header_BecomesAccessibleNameAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Window window = new();

                try
                {
                    Controls.NumberBox numberBox = new() { Header = "Quantity" };
                    window.Content = numberBox;
                    window.Width = 240;
                    window.Height = 120;
                    window.Show();
                    _ = numberBox.ApplyTemplate();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    AutomationPeer peer = UIElementAutomationPeer.CreatePeerForElement(numberBox);
                    Assert.True(
                        string.Equals("Quantity", peer.GetName(), StringComparison.Ordinal),
                        "NumberBox Header must be the accessible name when no explicit AutomationProperties.Name is set.");

                    numberBox.SetValue(AutomationProperties.NameProperty, "Explicit");
                    Assert.True(
                        string.Equals("Explicit", peer.GetName(), StringComparison.Ordinal),
                        "Explicit AutomationProperties.Name must win over Header.");
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// The range automation peer reports the control's configured large change.
        /// </summary>
        [Fact]
        public Task NumberBox_Peer_LargeChange_MatchesControlAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Window window = new();

                try
                {
                    Controls.NumberBox numberBox = new()
                    {
                        SmallChange = 1,
                        LargeChange = 10,
                        Width = 160,
                    };
                    window.Content = numberBox;
                    window.Width = 240;
                    window.Height = 120;
                    window.Show();
                    _ = numberBox.ApplyTemplate();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    AutomationPeer peer = UIElementAutomationPeer.CreatePeerForElement(numberBox);
                    IRangeValueProvider range = (IRangeValueProvider)peer.GetPattern(PatternInterface.RangeValue);

                    Assert.Equal(
                        10.0,
                        range.LargeChange,
                        0.001);
                    Assert.Equal(
                        1.0,
                        range.SmallChange,
                        0.001);
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Applying the default NumberBox style creates the editor and spin-button parts.
        /// </summary>
        [Fact]
        public Task NumberBox_DefaultStyle_LoadsPartsAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Window window = new();
                Controls.NumberBox numberBox = new() { Width = 160, Value = 3 };
                try
                {
                    window.Content = numberBox;
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    _ = numberBox.ApplyTemplate();
                    Assert.NotNull(numberBox.Template.FindName("PART_TextBox", numberBox));
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// A numeric value assigned to the number box can be read back.
        /// </summary>
        [Fact]
        public Task NumberBox_Value_RoundtripsAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.NumberBox box = new() { Value = 42.5 };
                Assert.Equal(42.5, box.Value, 0.001);
            });
        }

        /// <summary>
        /// Inline spin buttons have no visible border at rest.
        /// </summary>
        [Fact]
        public Task NumberBox_InlineSpinButtons_AreBorderlessAtRestAsync()
        {
            // WinUI 3 renders inline spin buttons as bare chevrons at rest: no border, no fill.
            // NumberBox_perf2026.xaml remaps RepeatButtonBackground / RepeatButtonBorderBrush to
            // the TextControlButton* tokens (TextBox_themeresources.xaml), where the border is
            // ControlFillColorTransparent in every state and the rest fill is transparent too.
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Window window = new();

                try
                {
                    Controls.NumberBox numberBox = new()
                    {
                        SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline,
                        Width = 160,
                    };
                    window.Content = numberBox;
                    window.Width = 240;
                    window.Height = 120;
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    _ = numberBox.ApplyTemplate();
                    RepeatButton upButton = Assert.IsType<RepeatButton>(numberBox.Template.FindName("PART_UpButton", numberBox));
                    RepeatButton downButton = Assert.IsType<RepeatButton>(numberBox.Template.FindName("PART_DownButton", numberBox));

                    BrushAssert.AssertBrushColor(upButton.BorderBrush, "ControlFillColorTransparentBrush");
                    BrushAssert.AssertBrushColor(upButton.Background, "SubtleFillColorTransparentBrush");
                    BrushAssert.AssertBrushColor(downButton.BorderBrush, "ControlFillColorTransparentBrush");
                    BrushAssert.AssertBrushColor(downButton.Background, "SubtleFillColorTransparentBrush");
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Gaining focus preserves the layout of the editor and spin buttons.
        /// </summary>
        [Fact]
        public Task NumberBox_FocusPaint_DoesNotMoveEditorOrSpinButtonsAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Window window = new();
                Button other = new() { Content = "Other" };
                Controls.NumberBox numberBox = new()
                {
                    Width = 180,
                    Value = 3,
                    MinHeight = 45,
                    Padding = new Thickness(0),
                    SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline,
                    BorderThickness = new Thickness(3),
                };

                try
                {
                    window.Content = new StackPanel { Children = { other, numberBox } };
                    window.Show();
                    _ = other.Focus();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    Border mainBorder = Assert.IsType<Border>(numberBox.Template.FindName("MainBorder", numberBox));
                    TextBox editor = Assert.IsType<TextBox>(numberBox.Template.FindName("PART_TextBox", numberBox));
                    RepeatButton upButton = Assert.IsType<RepeatButton>(numberBox.Template.FindName("PART_UpButton", numberBox));
                    Point edge = mainBorder.TransformToAncestor(window).Transform(new Point(0.5, mainBorder.ActualHeight / 2));
                    Assert.Same(mainBorder, window.InputHitTest(edge));
                    Point editorBefore = editor.TransformToAncestor(window).Transform(new Point(0, 0));
                    Point spinBefore = upButton.TransformToAncestor(window).Transform(new Point(0, 0));
                    Size editorSizeBefore = new(editor.ActualWidth, editor.ActualHeight);
                    Size spinSizeBefore = new(upButton.ActualWidth, upButton.ActualHeight);
                    double heightBefore = numberBox.ActualHeight;
                    double dpi = VisualTreeHelper.GetDpi(numberBox).DpiScaleY;
                    if (Math.Abs(dpi - 1.0) < 0.01)
                    {
                        Assert.Equal(45.0, mainBorder.ActualHeight, 0.01);
                        Assert.Equal(37.0, editor.ActualHeight, 0.01);
                        Assert.Equal(29.0, upButton.ActualHeight, 0.01);
                    }
                    else if (Math.Abs(dpi - 1.5) < 0.01)
                    {
                        Assert.Equal(45.333333, mainBorder.ActualHeight, 0.01);
                        Assert.Equal(38.666667, editor.ActualHeight, 0.01);
                        Assert.Equal(30.666667, upButton.ActualHeight, 0.01);
                    }

                    _ = editor.Focus();
                    _ = Keyboard.Focus(editor);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    Assert.True(editor.IsKeyboardFocused);
                    Assert.True(numberBox.IsKeyboardFocusWithin);
                    Assert.Equal(new Thickness(1, 1, 1, 2), mainBorder.BorderThickness);
                    Assert.Same(WpfTestSta.CurrentApplication.TryFindResource("TextControlElevationBorderFocusedBrush"), mainBorder.BorderBrush);
                    Assert.Null(numberBox.Template.FindName("FocusLine", numberBox));
                    Assert.Equal(heightBefore, numberBox.ActualHeight, 0.01);
                    Point editorAfter = editor.TransformToAncestor(window).Transform(new Point(0, 0));
                    Point spinAfter = upButton.TransformToAncestor(window).Transform(new Point(0, 0));
                    Assert.Equal(editorBefore.X, editorAfter.X, 0.01);
                    Assert.Equal(editorBefore.Y, editorAfter.Y, 0.01);
                    Assert.Equal(spinBefore.X, spinAfter.X, 0.01);
                    Assert.Equal(spinBefore.Y, spinAfter.Y, 0.01);
                    Assert.Equal(editorSizeBefore.Width, editor.ActualWidth, 0.01);
                    Assert.Equal(editorSizeBefore.Height, editor.ActualHeight, 0.01);
                    Assert.Equal(spinSizeBefore.Width, upButton.ActualWidth, 0.01);
                    Assert.Equal(spinSizeBefore.Height, upButton.ActualHeight, 0.01);
                    Assert.Same(mainBorder, window.InputHitTest(edge));

                    _ = upButton.Focus();
                    _ = Keyboard.Focus(upButton);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.True(editor.IsKeyboardFocused);
                    Assert.True(numberBox.IsKeyboardFocusWithin);
                    Assert.Equal(new Thickness(1, 1, 1, 2), mainBorder.BorderThickness);
                    AutomationPeer peer = UIElementAutomationPeer.CreatePeerForElement(upButton);
                    IInvokeProvider invoke = (IInvokeProvider)peer.GetPattern(PatternInterface.Invoke);
                    invoke.Invoke();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Equal(4.0, numberBox.Value);
                    Assert.Equal("4", editor.Text, StringComparer.Ordinal);
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// The focused border updates its brush when the theme changes.
        /// </summary>
        [Fact]
        public Task NumberBox_FocusedBorder_FollowsLiveThemeChangesAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Window window = new();
                Controls.NumberBox numberBox = new() { Width = 180, Value = 3 };
                try
                {
                    window.Content = numberBox;
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    TextBox editor = Assert.IsType<TextBox>(numberBox.Template.FindName("PART_TextBox", numberBox));
                    Border mainBorder = Assert.IsType<Border>(numberBox.Template.FindName("MainBorder", numberBox));
                    _ = editor.Focus();
                    _ = Keyboard.Focus(editor);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    foreach (ApplicationTheme theme in new[] { ApplicationTheme.Light, ApplicationTheme.Dark, ApplicationTheme.HighContrast, ApplicationTheme.Light })
                    {
                        ApplicationThemeManager.Apply(theme, WindowBackdropType.None);
                        WpfTestSta.DrainDispatcher(window.Dispatcher);
                        window.UpdateLayout();

                        Assert.True(editor.IsKeyboardFocused);
                        Thickness expected = theme is ApplicationTheme.HighContrast
                            ? new Thickness(2)
                            : new Thickness(1, 1, 1, 2);
                        Assert.Equal(expected, mainBorder.BorderThickness);
                        Assert.Same(WpfTestSta.CurrentApplication.TryFindResource("TextControlElevationBorderFocusedBrush"), mainBorder.BorderBrush);
                    }
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Disabling the number box applies the disabled text brush to its header.
        /// </summary>
        /// <param name="theme">The application theme to exercise.</param>
        [Theory]
        [InlineData(ApplicationTheme.Light)]
        [InlineData(ApplicationTheme.Dark)]
        [InlineData(ApplicationTheme.HighContrast)]
        public Task NumberBox_DisabledHeader_UsesDisabledTextRoleAsync(ApplicationTheme theme)
        {
            return WpfTestSta.RunOnStaAsync(() =>
            {
                _ = TestApp.EnsureLibraryTheme(theme);
                Window window = new() { Width = 320, Height = 180 };
                Controls.NumberBox numberBox = new()
                {
                    Header = "Disabled number",
                    IsEnabled = false,
                    Width = 200,
                };

                try
                {
                    window.Content = numberBox;
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    ContentPresenter header = Assert.IsType<ContentPresenter>(numberBox.Template.FindName("HeaderPresenter", numberBox));
                    SolidColorBrush actual = Assert.IsType<SolidColorBrush>(header.GetValue(TextElement.ForegroundProperty));
                    SolidColorBrush expected = Assert.IsType<SolidColorBrush>(WpfTestSta.CurrentApplication.TryFindResource("TextFillColorDisabledBrush"));
                    SolidColorBrush primary = Assert.IsType<SolidColorBrush>(WpfTestSta.CurrentApplication.TryFindResource("TextFillColorPrimaryBrush"));

                    Assert.Equal(expected.Color, actual.Color);
                    TextBlock indicator = Assert.IsType<TextBlock>(numberBox.Template.FindName("PopupIndicator", numberBox));
                    Assert.Equal(expected.Color, Assert.IsType<SolidColorBrush>(indicator.Foreground).Color);
                    Assert.NotEqual(primary.Color, actual.Color);
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }
    }
}
