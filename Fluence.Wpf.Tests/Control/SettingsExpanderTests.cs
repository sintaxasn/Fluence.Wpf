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
using System.Collections.ObjectModel;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests expanding and collapsing a group of settings.
    /// </summary>
    public sealed class SettingsExpanderTests : IAsyncLifetime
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
        /// The settings expander description follows the theme's text brush.
        /// </summary>
        [Fact]
        public Task DescriptionBrushFollowsLiveThemeAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.SettingsExpander group = new() { Header = "Options", Description = "Details" };
                Window window = new() { Content = group, Width = 280, Height = 160, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    TextBlock description = Assert.Single(WpfTestSta.FindVisualDescendants<TextBlock>(group), static text => string.Equals(text.Text, "Details", StringComparison.Ordinal));
                    ThemeTestHelpers.ApplyStandardThemeCycle(_ =>
                    {
                        WpfTestSta.DrainDispatcher(window.Dispatcher);
                        BrushAssert.AssertBrushColor(description.Foreground, "TextFillColorSecondaryBrush");
                    });
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Pressing the header styles its settings surface independently of a nested expander.
        /// </summary>
        [Fact]
        public Task HeaderPressStylesTheSettingsSurfaceAndKeepsNestedExpanderIndependentAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.Expander nested = new() { Header = "Nested options" };
                Controls.SettingsExpander group = new()
                {
                    Header = "Options",
                    ExpandDirection = ExpandDirection.Up,
                    IsExpanded = true,
                    Content = nested,
                };
                Window window = new() { Content = group, Width = 360, Height = 280, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    ToggleButton header = Assert.IsType<ToggleButton>(group.Template.FindName("PART_ToggleButton", group));
                    ToggleButton nestedHeader = Assert.IsType<ToggleButton>(nested.Template.FindName("PART_ToggleButton", nested));
                    Border surface = Assert.IsType<Border>(header.Template.FindName("HeaderBorder", header));
                    Border nestedSurface = Assert.IsType<Border>(nestedHeader.Template.FindName("HeaderBorder", nestedHeader));
                    Border nestedChevron = Assert.IsType<Border>(nestedHeader.Template.FindName("ChevronPlate", nestedHeader));
                    PropertyInfo isPressed = Assert.IsType<PropertyInfo>(typeof(ButtonBase).GetProperty(nameof(ButtonBase.IsPressed)), exactMatch: false);

                    ThemeTestHelpers.ApplyStandardThemeCycle(_ =>
                    {
                        WpfTestSta.DrainDispatcher(window.Dispatcher);
                        BrushAssert.AssertBrushColor(surface.Background, "CardBackgroundFillColorDefaultBrush");
                        isPressed.SetValue(header, value: true);
                        BrushAssert.AssertBrushColor(surface.Background, "ControlFillColorTertiaryBrush");
                        isPressed.SetValue(header, value: false);
                        BrushAssert.AssertBrushColor(surface.Background, "CardBackgroundFillColorDefaultBrush");
                    });

                    isPressed.SetValue(nestedHeader, value: true);
                    BrushAssert.AssertBrushColor(nestedSurface.Background, "CardBackgroundFillColorDefaultBrush");
                    BrushAssert.AssertBrushColor(nestedChevron.Background, "SubtleFillColorTertiaryBrush");
                    isPressed.SetValue(nestedHeader, value: false);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// The disclosure control reports its expanded state and follows collection changes.
        /// </summary>
        [Fact]
        public Task NativeDisclosureReportsStateAndTracksCollectionAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                ObservableCollection<string> items = ["Downloads"];
                Controls.SettingsExpander group = new() { Header = "Options", ItemsSource = items };
                Window window = new() { Content = group, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    ExpanderAutomationPeer peer = new(group);
                    IExpandCollapseProvider disclosure = Assert.IsType<IExpandCollapseProvider>(peer.GetPattern(PatternInterface.ExpandCollapse), exactMatch: false);
                    Assert.Equal(ExpandCollapseState.Collapsed, disclosure.ExpandCollapseState);
                    disclosure.Expand();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    ItemsControl itemsControl = Assert.Single(WpfTestSta.FindVisualDescendants<ItemsControl>(group));
                    _ = Assert.Single(itemsControl.Items);
                    items.Add("Updates");
                    Assert.Equal(2, itemsControl.Items.Count);
                    disclosure.Collapse();
                    Assert.Equal(ExpandCollapseState.Collapsed, disclosure.ExpandCollapseState);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// The settings expander displays its content when no items source is supplied.
        /// </summary>
        [Fact]
        public Task NativeContentRemainsVisibleWithoutItemsSourceAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                TextBlock body = new() { Text = "Inline setting content" };
                Controls.SettingsExpander group = new() { Header = "Options", IsExpanded = true, Content = body };
                Window window = new() { Content = group, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Contains(body, WpfTestSta.FindVisualDescendants<TextBlock>(group));
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }
    }
}
