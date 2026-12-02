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
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;
using static Fluence.Wpf.Tests.Infrastructure.VisualTree;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests date selection and popup behavior in the calendar date picker.
    /// </summary>
    public sealed class CalendarDatePickerTests : IAsyncLifetime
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
        /// Updates native picker and calendar brushes when the active theme changes.
        /// </summary>
        [Fact]
        public Task NativePickerAndCalendarBrushesFollowLiveThemeAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                DatePicker picker = new();
                picker.SetResourceReference(FrameworkElement.StyleProperty, "FluentCalendarDatePickerStyle");
                System.Windows.Controls.Calendar calendar = new();
                calendar.SetResourceReference(FrameworkElement.StyleProperty, "FluentCalendarStyle");
                StackPanel panel = new() { Children = { picker, calendar } };
                Window window = new() { Content = panel, Width = 330, Height = 340, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    ThemeTestHelpers.ApplyStandardThemeCycle(_ =>
                    {
                        WpfTestSta.DrainDispatcher(window.Dispatcher);
                        BrushAssert.AssertBrushColor(picker.Background, "ControlFillColorDefaultBrush");
                        BrushAssert.AssertBrushColor(picker.Foreground, "TextFillColorPrimaryBrush");
                        BrushAssert.AssertBrushColor(calendar.Background, "SolidBackgroundFillColorBaseBrush");
                        BrushAssert.AssertBrushColor(calendar.Foreground, "TextFillColorPrimaryBrush");
                    });
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Applies Fluent styling to the native calendar popup and preserves the picker configuration.
        /// </summary>
        [Fact]
        public Task NativeCalendarPopupUsesFluentThemeAndPreservesConfigurationAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                DateTime selected = new(2026, 11, 20);
                DatePicker picker = new()
                {
                    DisplayDate = selected,
                    DisplayDateStart = selected.AddDays(-3),
                    DisplayDateEnd = selected.AddDays(6),
                    FirstDayOfWeek = DayOfWeek.Monday,
                    Language = XmlLanguage.GetLanguage("fr-FR"),
                    SelectedDate = selected,
                    SelectedDateFormat = DatePickerFormat.Short,
                };
                picker.BlackoutDates.Add(new CalendarDateRange(selected.AddDays(1)));
                picker.SetResourceReference(FrameworkElement.StyleProperty, "FluentCalendarDatePickerStyle");
                Window window = new() { Content = picker, Height = 140, Width = 330 };

                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    _ = picker.ApplyTemplate();
                    _ = Assert.IsType<DatePickerTextBox>(picker.Template.FindName("PART_TextBox", picker));
                    Assert.Equal(selected.ToString("d", CultureInfo.GetCultureInfo("fr-FR")), picker.Text);

                    AutomationPeer peer = UIElementAutomationPeer.CreatePeerForElement(picker);
                    IExpandCollapseProvider provider = Assert.IsType<IExpandCollapseProvider>(peer.GetPattern(PatternInterface.ExpandCollapse), exactMatch: false);
                    provider.Expand();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Popup popup = Assert.IsType<Popup>(picker.Template.FindName("PART_Popup", picker));
                    System.Windows.Controls.Calendar calendar = Assert.IsType<System.Windows.Controls.Calendar>(popup.Child);
                    Assert.True(popup.IsOpen);
                    Assert.Equal(DayOfWeek.Monday, calendar.FirstDayOfWeek);
                    Assert.Same(picker.CalendarStyle, calendar.Style);
                    Assert.Equal(selected.AddDays(-3), calendar.DisplayDateStart);
                    Assert.Equal(selected.AddDays(6), calendar.DisplayDateEnd);
                    Assert.True(calendar.BlackoutDates.Contains(selected.AddDays(1)));
                    _ = calendar.ApplyTemplate();
                    CalendarItem item = Assert.IsType<CalendarItem>(calendar.Template.FindName("PART_CalendarItem", calendar));
                    _ = item.ApplyTemplate();
                    Grid month = Assert.IsType<Grid>(item.Template.FindName("PART_MonthView", item));
                    Assert.Equal(49, month.Children.Count);

                    provider.Collapse();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.False(popup.IsOpen);
                    Assert.Equal(selected, picker.SelectedDate);
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Updates the native picker's selected date and closes the popup when a day is chosen.
        /// </summary>
        [Fact]
        public Task SelectingPopupDayUpdatesNativePickerAndClosesPopupAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                DateTime initial = new(2026, 11, 20);
                DateTime chosen = initial.AddDays(4);
                DatePicker picker = new()
                {
                    DisplayDate = initial,
                    Language = XmlLanguage.GetLanguage(CultureInfo.CurrentCulture.IetfLanguageTag),
                    SelectedDate = initial,
                    SelectedDateFormat = DatePickerFormat.Short,
                };
                picker.SetResourceReference(FrameworkElement.StyleProperty, "FluentCalendarDatePickerStyle");
                Window window = new() { Content = picker, Height = 140, Width = 330 };

                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    picker.IsDropDownOpen = true;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Popup popup = Assert.IsType<Popup>(picker.Template.FindName("PART_Popup", picker));
                    System.Windows.Controls.Calendar calendar = Assert.IsType<System.Windows.Controls.Calendar>(popup.Child);
                    _ = calendar.ApplyTemplate();
                    CalendarItem item = Assert.IsType<CalendarItem>(calendar.Template.FindName("PART_CalendarItem", calendar));
                    _ = item.ApplyTemplate();
                    Grid month = Assert.IsType<Grid>(item.Template.FindName("PART_MonthView", item));
                    CalendarDayButton day = Assert.Single(month.Children.OfType<CalendarDayButton>(),
                        button => button.DataContext is DateTime date && date == chosen);

                    day.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
                    {
                        RoutedEvent = UIElement.MouseLeftButtonDownEvent,
                    });
                    day.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
                    {
                        RoutedEvent = UIElement.MouseLeftButtonUpEvent,
                    });
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    Assert.Equal(chosen, picker.SelectedDate);
                    Assert.Equal(chosen.ToString("d", CultureInfo.CurrentCulture), picker.Text);
                    DatePickerTextBox editor = Assert.IsType<DatePickerTextBox>(picker.Template.FindName("PART_TextBox", picker));
                    _ = editor.ApplyTemplate();
                    ScrollViewer contentHost = Assert.IsType<ScrollViewer>(editor.Template.FindName("PART_ContentHost", editor));
                    Assert.NotNull(FindVisualChildByTypeName(contentHost, "TextBoxView"));
                    Assert.False(picker.IsDropDownOpen);
                    Assert.False(popup.IsOpen);
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Keeps the available periods visible while navigating years in the popup.
        /// </summary>
        [Fact]
        public Task PopupYearNavigationKeepsPeriodChoicesVisibleAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                DatePicker picker = new() { DisplayDate = new DateTime(2026, 11, 20) };
                picker.SetResourceReference(FrameworkElement.StyleProperty, "FluentCalendarDatePickerStyle");
                Window window = new() { Content = picker, Height = 140, Width = 330 };

                try
                {
                    window.Show();
                    picker.IsDropDownOpen = true;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Popup popup = Assert.IsType<Popup>(picker.Template.FindName("PART_Popup", picker));
                    System.Windows.Controls.Calendar calendar = Assert.IsType<System.Windows.Controls.Calendar>(popup.Child);
                    CalendarItem item = Assert.IsType<CalendarItem>(calendar.Template.FindName("PART_CalendarItem", calendar));
                    Button header = Assert.IsType<Button>(item.Template.FindName("PART_HeaderButton", item));
                    Grid month = Assert.IsType<Grid>(item.Template.FindName("PART_MonthView", item));
                    Grid year = Assert.IsType<Grid>(item.Template.FindName("PART_YearView", item));
                    double monthHeight = item.ActualHeight;

                    InputSimulation.RaiseButtonClick(header);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    Assert.Equal(CalendarMode.Year, calendar.DisplayMode);
                    Assert.NotEqual(Visibility.Visible, month.Visibility);
                    Assert.Equal(Visibility.Visible, year.Visibility);
                    Assert.Contains(year.Children.OfType<CalendarButton>(), static button => button.DataContext is DateTime);

                    InputSimulation.RaiseButtonClick(header);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Equal(CalendarMode.Decade, calendar.DisplayMode);
                    Assert.NotEqual(Visibility.Visible, month.Visibility);
                    Assert.Equal(Visibility.Visible, year.Visibility);
                    Assert.Contains(year.Children.OfType<CalendarButton>(), static button => button.DataContext is DateTime);
                    Assert.Equal(monthHeight, item.ActualHeight, precision: 2);

                    InputSimulation.RaiseButtonClick(header);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Equal(CalendarMode.Decade, calendar.DisplayMode);
                    Assert.Equal(monthHeight, item.ActualHeight, precision: 2);

                    calendar.DisplayMode = CalendarMode.Month;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Equal(Visibility.Visible, month.Visibility);
                    Assert.Equal(monthHeight, item.ActualHeight, precision: 2);
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Updates the visible date from the keyboard and closes the calendar on Enter.
        /// </summary>
        [Fact]
        public Task KeyboardSelectionUpdatesVisibleDateAndClosesOnEnterAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                DateTime initial = new(2026, 11, 20);
                DatePicker picker = new()
                {
                    DisplayDate = initial,
                    Language = XmlLanguage.GetLanguage(CultureInfo.CurrentCulture.IetfLanguageTag),
                    SelectedDate = initial,
                    SelectedDateFormat = DatePickerFormat.Short,
                };
                picker.SetResourceReference(FrameworkElement.StyleProperty, "FluentCalendarDatePickerStyle");
                Window window = new() { Content = picker, Height = 140, Width = 330 };

                try
                {
                    window.Show();
                    picker.IsDropDownOpen = true;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Popup popup = Assert.IsType<Popup>(picker.Template.FindName("PART_Popup", picker));
                    System.Windows.Controls.Calendar calendar = Assert.IsType<System.Windows.Controls.Calendar>(popup.Child);
                    CalendarItem item = Assert.IsType<CalendarItem>(calendar.Template.FindName("PART_CalendarItem", calendar));
                    Grid month = Assert.IsType<Grid>(item.Template.FindName("PART_MonthView", item));
                    CalendarDayButton initialDay = Assert.Single(month.Children.OfType<CalendarDayButton>(),
                        button => button.DataContext is DateTime date && date == initial);

                    InputSimulation.RaiseKeyEvent(initialDay, Key.Right, UIElement.KeyDownEvent);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    DateTime chosen = initial.AddDays(1);
                    Assert.Equal(chosen, picker.SelectedDate);
                    CalendarDayButton chosenDay = Assert.Single(month.Children.OfType<CalendarDayButton>(),
                        button => button.DataContext is DateTime date && date == chosen);
                    InputSimulation.RaiseKeyEvent(chosenDay, Key.Enter, UIElement.PreviewKeyDownEvent);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    DatePickerTextBox editor = Assert.IsType<DatePickerTextBox>(picker.Template.FindName("PART_TextBox", picker));
                    ScrollViewer contentHost = Assert.IsType<ScrollViewer>(editor.Template.FindName("PART_ContentHost", editor));
                    Assert.NotNull(FindVisualChildByTypeName(contentHost, "TextBoxView"));
                    Assert.Equal(chosen.ToString("d", CultureInfo.CurrentCulture), picker.Text);
                    Assert.False(picker.IsDropDownOpen);
                    Assert.False(popup.IsOpen);
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }
    }
}
