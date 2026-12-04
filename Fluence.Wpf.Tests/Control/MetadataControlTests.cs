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
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests display and activation of metadata items.
    /// </summary>
    public sealed class MetadataControlTests : IAsyncLifetime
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
        /// Updates metadata foregrounds when the active theme changes.
        /// </summary>
        [Fact]
        public Task LiveForegroundFollowsThemeAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.MetadataControl control = new();
                Window window = new() { Content = control, Width = 320, Height = 180, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    System.Windows.Media.Color light = BrushAssert.SolidColor(control.Foreground);
                    ThemeTestHelpers.ApplyStandardThemeCycle(theme =>
                    {
                        WpfTestSta.DrainDispatcher(window.Dispatcher);
                        BrushAssert.AssertBrushColor(control.Foreground, "TextFillColorSecondaryBrush");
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
        /// Rebuilds metadata labels and links when the item collection changes.
        /// </summary>
        [Fact]
        public Task RebuildsLabelsAndLinksFromLiveItemsAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                RoutedCommand command = new();
                Controls.MetadataItem owner = new()
                {
                    Label = "Dana",
                    AccessibleLabel = "Owner Dana",
                    Command = command,
                    CommandParameter = 17,
                };
                Controls.MetadataItem retired = new() { Label = "Draft" };
                ObservableCollection<Controls.MetadataItem> items = [retired, new(), owner];
                Controls.MetadataControl metadata = new() { ItemsSource = items };
                object? opened = null;
                _ = metadata.CommandBindings.Add(new CommandBinding(command, (_, args) => opened = args.Parameter));
                Border host = new() { Child = metadata, Width = 185, Height = 200 };
                Window window = new() { Content = host, Width = 240, Height = 280, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    TextBlock line = Assert.IsType<TextBlock>(metadata.Template.FindName("PART_Text", metadata));
                    Assert.Equal(3, line.Inlines.Count);
                    Assert.Equal(TextWrapping.Wrap, line.TextWrapping);
                    Hyperlink link = Assert.IsType<Hyperlink>(line.Inlines.LastInline);
                    Assert.Same(command, link.Command);
                    Assert.Same(metadata, link.CommandTarget);
                    Assert.True(link.IsEnabled);
                    command.Execute(link.CommandParameter, link.CommandTarget);
                    Assert.Equal(17, opened);
                    Assert.Equal(17, link.CommandParameter);
                    Assert.Equal("Owner Dana", AutomationProperties.GetName(link));

                    AutomationPeer peer = Assert.IsType<AutomationPeer>(UIElementAutomationPeer.CreatePeerForElement(metadata), exactMatch: false);
                    Assert.Equal("Draft, Owner Dana", peer.GetName());
                    AutomationProperties.SetName(metadata, "Document metadata");
                    Assert.Equal("Document metadata", peer.GetName());

                    _ = items.Remove(retired);
                    owner.Label = "Lee";
                    _ = Assert.IsType<Hyperlink>(Assert.Single(line.Inlines.Cast<Inline>()));
                    Assert.Equal("Lee", Assert.IsType<Run>(Assert.IsType<Hyperlink>(line.Inlines.FirstInline).Inlines.FirstInline).Text);
                    retired.Label = "Ignored";
                    _ = Assert.Single(line.Inlines.Cast<Inline>());
                    items.Clear();
                    Assert.Empty(line.Inlines.Cast<Inline>());
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }
    }
}
