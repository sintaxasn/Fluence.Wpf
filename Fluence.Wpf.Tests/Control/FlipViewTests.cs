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

using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests item selection, navigation, and automation in the flip view.
    /// </summary>
    public sealed class FlipViewTests : IAsyncLifetime
    {
        private static readonly string[] ReplacementItems = ["Replacement"];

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
        /// Updates the flip view foreground when the active theme changes.
        /// </summary>
        [Fact]
        public Task LiveForegroundFollowsThemeAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.FlipView control = new();
                Window window = new() { Content = control, Width = 320, Height = 180, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    System.Windows.Media.Color light = BrushAssert.SolidColor(control.Foreground);
                    ThemeTestHelpers.ApplyStandardThemeCycle(theme =>
                    {
                        WpfTestSta.DrainDispatcher(window.Dispatcher);
                        BrushAssert.AssertBrushColor(control.Foreground, "TextFillColorPrimaryBrush");
                        if (theme is ApplicationTheme.Dark)
                        {
                            Assert.NotEqual(light, BrushAssert.SolidColor(control.Foreground));
                        }
                    });
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Exposes only the displayed page and paging buttons to automation clients.
        /// </summary>
        [Fact]
        public Task AutomationExposesOnlyTheDisplayedPageAndPagingButtonsAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.Button first = new() { Content = "Open first" };
                Controls.Button second = new() { Content = "Open second" };
                Controls.FlipView view = new() { Items = { first, second } };
                Window window = new() { Content = view, ShowActivated = false };

                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    AutomationPeer peer = UIElementAutomationPeer.CreatePeerForElement(view);
                    Assert.Collection(peer.GetChildren(),
                        static child => AssertPageAndButton(child, "Open first"),
                        static child => Assert.Equal("Previous page", child.GetName()),
                        static child => Assert.Equal("Next page", child.GetName()));

                    view.SelectedIndex = 1;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Collection(peer.GetChildren(),
                        static child => AssertPageAndButton(child, "Open second"),
                        static child => Assert.Equal("Previous page", child.GetName()),
                        static child => Assert.Equal("Next page", child.GetName()));
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Displays only the selected page and disables paging actions at their respective boundaries.
        /// </summary>
        [Fact]
        public Task TemplateShowsOnlySelectionAndDisablesBoundaryActionsAsync()
        {
            return WpfTestSta.RunOnStaAsync(static async () =>
            {
                ObservableCollection<string> pages = ["One", "Two", "Three"];
                Controls.FlipView view = new() { ItemsSource = pages };
                Window window = new() { Content = view, Width = 260, Height = 140 };

                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();
                    Assert.NotNull(await WpfTestSta.ConnectAutomationRootAsync(window).ConfigureAwait(true));
                    ButtonBase previous = Assert.IsType<ButtonBase>(view.Template.FindName("PART_PreviousButton", view), exactMatch: false);
                    ButtonBase next = Assert.IsType<ButtonBase>(view.Template.FindName("PART_NextButton", view), exactMatch: false);
                    ContentPresenter content = Assert.IsType<ContentPresenter>(view.Template.FindName("PART_ContentPresenter", view));
                    Assert.Equal("One", content.Content);
                    Assert.False(previous.IsEnabled);
                    Assert.True(next.IsEnabled);

                    InputSimulation.RaiseButtonClick(next);
                    Assert.Equal(1, view.SelectedIndex);
                    Assert.Equal("Two", content.Content);
                    Assert.Equal(1.0, content.Opacity);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    AutomationPeer peer = Assert.IsType<AutomationPeer>(UIElementAutomationPeer.CreatePeerForElement(view), exactMatch: false);
                    ISelectionProvider selection = Assert.IsType<ISelectionProvider>(peer.GetPattern(PatternInterface.Selection), exactMatch: false);
                    Assert.False(selection.CanSelectMultiple);
                    AssertVisibleSelection(peer, selection, "Two");

                    view.FlowDirection = FlowDirection.RightToLeft;
                    InputSimulation.RaiseKeyEvent(view, Key.Left, Keyboard.KeyDownEvent);
                    Assert.Equal("Three", content.Content);
                    Assert.False(next.IsEnabled);
                    Assert.True(previous.IsEnabled);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    AssertVisibleSelection(peer, selection, "Three");

                    view.ItemsSource = ReplacementItems;
                    Assert.Equal(0, view.SelectedIndex);
                    Assert.Equal("Replacement", content.Content);
                    Assert.False(previous.IsEnabled);
                    Assert.False(next.IsEnabled);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        private static void AssertPageAndButton(AutomationPeer peer, string name)
        {
            Assert.Equal(AutomationControlType.ListItem, peer.GetAutomationControlType());
            Assert.Equal(name, peer.GetName());
            AutomationPeer button = Assert.Single(peer.GetChildren() ?? [], static child => child.GetAutomationControlType() is AutomationControlType.Button);
            Assert.Equal(name, button.GetName());
        }

        private static void AssertVisibleSelection(AutomationPeer peer, ISelectionProvider selection, string name)
        {
            AutomationPeer page = Assert.Single(peer.GetChildren(), static child => child.GetAutomationControlType() is AutomationControlType.ListItem);
            Assert.Equal(name, page.GetName());
            Assert.True(page.GetBoundingRectangle().Width > 0.0);
            ISelectionItemProvider selectedPage = Assert.IsType<ISelectionItemProvider>(page.GetPattern(PatternInterface.SelectionItem), exactMatch: false);
            Assert.True(selectedPage.IsSelected);

            IRawElementProviderFragment provider = Assert.IsType<IRawElementProviderFragment>(Assert.Single(selection.GetSelection()), exactMatch: false);
            Assert.Equal(page.GetBoundingRectangle(), provider.BoundingRectangle);
        }
    }
}
