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
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests container selection, input, and automation.
    /// </summary>
    public sealed class ItemContainerTests : IAsyncLifetime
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
        /// Updates the selected item surface when the active theme changes.
        /// </summary>
        [Fact]
        public Task SelectedSurfaceFollowsLiveThemeAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.ItemContainer container = new() { Content = "Selected item", IsSelected = true };
                Window window = new() { Content = container, Width = 220, Height = 110, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Border root = Assert.IsType<Border>(container.Template.FindName("Root", container));
                    Color light = BrushAssert.SolidColor(root.Background);
                    BrushAssert.AssertBrushColor(root.Background, "SubtleFillColorTertiaryBrush");
                    BrushAssert.AssertBrushColor(root.BorderBrush, "AccentFillColorDefaultBrush");

                    ThemeTestHelpers.ApplyStandardThemeCycle(theme =>
                    {
                        WpfTestSta.DrainDispatcher(window.Dispatcher);
                        BrushAssert.AssertBrushColor(root.Background, "SubtleFillColorTertiaryBrush");
                        BrushAssert.AssertBrushColor(root.BorderBrush, "AccentFillColorDefaultBrush");
                        if (theme is ApplicationTheme.Dark)
                        {
                            Assert.NotEqual(light, BrushAssert.SolidColor(root.Background));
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
        /// Invokes the item once through input or automation while preserving selection.
        /// </summary>
        [Fact]
        public Task InputAndAutomation_InvokeOnceWithoutChangingSelectionAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.Button child = new() { Content = "Edit" };
                Controls.ItemContainer container = new() { Content = child, IsSelected = true };
                Window window = new() { Content = container, Width = 220, Height = 110 };
                int containerInvocations = 0;
                int childInvocations = 0;
                container.Invoked += (_, _) => containerInvocations++;
                child.Click += (_, _) => childInvocations++;

                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.NotNull(container.Template);
                    InputSimulation.RaiseButtonClick(child);
                    Assert.Equal(1, childInvocations);
                    Assert.Equal(0, containerInvocations);

                    InputSimulation.RaiseKeyEvent(container, Key.Enter, Keyboard.KeyDownEvent);
                    Assert.Equal(1, containerInvocations);
                    AutomationPeer peer = Assert.IsType<AutomationPeer>(UIElementAutomationPeer.CreatePeerForElement(container), exactMatch: false);
                    Assert.Null(peer.GetPattern(PatternInterface.SelectionItem));
                    IInvokeProvider invoke = Assert.IsType<IInvokeProvider>(peer.GetPattern(PatternInterface.Invoke), exactMatch: false);
                    invoke.Invoke();
                    Assert.Equal(2, containerInvocations);
                    Assert.True(container.IsSelected);
                    Assert.False(container.IsPressed);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }
    }
}
