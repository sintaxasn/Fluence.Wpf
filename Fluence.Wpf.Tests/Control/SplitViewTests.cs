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
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Fluence.Wpf.Helpers;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests pane layout, light dismissal, and focus restoration.
    /// </summary>
    public sealed class SplitViewTests : IAsyncLifetime
    {
        private static readonly string[] AppleSuggestions = ["Apple"];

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
        /// The pane background follows the active theme.
        /// </summary>
        [Fact]
        public Task LivePaneBackgroundFollowsThemeAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.SplitView control = new();
                Window window = new() { Content = control, Width = 320, Height = 180, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Color light = BrushAssert.SolidColor(control.PaneBackground);
                    ThemeTestHelpers.ApplyStandardThemeCycle(theme =>
                    {
                        WpfTestSta.DrainDispatcher(window.Dispatcher);
                        BrushAssert.AssertBrushColor(control.PaneBackground, "SolidBackgroundFillColorSecondaryBrush");
                        if (theme is ApplicationTheme.Dark)
                        {
                            Assert.NotEqual(light, BrushAssert.SolidColor(control.PaneBackground));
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
        /// Each split view mode reserves its corresponding pane space.
        /// </summary>
        [Fact]
        public Task ModesReserveOnlyTheirOwnSpaceAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                bool? previousMotion = MotionHelper.OverrideIsMotionEnabled;
                MotionHelper.OverrideIsMotionEnabled = false;
                Controls.SplitView split = new() { OpenPaneLength = 150.0, CompactPaneLength = 32.0 };
                Window window = new() { Content = split, Width = 240, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    split.DisplayMode = SplitViewDisplayMode.CompactOverlay;
                    Assert.Equal(32.0, split.PaneWidth);
                    split.IsPaneOpen = true;
                    Assert.Equal(150.0, split.PaneWidth);
                    Assert.Equal(32.0, split.ContentMargin.Left);
                    Assert.True(split.IsDismissOverlayVisible);
                    split.DisplayMode = SplitViewDisplayMode.Inline;
                    split.PanePlacement = SplitViewPanePlacement.Right;
                    Assert.Equal(150.0, split.ContentMargin.Right);
                    Assert.False(split.IsDismissOverlayVisible);
                    split.IsPaneOpen = false;
                    Assert.Equal(0.0, split.PaneWidth);
                }
                finally
                {
                    MotionHelper.OverrideIsMotionEnabled = previousMotion;
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// The compact overlay reveals from its fixed edge.
        /// </summary>
        /// <param name="placement">The position of the split-view pane.</param>
        [Theory]
        [InlineData(SplitViewPanePlacement.Left)]
        [InlineData(SplitViewPanePlacement.Right)]
        public Task CompactOverlayRevealsFromItsStationaryEdgeAsync(SplitViewPanePlacement placement)
        {
            return WpfTestSta.RunOnStaAsync(async () =>
            {
                bool? previousMotion = MotionHelper.OverrideIsMotionEnabled;
                MotionHelper.OverrideIsMotionEnabled = true;
                bool onLeft = placement is SplitViewPanePlacement.Left;
                Border edgeItem = new() { Width = 20.0, HorizontalAlignment = onLeft ? HorizontalAlignment.Left : HorizontalAlignment.Right };
                Controls.SplitView split = new()
                {
                    Width = 200.0,
                    DisplayMode = SplitViewDisplayMode.CompactOverlay,
                    PanePlacement = placement,
                    OpenPaneLength = 240.0,
                    CompactPaneLength = 32.0,
                    Pane = edgeItem,
                };
                Window window = new() { Content = split, Width = 320.0, Height = 200.0, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Border pane = Assert.IsType<Border>(split.Template.FindName("PART_Pane", split));
                    RectangleGeometry clip = Assert.IsType<RectangleGeometry>(pane.Clip);
                    TranslateTransform offset = Assert.IsType<TranslateTransform>(pane.RenderTransform);
                    Point closedItemPosition = edgeItem.TranslatePoint(new Point(), split);
                    Assert.Equal(new Rect(0.0, 0.0, 32.0, split.ActualHeight), clip.Rect);
                    Assert.Equal(32.0, pane.ActualWidth);

                    split.IsPaneOpen = true;
                    Assert.Equal(new Rect(onLeft ? 0.0 : 168.0, 0.0, 32.0, split.ActualHeight), clip.Rect);
                    Assert.True(clip.HasAnimatedProperties);
                    Assert.False(offset.HasAnimatedProperties);
                    Assert.Equal(closedItemPosition, edgeItem.TranslatePoint(new Point(), split));

                    Assert.True(await DispatcherWaits.WaitUntilAsync(window.Dispatcher, 2000,
                        () => !clip.HasAnimatedProperties).ConfigureAwait(true));
                    Assert.Equal(new Rect(0.0, 0.0, 200.0, split.ActualHeight), clip.Rect);
                    Assert.Equal(200.0, pane.ActualWidth);
                    Assert.Equal(closedItemPosition, edgeItem.TranslatePoint(new Point(), split));
                    Assert.Equal(32.0, onLeft ? split.ContentMargin.Left : split.ContentMargin.Right);
                }
                finally
                {
                    MotionHelper.OverrideIsMotionEnabled = previousMotion;
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// A compact overlay clears an interrupted reveal and honors reduced motion.
        /// </summary>
        [Fact]
        public Task CompactOverlayClearsInterruptedRevealAndRespectsReducedMotionAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                bool? previousMotion = MotionHelper.OverrideIsMotionEnabled;
                MotionHelper.OverrideIsMotionEnabled = true;
                Controls.SplitView split = new()
                {
                    Width = 200.0,
                    DisplayMode = SplitViewDisplayMode.CompactOverlay,
                    PanePlacement = SplitViewPanePlacement.Right,
                    OpenPaneLength = 240.0,
                    CompactPaneLength = 32.0,
                };
                Window window = new() { Content = split, Width = 320.0, Height = 200.0, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Border pane = Assert.IsType<Border>(split.Template.FindName("PART_Pane", split));
                    RectangleGeometry clip = Assert.IsType<RectangleGeometry>(pane.Clip);

                    split.IsPaneOpen = true;
                    Assert.True(clip.HasAnimatedProperties);
                    SeekPropertyClock<RectAnimationUsingKeyFrames>(clip, RectangleGeometry.RectProperty, 60);
                    Rect beforeClose = clip.Rect;
                    Assert.True(beforeClose.Width is > 45.0 and < 190.0);
                    split.IsPaneOpen = false;
                    Assert.True(clip.HasAnimatedProperties);
                    Assert.InRange(Math.Abs(clip.Rect.Width - beforeClose.Width), 0.0, 2.0);
                    Assert.InRange(Math.Abs(clip.Rect.X - beforeClose.X), 0.0, 2.0);
                    SeekPropertyClock<RectAnimationUsingKeyFrames>(clip, RectangleGeometry.RectProperty, 50);
                    Rect beforeReopen = clip.Rect;
                    Assert.True(beforeReopen.Width < beforeClose.Width - 4.0 && beforeReopen.Width > 32.0);
                    split.IsPaneOpen = true;
                    Assert.InRange(Math.Abs(clip.Rect.Width - beforeReopen.Width), 0.0, 2.0);
                    Assert.InRange(Math.Abs(clip.Rect.X - beforeReopen.X), 0.0, 2.0);

                    split.Width = 100.0;
                    split.UpdateLayout();
                    Assert.False(clip.HasAnimatedProperties);
                    Assert.Equal(new Rect(0.0, 0.0, 100.0, split.ActualHeight), clip.Rect);

                    split.IsPaneOpen = false;
                    Assert.True(clip.HasAnimatedProperties);
                    MotionHelper.OverrideIsMotionEnabled = false;
                    split.IsPaneOpen = true;
                    Assert.False(clip.HasAnimatedProperties);
                    Assert.Equal(new Rect(0.0, 0.0, 100.0, split.ActualHeight), clip.Rect);

                    MotionHelper.OverrideIsMotionEnabled = true;
                    split.IsPaneOpen = false;
                    split.IsPaneOpen = true;
                    Assert.True(clip.HasAnimatedProperties);
                    // Keep the pane part but omit the optional reveal clip. Closing must
                    // settle immediately rather than retaining the open width forever.
                    FrameworkElementFactory partialPane = new(typeof(Border)) { Name = "PART_Pane" };
                    split.Template = new ControlTemplate(typeof(Controls.SplitView))
                    {
                        VisualTree = partialPane,
                    };
                    _ = split.ApplyTemplate();
                    split.UpdateLayout();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.False(clip.HasAnimatedProperties);
                    Border replacementPane = Assert.IsType<Border>(split.Template.FindName("PART_Pane", split));
                    Assert.Null(replacementPane.Clip);
                }
                finally
                {
                    MotionHelper.OverrideIsMotionEnabled = previousMotion;
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// A template without a reveal clip settles the pane in its requested state immediately.
        /// </summary>
        [Fact]
        public Task MissingRevealClipTemplateSettlesPaneStateImmediatelyAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                FrameworkElementFactory pane = new(typeof(Border)) { Name = "PART_Pane" };
                Controls.SplitView split = new()
                {
                    Width = 100.0,
                    DisplayMode = SplitViewDisplayMode.CompactOverlay,
                    OpenPaneLength = 240.0,
                    CompactPaneLength = 32.0,
                    Template = new ControlTemplate(typeof(Controls.SplitView)) { VisualTree = pane },
                };
                Window window = new() { Content = split, Width = 320.0, Height = 200.0, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Null(Assert.IsType<Border>(split.Template.FindName("PART_Pane", split)).Clip);
                    Assert.Equal(32.0, split.PaneWidth);
                    split.IsPaneOpen = true;
                    Assert.Equal(100.0, split.PaneWidth);
                    split.IsPaneOpen = false;
                    Assert.Equal(32.0, split.PaneWidth);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Closing the pane animates to the closed position in every split view mode.
        /// </summary>
        /// <param name="mode">The control mode under test.</param>
        [Theory]
        [InlineData(SplitViewDisplayMode.Overlay)]
        [InlineData(SplitViewDisplayMode.Inline)]
        [InlineData(SplitViewDisplayMode.CompactOverlay)]
        [InlineData(SplitViewDisplayMode.CompactInline)]
        public Task ClosingPaneAnimatesThenSettlesInEveryModeAsync(SplitViewDisplayMode mode)
        {
            return WpfTestSta.RunOnStaAsync(async () =>
            {
                bool? previousMotion = MotionHelper.OverrideIsMotionEnabled;
                MotionHelper.OverrideIsMotionEnabled = true;
                Controls.SplitView split = new()
                {
                    DisplayMode = mode,
                    IsPaneOpen = true,
                    OpenPaneLength = 200.0,
                    CompactPaneLength = 32.0,
                };
                Window window = new() { Content = split, Width = 320.0, Height = 200.0, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Border pane = Assert.IsType<Border>(split.Template.FindName("PART_Pane", split));
                    RectangleGeometry clip = Assert.IsType<RectangleGeometry>(pane.Clip);
                    split.IsPaneOpen = false;
                    Assert.True(clip.HasAnimatedProperties);
                    Assert.Equal(Visibility.Visible, pane.Visibility);
                    Assert.True(await DispatcherWaits.WaitUntilAsync(window.Dispatcher, 3000,
                        () => !clip.HasAnimatedProperties).ConfigureAwait(true));
                    Assert.Equal(mode is SplitViewDisplayMode.CompactInline or SplitViewDisplayMode.CompactOverlay ? 32.0 : 0.0,
                        split.PaneWidth);

                    MotionHelper.OverrideIsMotionEnabled = false;
                    split.IsPaneOpen = true;
                    split.IsPaneOpen = false;
                    Assert.False(clip.HasAnimatedProperties);
                }
                finally
                {
                    MotionHelper.OverrideIsMotionEnabled = previousMotion;
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Reversing an overlay transition continues from the pane's current translation.
        /// </summary>
        /// <param name="placement">The position of the split-view pane.</param>
        [Theory]
        [InlineData(SplitViewPanePlacement.Left)]
        [InlineData(SplitViewPanePlacement.Right)]
        public Task OverlayReversesPaneTranslationWithoutJumpingAsync(SplitViewPanePlacement placement)
        {
            return WpfTestSta.RunOnStaAsync(() =>
            {
                bool? previousMotion = MotionHelper.OverrideIsMotionEnabled;
                MotionHelper.OverrideIsMotionEnabled = true;
                Controls.SplitView split = new()
                {
                    PanePlacement = placement,
                    OpenPaneLength = 200.0,
                    Pane = new TextBlock { Text = "Navigation pane" },
                    Content = new TextBlock { Text = "Page content" },
                };
                Window window = new() { Content = split, Width = 320.0, Height = 200.0, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Border pane = Assert.IsType<Border>(split.Template.FindName("PART_Pane", split));
                    TranslateTransform offset = Assert.IsType<TranslateTransform>(pane.RenderTransform);

                    split.IsPaneOpen = true;
                    Assert.InRange(Math.Abs(offset.X), 199.0, 201.0);
                    SeekPaneOffsetClock(split, 60);
                    Assert.InRange(Math.Abs(offset.X), 20.0, 180.0);
                    double beforeClose = offset.X;
                    split.IsPaneOpen = false;
                    Assert.InRange(Math.Abs(offset.X - beforeClose), 0.0, 2.0);

                    SeekPaneOffsetClock(split, 50);
                    Assert.InRange(Math.Abs(offset.X), Math.Abs(beforeClose) + 2.0, 199.0);
                    double beforeReopen = offset.X;
                    split.IsPaneOpen = true;
                    Assert.InRange(Math.Abs(offset.X - beforeReopen), 0.0, 2.0);
                    SeekPaneOffsetClock(split, 50);
                    Assert.InRange(Math.Abs(offset.X), 1.0, Math.Abs(beforeReopen) - 2.0);
                }
                finally
                {
                    MotionHelper.OverrideIsMotionEnabled = previousMotion;
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Reversing an inline transition continues smoothly from the current content spacing.
        /// </summary>
        /// <param name="mode">The control mode under test.</param>
        [Theory]
        [InlineData(SplitViewDisplayMode.Inline)]
        [InlineData(SplitViewDisplayMode.CompactInline)]
        public Task InlineReversesContentSpacingWithoutJumpingAsync(SplitViewDisplayMode mode)
        {
            return WpfTestSta.RunOnStaAsync(() =>
            {
                bool? previousMotion = MotionHelper.OverrideIsMotionEnabled;
                MotionHelper.OverrideIsMotionEnabled = true;
                Controls.SplitView split = new()
                {
                    DisplayMode = mode,
                    OpenPaneLength = 200.0,
                    CompactPaneLength = 32.0,
                    Pane = new TextBlock { Text = "Navigation pane" },
                    Content = new TextBlock { Text = "Page content" },
                };
                Window window = new() { Content = split, Width = 320.0, Height = 200.0, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    FrameworkElement content = Assert.IsType<ContentPresenter>(split.Template.FindName("PART_ContentPresenter", split));
                    double closed = mode is SplitViewDisplayMode.CompactInline ? 32.0 : 0.0;
                    split.IsPaneOpen = true;
                    SeekPropertyClock<ThicknessAnimation>(content, FrameworkElement.MarginProperty, 60);
                    double beforeClose = content.Margin.Left;
                    Assert.True(beforeClose > closed + 8.0 && beforeClose < 190.0);
                    split.IsPaneOpen = false;
                    Assert.InRange(Math.Abs(content.Margin.Left - beforeClose), 0.0, 2.0);

                    SeekPropertyClock<ThicknessAnimation>(content, FrameworkElement.MarginProperty, 50);
                    double beforeReopen = content.Margin.Left;
                    Assert.True(beforeReopen < beforeClose - 2.0 && beforeReopen > closed);
                    split.IsPaneOpen = true;
                    Assert.InRange(Math.Abs(content.Margin.Left - beforeReopen), 0.0, 2.0);
                    SeekPropertyClock<ThicknessAnimation>(content, FrameworkElement.MarginProperty, 50);
                    Assert.True(content.Margin.Left > beforeReopen + 2.0 && content.Margin.Left < 200.0);
                }
                finally
                {
                    MotionHelper.OverrideIsMotionEnabled = previousMotion;
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        private static void SeekPaneOffsetClock(Controls.SplitView split, int milliseconds)
        {
            // Advance the same controllable clock that renders the pane. This samples the
            // effective WPF transform between frames without relying on wall-clock polling
            // during the control's 167 ms animation.
            object? clock = typeof(Controls.SplitView)
                .GetField("_paneOffsetClock", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.GetValue(split);
            Assert.IsType<AnimationClock>(clock).Controller.SeekAlignedToLastTick(
                TimeSpan.FromMilliseconds(milliseconds), TimeSeekOrigin.BeginTime);
        }

        private static void SeekPropertyClock<TAnimation>(DependencyObject target, DependencyProperty property, int milliseconds)
            where TAnimation : AnimationTimeline
        {
            // WPF exposes the animated value but has no public getter for its applied clock.
            // Resolve the single local clock again after each reversal replaces the animation.
            Type storageType = Assert.IsType<Type>(typeof(AnimationClock).Assembly.GetType(
                "System.Windows.Media.Animation.AnimationStorage"), exactMatch: false);
            object? storage = storageType.GetMethod("GetStorage", BindingFlags.Static | BindingFlags.NonPublic)
                ?.Invoke(null, [target, property]);
            Assert.NotNull(storage);
            object? clocks = storageType.GetField("_animationClocks", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(storage);
            Assert.NotNull(clocks);
            Assert.Equal(1, Assert.IsType<int>(clocks.GetType().GetProperty("Count")?.GetValue(clocks)));
            AnimationClock clock = Assert.IsType<AnimationClock>(clocks.GetType().GetProperty("Item")?.GetValue(clocks, [0]));
            _ = Assert.IsType<TAnimation>(clock.Timeline);
            clock.Controller.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(milliseconds), TimeSeekOrigin.BeginTime);
        }

        /// <summary>
        /// Closing the overlay returns focus to the sibling that opened it.
        /// </summary>
        [Fact]
        public Task OverlayRestoresFocusToSiblingOpenerAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Button opener = new() { Content = "Open pane" };
                Button action = new() { Content = "Pane action" };
                Button lastAction = new() { Content = "Last pane action" };
                Button backgroundAction = new() { Content = "Background action" };
                StackPanel pane = new() { Children = { action, lastAction } };
                Controls.SplitView split = new() { Pane = pane, Content = backgroundAction };
                StackPanel content = new();
                _ = content.Children.Add(opener);
                _ = content.Children.Add(split);
                Window window = new() { Content = content, Width = 350, Height = 180 };
                try
                {
                    window.Show();
                    _ = window.Activate();
                    _ = opener.Focus();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Same(opener, Keyboard.FocusedElement);
                    split.IsPaneOpen = true;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Same(action, Keyboard.FocusedElement);
                    Assert.True(lastAction.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next)));
                    Assert.Same(action, Keyboard.FocusedElement);
                    Assert.True(action.MoveFocus(new TraversalRequest(FocusNavigationDirection.Previous)));
                    Assert.Same(lastAction, Keyboard.FocusedElement);

                    RaiseEscape(lastAction);
                    Assert.False(split.IsPaneOpen);
                    Assert.Same(opener, Keyboard.FocusedElement);

                    split.DisplayMode = SplitViewDisplayMode.Inline;
                    split.IsPaneOpen = true;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Same(opener, Keyboard.FocusedElement);
                    split.DisplayMode = SplitViewDisplayMode.Overlay;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Same(action, Keyboard.FocusedElement);

                    split.IsPaneOpen = false;
                    Assert.Same(opener, Keyboard.FocusedElement);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// The suggestions popup can consume Escape before the overlay pane closes.
        /// </summary>
        [Fact]
        public Task OverlayLetsSuggestionsConsumeEscapeBeforeDismissingThePaneAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Button opener = new() { Content = "Open pane" };
                Controls.AutoSuggestBox search = new();
                Controls.SplitView split = new() { Pane = search };
                StackPanel content = new() { Children = { opener, split } };
                Window window = new() { Content = content, Width = 350, Height = 240 };
                try
                {
                    window.Show();
                    _ = window.Activate();
                    _ = opener.Focus();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    split.IsPaneOpen = true;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);

                    TextBox editor = Assert.IsType<TextBox>(search.Template.FindName("PART_TextBox", search), exactMatch: false);
                    _ = editor.Focus();
                    editor.Text = "ap";
                    search.ItemsSource = AppleSuggestions;
                    search.IsSuggestionListOpen = true;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    InputSimulation.RaiseKeyEvent(editor, Key.Down, Keyboard.PreviewKeyDownEvent);
                    Assert.Equal("Apple", editor.Text);

                    RaiseEscape(editor);
                    Assert.False(search.IsSuggestionListOpen);
                    Assert.Equal("ap", editor.Text);
                    Assert.True(split.IsPaneOpen);
                    Assert.Same(editor, Keyboard.FocusedElement);

                    RaiseEscape(editor);
                    Assert.False(split.IsPaneOpen);
                    Assert.Same(opener, Keyboard.FocusedElement);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        private static void RaiseEscape(UIElement target)
        {
            PresentationSource source = Assert.IsType<PresentationSource>(PresentationSource.FromVisual(target), exactMatch: false);
            KeyEventArgs args = new(Keyboard.PrimaryDevice, source, 0, Key.Escape)
            {
                RoutedEvent = Keyboard.PreviewKeyDownEvent,
            };
            target.RaiseEvent(args);
            args.RoutedEvent = Keyboard.KeyDownEvent;
            target.RaiseEvent(args);
        }

        /// <summary>
        /// Attaching an already-open overlay moves focus into the pane.
        /// </summary>
        [Fact]
        public Task OverlayAlreadyOpenWhenAttachedMovesFocusIntoItsPaneAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Button opener = new() { Content = "Open pane" };
                Button action = new() { Content = "Pane action" };
                Controls.SplitView split = new() { Pane = action, IsPaneOpen = true, Visibility = Visibility.Collapsed };
                StackPanel content = new() { Children = { opener } };
                Window window = new() { Content = content, Width = 350, Height = 180 };
                try
                {
                    window.Show();
                    _ = window.Activate();
                    _ = opener.Focus();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Same(opener, Keyboard.FocusedElement);

                    _ = content.Children.Add(split);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Same(opener, Keyboard.FocusedElement);
                    split.Visibility = Visibility.Visible;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Same(action, Keyboard.FocusedElement);

                    split.IsPaneOpen = false;
                    Assert.Same(opener, Keyboard.FocusedElement);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }
    }
}
