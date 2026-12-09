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
using System.Collections.Generic;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls.Primitives;
using Fluence.Wpf.Controls;

namespace Fluence.Wpf.Automation
{
    internal sealed class RangeSelectorAutomationPeer(RangeSelector owner) : FrameworkElementAutomationPeer(owner)
    {
        private EndpointPeer? _lower;
        private EndpointPeer? _upper;

        protected override string GetClassNameCore()
        {
            return nameof(RangeSelector);
        }

        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.Group;
        }

        protected override List<AutomationPeer>? GetChildrenCore()
        {
            return owner.LowerThumb is Thumb lower && owner.UpperThumb is Thumb upper
                ? [GetEndpointPeer(lower, lower: true), GetEndpointPeer(upper, lower: false)]
                : null;
        }

        internal AutomationPeer GetEndpointPeer(Thumb thumb, bool lower)
        {
            if (lower)
            {
                if (_lower is null || !ReferenceEquals(_lower.Owner, thumb))
                {
                    _lower = new EndpointPeer(owner, thumb, lower: true);
                }

                return _lower;
            }

            if (_upper is null || !ReferenceEquals(_upper.Owner, thumb))
            {
                _upper = new EndpointPeer(owner, thumb, lower: false);
            }

            return _upper;
        }

        internal void OnEndpointChanged(bool lower, double oldValue, double newValue)
        {
            EndpointPeer? endpoint = lower ? _lower : _upper;
            EndpointPeer? opposite = lower ? _upper : _lower;
            endpoint?.RaisePropertyChangedEvent(RangeValuePatternIdentifiers.ValueProperty, oldValue, newValue);
            opposite?.RaisePropertyChangedEvent(
                lower ? RangeValuePatternIdentifiers.MinimumProperty : RangeValuePatternIdentifiers.MaximumProperty,
                oldValue, newValue);
        }

        private sealed class EndpointPeer(RangeSelector selector, Thumb owner, bool lower) : FrameworkElementAutomationPeer(owner), IRangeValueProvider
        {
            public bool IsReadOnly => false;

            public double LargeChange => Math.Min(selector.StepFrequency * 10.0, double.MaxValue);

            public double Maximum => lower ? selector.UpperValue : selector.Maximum;

            public double Minimum => lower ? selector.Minimum : selector.LowerValue;

            public double SmallChange => selector.StepFrequency;

            public double Value => lower ? selector.LowerValue : selector.UpperValue;

            public override object GetPattern(PatternInterface patternInterface)
            {
                return patternInterface is PatternInterface.RangeValue ? this : base.GetPattern(patternInterface);
            }

            public void SetValue(double value)
            {
                if (!selector.IsEnabled)
                {
                    throw new ElementNotEnabledException();
                }

                if (double.IsNaN(value) || value < Minimum || value > Maximum)
                {
                    throw new ArgumentOutOfRangeException(nameof(value));
                }

                selector.SetEndpointFromAutomation(lower, value);
            }

            protected override string GetNameCore()
            {
                string name = base.GetNameCore();
                return string.IsNullOrWhiteSpace(name) ? (lower ? "Lower value" : "Upper value") : name;
            }

            protected override string GetClassNameCore()
            {
                return nameof(RangeSelector);
            }

            protected override AutomationControlType GetAutomationControlTypeCore()
            {
                return AutomationControlType.Slider;
            }
        }
    }
}
