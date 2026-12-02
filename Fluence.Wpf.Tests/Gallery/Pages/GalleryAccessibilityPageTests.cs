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
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Fluence.Wpf.Demo.Pages;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Gallery.Pages
{
    /// <summary>
    /// Covers <see cref="GalleryAccessibilityPage"/>.
    /// </summary>
    public sealed class GalleryAccessibilityPageTests : IAsyncLifetime
    {
        /// <inheritdoc/>
        public ValueTask InitializeAsync()
        {
            return new ValueTask(WpfTestSta.RunOnStaAsync(static () => _ = TestApp.EnsureDemoTheme()));
        }

        /// <inheritdoc/>
        public ValueTask DisposeAsync()
        {
            return default;
        }

        /// <summary>
        /// The Accessibility page presents keyboard, focus and High Contrast guidance without sample cards.
        /// </summary>
        [Fact]
        public Task GalleryAccessibilityPage_ShowsGuidanceWithoutSampleCardsAsync()
        {
            return DemoTestHost.RunDemoPageTestAsync(static () => new GalleryAccessibilityPage(), static window =>
            {
                Assert.Empty(DemoTestHost.FindVisualChildren<DemoSampleControl>(window));
                StackPanel topics = Assert.IsType<StackPanel>(DemoTestHost.FindByName<StackPanel>(window, "AccessibilityTopics"), exactMatch: false);
                string[] topicText = [.. topics.Children.OfType<TextBlock>().Select(static text => text.Text)];
                Assert.Contains("Keyboard and focus", topicText, StringComparer.Ordinal);
                Assert.Contains("High contrast", topicText, StringComparer.Ordinal);
                Assert.Contains("Screen reader support", topicText, StringComparer.Ordinal);
                Assert.Contains("Right-to-left layout", topicText, StringComparer.Ordinal);
                Assert.Contains(topicText, static text => text.Contains("InfoBars in Status", StringComparison.Ordinal));
                Assert.Contains(topicText, static text => text.Contains("High Contrast tab in Colors", StringComparison.Ordinal));
            });
        }

        /// <summary>
        /// The Accessibility header links to the accessibility guidance in the controls documentation.
        /// </summary>
        [Fact]
        public Task GalleryAccessibilityPage_RetainsDocumentationAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                GalleryAccessibilityPage page = new();
                GalleryPageHeader header = Assert.IsType<GalleryPageHeader>(page.FindName("AccessibilityHeader"));
                Assert.Equal("Accessibility", header.Title, StringComparer.Ordinal);
                Controls.DropDownButton documentation = Assert.IsType<Controls.DropDownButton>(header.FindName("DocsDropDownButton"), exactMatch: false);
                Assert.Equal(Visibility.Visible, documentation.Visibility);
                Controls.HyperlinkButton link = Assert.IsType<Controls.HyperlinkButton>(header.FindName("DocsLink"), exactMatch: false);
                Assert.Equal("https://fluencewpf.com/docs/controls#accessibility-and-extensibility", header.DocumentationUri?.AbsoluteUri, StringComparer.Ordinal);
                Assert.Equal(header.DocumentationUri, link.NavigateUri);
            });
        }
    }
}
