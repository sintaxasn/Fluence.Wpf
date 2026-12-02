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
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Fluence.Wpf.Controls;
using Fluence.Wpf.Helpers;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;
using static Fluence.Wpf.Tests.Infrastructure.BrushAssert;
using static Fluence.Wpf.Tests.Infrastructure.DispatcherWaits;
using static Fluence.Wpf.Tests.Infrastructure.InputSimulation;
using static Fluence.Wpf.Tests.Infrastructure.VisualTree;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Fluent <see cref="CheckBox"/> control: Description surfaces as
    /// AutomationProperties.HelpText.
    /// </summary>
    public sealed class CheckBoxTests : IAsyncLifetime
    {
        /// <inheritdoc/>
        public ValueTask InitializeAsync()
        {
            return new ValueTask(WpfTestSta.RunOnStaAsync(static () => _ = TestApp.EnsureLibraryTheme()));
        }

        /// <inheritdoc/>
        public ValueTask DisposeAsync()
        {
            return new ValueTask(WpfTestSta.RunOnStaAsync(static () =>
            {
                MotionHelper.OverrideIsMotionEnabled = null;
                _ = TestApp.EnsureLibraryTheme();
            }));
        }

        private sealed class PressableCheckBoxProbe : CheckBox
        {
            public void SetPressed(bool value)
            {
                IsPressed = value;
            }

            public void InvokeNativeToggle()
            {
                OnToggle();
            }
        }

        // ---------------------------------------------------------------------------
        // CheckBox Description -> HelpText
        // ---------------------------------------------------------------------------

        /// <summary>
        /// Uses the checkbox description as its automation help text.
        /// </summary>
        [Fact]
        public Task CheckBox_Description_SetsAutomationHelpTextAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                CheckBox checkBox = new()
                {
                    Content = "Enable feature",
                    Description = "Enables the optional feature for this session.",
                };

                string helpText = AutomationProperties.GetHelpText(checkBox);
                Assert.True(
                    string.Equals("Enables the optional feature for this session.", helpText, StringComparison.Ordinal),
                    $"CheckBox.Description must be surfaced as AutomationProperties.HelpText. Actual: '{helpText}'.");
            });
        }

        /// <summary>
        /// Updates the automation help text when the checkbox description changes.
        /// </summary>
        [Fact]
        public Task CheckBox_DescriptionChanges_UpdatesAutomationHelpTextAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                CheckBox checkBox = new()
                {
                    Content = "Enable feature",
                    Description = "First description.",
                };

                checkBox.Description = "Updated description.";
                string helpText = AutomationProperties.GetHelpText(checkBox);
                Assert.True(
                    string.Equals("Updated description.", helpText, StringComparison.Ordinal),
                    $"CheckBox.Description change must update AutomationProperties.HelpText. Actual: '{helpText}'.");
            });
        }

        /// <summary>
        /// Clears the automation help text when the description is removed.
        /// </summary>
        [Fact]
        public Task CheckBox_NullDescription_ClearsAutomationHelpTextAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                CheckBox checkBox = new()
                {
                    Content = "Enable feature",
                    Description = "Some description.",
                };
                checkBox.Description = null;

                string helpText = AutomationProperties.GetHelpText(checkBox);
                Assert.True(
                    string.IsNullOrWhiteSpace(helpText),
                    $"Null CheckBox.Description must clear AutomationProperties.HelpText. Actual: '{helpText}'.");
            });
        }

        /// <summary>
        /// Returns the content assigned to the checkbox.
        /// </summary>
        [Fact]
        public Task Stage3_CheckBox_Content_RoundtripsAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                CheckBox cb = new() { Content = "Test" };
                Assert.Equal("Test", cb.Content as string, StringComparer.Ordinal);
            });
        }

        /// <summary>
        /// Checks the High Contrast fill and stroke pair for the indeterminate state.
        /// </summary>
        [Fact]
        public Task CheckBox_HighContrast_IndeterminateStatePairsAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                ApplicationThemeManager.Apply(ApplicationTheme.HighContrast, WindowBackdropType.None);
                ApplicationAccentColorManager.ApplyCustomAccent(Colors.Red);
                PressableCheckBoxProbe checkBox = new() { Content = "Contrast", IsThreeState = true, IsChecked = null, IsHitTestVisible = false };
                Window window = new() { Content = checkBox };

                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    window.UpdateLayout();

                    System.Windows.Controls.Border plate = Assert.IsType<System.Windows.Controls.Border>(FindVisualChildByName<System.Windows.Controls.Border>(checkBox, "IndicatorChecked"), exactMatch: false);
                    Path dash = Assert.IsType<Path>(FindVisualChildByName<Path>(checkBox, "PART_IndeterminateGlyph"), exactMatch: false);
                    Assert.Equal(SystemColors.HighlightColor, SolidColor(plate.Background));
                    Assert.Equal(SystemColors.HighlightTextColor, SolidColor(dash.Stroke));

                    MultiTrigger hover = Assert.Single(checkBox.Template.Triggers.OfType<MultiTrigger>(),
                        static trigger => trigger.Conditions.Count is 2
                            && trigger.Conditions.Any(static condition => condition.Property == UIElement.IsMouseOverProperty && Equals(condition.Value, true))
                            && trigger.Conditions.Any(static condition => condition.Property == System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty && condition.Value is null));
                    Assert.Equal("CheckBoxCheckBackgroundFillIndeterminatePointerOverBrush",
                        ResourceKey(hover, "IndicatorCheckedHover", System.Windows.Controls.Border.BackgroundProperty));
                    Assert.Equal("CheckBoxCheckBackgroundStrokeIndeterminatePointerOverBrush",
                        ResourceKey(hover, "IndicatorCheckedHover", System.Windows.Controls.Border.BorderBrushProperty));
                    Assert.Equal("CheckBoxCheckGlyphForegroundIndeterminatePointerOverBrush",
                        ResourceKey(hover, "PART_IndeterminateGlyph", Shape.StrokeProperty));
                    Application application = WpfTestSta.EnsureApplication();
                    Assert.Equal(SystemColors.HighlightTextColor,
                        ResolvedColor(application, "CheckBoxCheckBackgroundFillIndeterminatePointerOverBrush"));
                    Assert.Equal(SystemColors.HighlightColor,
                        ResolvedColor(application, "CheckBoxCheckGlyphForegroundIndeterminatePointerOverBrush"));
                    Assert.Equal(SystemColors.HighlightColor,
                        ResolvedColor(application, "CheckBoxCheckBackgroundStrokeIndeterminatePointerOverBrush"));

                    checkBox.SetPressed(value: true);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    System.Windows.Controls.Border pressedPlate = Assert.IsType<System.Windows.Controls.Border>(FindVisualChildByName<System.Windows.Controls.Border>(checkBox, "IndicatorCheckedPressed"), exactMatch: false);
                    Assert.Equal(1.0, pressedPlate.Opacity);
                    Assert.Equal(SystemColors.HighlightColor, SolidColor(pressedPlate.Background));
                    Assert.Equal(SystemColors.HighlightTextColor, SolidColor(dash.Stroke));
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Preserves native three-state selection and the automation toggle pattern.
        /// </summary>
        [Fact]
        public Task CheckBox_NativeThreeStateAndAutomationPatternRemainIntactAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                PressableCheckBoxProbe checkBox = new() { IsThreeState = true, IsChecked = false };
                Window window = new() { Content = checkBox, Width = 240, Height = 120 };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    AutomationPeer peer = Assert.IsType<CheckBoxAutomationPeer>(UIElementAutomationPeer.CreatePeerForElement(checkBox));
                    IToggleProvider toggle = Assert.IsType<IToggleProvider>(peer.GetPattern(PatternInterface.Toggle), exactMatch: false);

                    checkBox.InvokeNativeToggle();
                    Assert.True(checkBox.IsChecked);
                    Assert.Equal(ToggleState.On, toggle.ToggleState);
                    checkBox.InvokeNativeToggle();
                    Assert.Null(checkBox.IsChecked);
                    Assert.Equal(ToggleState.Indeterminate, toggle.ToggleState);
                    checkBox.InvokeNativeToggle();
                    Assert.False(checkBox.IsChecked);
                    Assert.Equal(ToggleState.Off, toggle.ToggleState);
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Rebinds the indeterminate hover stroke between Light and High Contrast themes.
        /// </summary>
        [Fact]
        public Task CheckBox_IndeterminateHoverStroke_RebindsAcrossLightAndHighContrastAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                ApplicationThemeManager.Apply(ApplicationTheme.Light, WindowBackdropType.None);
                ApplicationAccentColorManager.ApplyCustomAccent(Colors.Red);
                PressableCheckBoxProbe checkBox = new() { IsThreeState = true, IsChecked = null, IsHitTestVisible = false };
                Window window = new() { Content = checkBox, Width = 240, Height = 120 };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    SetHoverStateForTest(checkBox, value: true);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    System.Windows.Controls.Border hover = Assert.IsType<System.Windows.Controls.Border>(
                        FindVisualChildByName<System.Windows.Controls.Border>(checkBox, "IndicatorCheckedHover"), exactMatch: false);
                    Application application = WpfTestSta.EnsureApplication();
                    Assert.Equal(ResolvedColor(application, "CheckBoxCheckBackgroundStrokeIndeterminatePointerOverBrush"),
                        SolidColor(hover.BorderBrush));

                    ApplicationThemeManager.Apply(ApplicationTheme.HighContrast, WindowBackdropType.None);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Equal(SystemColors.HighlightColor, SolidColor(hover.BorderBrush));
                    Assert.Equal(SystemColors.HighlightTextColor, SolidColor(hover.Background));

                    ApplicationThemeManager.Apply(ApplicationTheme.Light, WindowBackdropType.None);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.Equal(ResolvedColor(application, "CheckBoxCheckBackgroundStrokeIndeterminatePointerOverBrush"),
                        SolidColor(hover.BorderBrush));
                }
                finally
                {
                    SetHoverStateForTest(checkBox, value: false);
                    CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Settles in the checked state after a queued on-off-on sequence.
        /// </summary>
        [Fact]
        public Task CheckBox_QueuedOnOffOn_PreservesFinalOnStateAsync()
        {
            return WpfTestSta.RunOnStaAsync(async static () =>
            {
                MotionHelper.OverrideIsMotionEnabled = true;
                CheckBox checkBox = new() { IsChecked = false, IsHitTestVisible = false };
                Window window = new() { Content = checkBox, Width = 240, Height = 120 };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Path check = Assert.IsType<Path>(checkBox.Template.FindName("PART_CheckGlyph", checkBox));

                    checkBox.IsChecked = true;
                    CommitQueuedCheckBoxState(window);
                    Assert.True(check.StrokeDashOffset > 0.1, "The first draw route must still be active.");
                    checkBox.IsChecked = false;
                    CommitQueuedCheckBoxState(window);
                    Assert.True(check.StrokeDashOffset > 0.1, "The Off marker must queue during the first draw.");
                    checkBox.IsChecked = true;
                    CommitQueuedCheckBoxState(window);

                    await Task.Delay(800, TestContext.Current.CancellationToken).ConfigureAwait(true);
                    Assert.True(await WaitUntilAsync(window.Dispatcher, 2000,
                        () => check.Opacity > 0.99 && Math.Abs(check.StrokeDashOffset) < 0.01).ConfigureAwait(true),
                        "A,B,A queued markers must complete in order; the final On may not be dropped as a duplicate of active A.");
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Applies the newest checkbox state after the transition queue overflows with missing routes.
        /// </summary>
        [Fact]
        public Task CheckBox_QueueOverflowWithMissingRoutes_DrainsNewestStateAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                MotionHelper.OverrideIsMotionEnabled = true;
                CheckBox checkBox = new() { IsThreeState = true, IsChecked = false, IsHitTestVisible = false };
                Window window = new() { Content = checkBox, Width = 240, Height = 120 };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Path check = Assert.IsType<Path>(checkBox.Template.FindName("PART_CheckGlyph", checkBox));
                    Path dash = Assert.IsType<Path>(checkBox.Template.FindName("PART_IndeterminateGlyph", checkBox));

                    checkBox.IsChecked = true;
                    CommitQueuedCheckBoxState(window);
                    Assert.True(check.StrokeDashOffset > 0.1, "Overflow must occur while the first draw remains active.");
                    checkBox.IsChecked = null;
                    CommitQueuedCheckBoxState(window);
                    checkBox.IsChecked = false;
                    CommitQueuedCheckBoxState(window);
                    checkBox.IsChecked = null;
                    CommitQueuedCheckBoxState(window);
                    checkBox.IsChecked = false;
                    CommitQueuedCheckBoxState(window);
                    Assert.True(check.StrokeDashOffset > 0.1, "The first draw must still be active when the queue reaches capacity.");
                    checkBox.IsChecked = null;
                    CommitQueuedCheckBoxState(window);

                    Assert.Equal(0.0, check.Opacity);
                    Assert.Equal(1.0, dash.Opacity);
                }
                finally
                {
                    CloseWindowAndDrain(window);
                }
            });
        }

        private static void CommitQueuedCheckBoxState(Window window)
        {
            // CheckBox commits a state at Loaded priority. ApplicationIdle can wait
            // past the 317 ms draw and invalidate the overlap these tests exercise.
            _ = window.Dispatcher.Invoke(DispatcherPriority.Loaded, new Action(static () => { }));
        }

        private static object ResourceKey(MultiTrigger trigger, string targetName, DependencyProperty property)
        {
            Setter setter = Assert.Single(trigger.Setters.OfType<Setter>(), setter =>
                string.Equals(setter.TargetName, targetName, StringComparison.Ordinal) && setter.Property == property);
            return Assert.IsType<DynamicResourceExtension>(setter.Value).ResourceKey;
        }
    }
}
