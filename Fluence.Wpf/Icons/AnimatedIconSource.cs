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

using System.Windows;
using System.Windows.Markup;

namespace Fluence.Wpf.Icons
{
    /// <summary>
    /// Combines a static icon with named, reusable WPF storyboard transitions.
    /// </summary>
    [ContentProperty(nameof(Transitions))]
    public sealed class AnimatedIconSource : Freezable
    {
        /// <summary>
        /// Identifies the <see cref="Icon"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty IconProperty =
            DependencyProperty.Register(nameof(Icon), typeof(IconSource), typeof(AnimatedIconSource));

        /// <summary>
        /// Identifies the <see cref="Transitions"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty TransitionsProperty =
            DependencyProperty.Register(
                nameof(Transitions),
                typeof(FreezableCollection<AnimatedIconTransition>),
                typeof(AnimatedIconSource),
                new PropertyMetadata(CreateEmptyTransitions()),
                static value => value is FreezableCollection<AnimatedIconTransition>);

        /// <summary>
        /// Initializes an animated source with its own transition collection.
        /// </summary>
        public AnimatedIconSource()
        {
            SetValue(TransitionsProperty, new FreezableCollection<AnimatedIconTransition>());
        }

        /// <summary>
        /// Gets or sets the static icon that supplies the visual for each transition.
        /// </summary>
        public IconSource? Icon
        {
            get => (IconSource?)GetValue(IconProperty);
            set => SetValue(IconProperty, value);
        }

        /// <summary>
        /// Gets or sets the transitions in matching order.
        /// </summary>
        public FreezableCollection<AnimatedIconTransition> Transitions
        {
            get => (FreezableCollection<AnimatedIconTransition>)GetValue(TransitionsProperty);
            set => SetValue(TransitionsProperty, value);
        }

        /// <inheritdoc />
        protected override Freezable CreateInstanceCore()
        {
            return new AnimatedIconSource();
        }

        private static FreezableCollection<AnimatedIconTransition> CreateEmptyTransitions()
        {
            FreezableCollection<AnimatedIconTransition> transitions = [];
            transitions.Freeze();
            return transitions;
        }
    }
}
