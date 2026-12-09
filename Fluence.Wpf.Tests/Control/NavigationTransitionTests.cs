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
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests selection and completion of navigation transitions.
    /// </summary>
    public sealed class NavigationTransitionTests : IAsyncLifetime
    {
        /// <inheritdoc/>
        public ValueTask InitializeAsync()
        {
            return new ValueTask(WpfTestSta.RunOnStaAsync(static () =>
            {
                Helpers.MotionHelper.OverrideIsMotionEnabled = null;
                _ = TestApp.EnsureLibraryTheme();
            }));
        }

        /// <inheritdoc/>
        public ValueTask DisposeAsync()
        {
            return new ValueTask(WpfTestSta.RunOnStaAsync(static () =>
            {
                try
                {
                    _ = TestApp.EnsureLibraryTheme();
                }
                finally
                {
                    Helpers.MotionHelper.OverrideIsMotionEnabled = null;
                }
            }));
        }

        /// <summary>
        /// Releases the outgoing content immediately when transitions are disabled.
        /// </summary>
        [Fact]
        public Task NoneReleasesOutgoingContentImmediatelyAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.SlideNavigationPresenter presenter = new() { Content = "A", TransitionEffect = SlideNavigationTransitionEffect.None };
                Window window = new() { Content = presenter, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    ContentPresenter current = Assert.IsType<ContentPresenter>(presenter.Template.FindName("PART_CurrentPresenter", presenter));
                    ContentPresenter previous = Assert.IsType<ContentPresenter>(presenter.Template.FindName("PART_PreviousPresenter", presenter));
                    presenter.Content = "B";
                    Assert.Null(previous.Content);
                    Assert.Equal(1.0, current.Opacity);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Returns to the original visual and releases the displaced visual after a rapid fade reversal.
        /// </summary>
        [Fact]
        public Task RapidFadeReturnsToTheOriginalVisualAndReleasesTheOutgoingVisualAsync()
        {
            return WpfTestSta.RunOnStaAsync(static async () =>
            {
                Window? window = null;
                try
                {
                    Helpers.MotionHelper.OverrideIsMotionEnabled = true;
                    Controls.Button first = new() { Content = "First action" };
                    Controls.Button second = new() { Content = "Second action" };
                    Controls.SlideNavigationPresenter presenter = new() { Content = first, TransitionEffect = SlideNavigationTransitionEffect.Fade };
                    window = new Window { Content = presenter, ShowActivated = false };
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    ContentPresenter current = Assert.IsType<ContentPresenter>(presenter.Template.FindName("PART_CurrentPresenter", presenter));
                    ContentPresenter previous = Assert.IsType<ContentPresenter>(presenter.Template.FindName("PART_PreviousPresenter", presenter));
                    presenter.Content = second;
                    presenter.Content = first;
                    Assert.Same(first, current.Content);
                    Assert.Equal(KeyboardNavigationMode.None, KeyboardNavigation.GetTabNavigation(previous));
                    Assert.True(await DispatcherWaits.WaitUntilAsync(window.Dispatcher, 3000, () => previous.Content is null).ConfigureAwait(true));
                    Assert.Same(first, current.Content);
                    Assert.Equal(1.0, current.Opacity);
                    Assert.Null(VisualTreeHelper.GetParent(second));
                }
                finally
                {
                    Helpers.MotionHelper.OverrideIsMotionEnabled = null;
                    if (window is not null)
                    {
                        VisualTree.CloseWindowAndDrain(window);
                    }
                }
            });
        }

        /// <summary>
        /// Changes opacity during a fade and preserves horizontal position.
        /// </summary>
        [Fact]
        public Task FadeUsesOpacityAndKeepsHorizontalPositionAsync()
        {
            return WpfTestSta.RunOnStaAsync(static async () =>
            {
                Window? window = null;
                try
                {
                    Helpers.MotionHelper.OverrideIsMotionEnabled = true;
                    Controls.SlideNavigationPresenter presenter = new() { Content = "A", TransitionEffect = SlideNavigationTransitionEffect.Fade };
                    window = new Window { Content = presenter, ShowActivated = false };
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    ContentPresenter current = Assert.IsType<ContentPresenter>(presenter.Template.FindName("PART_CurrentPresenter", presenter));
                    ContentPresenter previous = Assert.IsType<ContentPresenter>(presenter.Template.FindName("PART_PreviousPresenter", presenter));
                    TranslateTransform offset = Assert.IsType<TranslateTransform>(presenter.Template.FindName("PART_CurrentTranslate", presenter));
                    presenter.Content = "B";
                    Assert.Equal(0.0, offset.X);
                    Assert.Equal("A", previous.Content);
                    Assert.Equal(KeyboardNavigationMode.None, KeyboardNavigation.GetTabNavigation(previous));
                    Assert.Equal(KeyboardNavigationMode.None, KeyboardNavigation.GetControlTabNavigation(previous));
                    Assert.Equal(KeyboardNavigationMode.None, KeyboardNavigation.GetDirectionalNavigation(previous));
                    Assert.True(await DispatcherWaits.WaitUntilAsync(window.Dispatcher, 3000, () => previous.Content is null).ConfigureAwait(true));
                    Assert.Equal(1.0, current.Opacity);
                    Assert.Equal("B", current.Content);
                }
                finally
                {
                    Helpers.MotionHelper.OverrideIsMotionEnabled = null;
                    if (window is not null)
                    {
                        VisualTree.CloseWindowAndDrain(window);
                    }
                }
            });
        }

        /// <summary>
        /// Fades between incoming and outgoing visual elements.
        /// </summary>
        [Fact]
        public Task FadeTransitionsBetweenVisualElementsAsync()
        {
            return WpfTestSta.RunOnStaAsync(static async () =>
            {
                Helpers.MotionHelper.OverrideIsMotionEnabled = true;
                TextBlock first = new() { Text = "Recent" };
                TextBlock second = new() { Text = "Shared" };
                Controls.SlideNavigationPresenter presenter = new() { Content = first, TransitionEffect = SlideNavigationTransitionEffect.Fade };
                Window window = new() { Content = presenter, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    ContentPresenter current = Assert.IsType<ContentPresenter>(presenter.Template.FindName("PART_CurrentPresenter", presenter));
                    ContentPresenter previous = Assert.IsType<ContentPresenter>(presenter.Template.FindName("PART_PreviousPresenter", presenter));
                    presenter.Content = second;
                    Assert.Same(first, previous.Content);
                    Assert.Same(second, current.Content);
                    AnimationClock outgoingClock = GetAttachedOpacityClock(previous);
                    AnimationClock incomingClock = GetAttachedOpacityClock(current);
                    window.UpdateLayout();

                    Assert.True(IsVisualDescendantOf(first, previous));
                    Assert.True(IsVisualDescendantOf(second, current));
                    Assert.IsType<ClockController>(outgoingClock.Controller).SeekAlignedToLastTick(
                        TimeSpan.FromMilliseconds(83), TimeSeekOrigin.BeginTime);
                    Assert.IsType<ClockController>(incomingClock.Controller).SeekAlignedToLastTick(
                        TimeSpan.FromMilliseconds(83), TimeSeekOrigin.BeginTime);
                    Assert.InRange(previous.Opacity, 0.45, 0.55);
                    Assert.InRange(current.Opacity, 0.45, 0.55);

                    Assert.True(await DispatcherWaits.WaitUntilAsync(window.Dispatcher, 3000,
                        () => previous.Content is null).ConfigureAwait(true));
                    Assert.Equal(1.0, current.Opacity);
                    Assert.Null(VisualTreeHelper.GetParent(first));
                }
                finally
                {
                    Helpers.MotionHelper.OverrideIsMotionEnabled = null;
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        private static bool IsVisualDescendantOf(DependencyObject element, DependencyObject ancestor)
        {
            for (DependencyObject? parent = VisualTreeHelper.GetParent(element); parent is not null;
                 parent = VisualTreeHelper.GetParent(parent))
            {
                if (ReferenceEquals(parent, ancestor))
                {
                    return true;
                }
            }

            return false;
        }

        private static AnimationClock GetAttachedOpacityClock(ContentPresenter presenter)
        {
            // WPF exposes no public lookup for a BeginAnimation clock. Keep this test-only
            // reflection bounded to the one local opacity clock on this presenter.
            Type storageType = Assert.IsType<Type>(typeof(AnimationClock).Assembly.GetType(
                "System.Windows.Media.Animation.AnimationStorage"), exactMatch: false);
            MethodInfo getStorage = Assert.IsType<MethodInfo>(storageType.GetMethod(
                "GetStorage", BindingFlags.Static | BindingFlags.NonPublic), exactMatch: false);
            object? storage = getStorage.Invoke(null, [presenter, UIElement.OpacityProperty]);
            Assert.NotNull(storage);
            FieldInfo clocksField = Assert.IsType<FieldInfo>(storageType.GetField(
                "_animationClocks", BindingFlags.Instance | BindingFlags.NonPublic), exactMatch: false);
            object clocks = Assert.IsType<object>(clocksField.GetValue(storage), exactMatch: false);
            PropertyInfo count = Assert.IsType<PropertyInfo>(clocks.GetType().GetProperty("Count"), exactMatch: false);
            Assert.Equal(1, Assert.IsType<int>(count.GetValue(clocks)));
            PropertyInfo item = Assert.IsType<PropertyInfo>(clocks.GetType().GetProperty("Item"), exactMatch: false);
            AnimationClock attached = Assert.IsType<AnimationClock>(item.GetValue(clocks, [0]));
            _ = Assert.IsType<DoubleAnimation>(attached.Timeline);
            return attached;
        }
    }
}
