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
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests adaptive visual states as the measured control changes size.
    /// </summary>
    public sealed class ControlSizeTriggerTests
    {
        /// <summary>
        /// Includes the minimum size and excludes the maximum size when evaluating a trigger.
        /// </summary>
        [Fact]
        public Task BoundsAreInclusiveAtMinimumAndExclusiveAtMaximumAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Border target = new() { Width = 100, Height = 40 };
                Grid host = new() { Children = { target } };
                Controls.ControlSizeTrigger.SetMinWidth(target, 100);
                Controls.ControlSizeTrigger.SetMaxWidth(target, 140);
                Controls.ControlSizeTrigger.SetMinHeight(target, 40);
                Controls.ControlSizeTrigger.SetMaxHeight(target, 75);
                Controls.ControlSizeTrigger.SetIsEnabled(target, value: true);
                Assert.False(Controls.ControlSizeTrigger.GetIsActive(target));
                Window window = new() { Content = host, Width = 360, Height = 215, ShowActivated = false };

                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.True(Controls.ControlSizeTrigger.GetIsActive(target));

                    target.Width = 140;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.False(Controls.ControlSizeTrigger.GetIsActive(target));

                    target.Width = 100;
                    target.Height = 75;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.False(Controls.ControlSizeTrigger.GetIsActive(target));

                    target.Height = 40;
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.True(Controls.ControlSizeTrigger.GetIsActive(target));
                    Controls.ControlSizeTrigger.SetMinHeight(target, 80);
                    Assert.False(Controls.ControlSizeTrigger.GetIsActive(target));
                    Controls.ControlSizeTrigger.SetMinHeight(target, 40);
                    Assert.True(Controls.ControlSizeTrigger.GetIsActive(target));

                    Controls.ControlSizeTrigger.SetIsEnabled(target, value: false);
                    Assert.False(Controls.ControlSizeTrigger.GetIsActive(target));
                    Controls.ControlSizeTrigger.SetIsEnabled(target, value: true);
                    Assert.True(Controls.ControlSizeTrigger.GetIsActive(target));

                    host.Children.Clear();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.False(Controls.ControlSizeTrigger.GetIsActive(target));
                    _ = host.Children.Add(target);
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.True(Controls.ControlSizeTrigger.GetIsActive(target));
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        /// <summary>
        /// Rejects negative and non-finite thresholds except where an open bound is permitted.
        /// </summary>
        [Fact]
        public Task RejectsNegativeAndNonfiniteThresholdsThatCannotBeOpenBoundsAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Border target = new();
                _ = Assert.Throws<ArgumentException>(() => Controls.ControlSizeTrigger.SetMinWidth(target, double.PositiveInfinity));
                _ = Assert.Throws<ArgumentException>(() => Controls.ControlSizeTrigger.SetMaxWidth(target, double.NaN));
                _ = Assert.Throws<ArgumentException>(() => Controls.ControlSizeTrigger.SetMinHeight(target, -1.0));
                Controls.ControlSizeTrigger.SetMaxHeight(target, double.PositiveInfinity);
                Assert.Equal(double.PositiveInfinity, Controls.ControlSizeTrigger.GetMaxHeight(target));
            });
        }
    }
}
