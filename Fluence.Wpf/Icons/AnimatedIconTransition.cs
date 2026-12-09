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
using System.Windows.Media.Animation;

namespace Fluence.Wpf.Icons
{
    /// <summary>
    /// Defines a finite storyboard for an animated icon state change.
    /// </summary>
    [ContentProperty(nameof(Storyboard))]
    public sealed class AnimatedIconTransition : Freezable
    {
        /// <summary>
        /// Identifies the <see cref="FromState"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty FromStateProperty =
            DependencyProperty.Register(nameof(FromState), typeof(string), typeof(AnimatedIconTransition));

        /// <summary>
        /// Identifies the <see cref="ToState"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty ToStateProperty =
            DependencyProperty.Register(nameof(ToState), typeof(string), typeof(AnimatedIconTransition));

        /// <summary>
        /// Identifies the <see cref="Storyboard"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty StoryboardProperty =
            DependencyProperty.Register(nameof(Storyboard), typeof(Storyboard), typeof(AnimatedIconTransition));

        /// <summary>
        /// Gets or sets the exact prior state. A null value matches any prior state.
        /// </summary>
        public string? FromState
        {
            get => (string?)GetValue(FromStateProperty);
            set => SetValue(FromStateProperty, value);
        }

        /// <summary>
        /// Gets or sets the exact destination state. A null value matches the unset state.
        /// </summary>
        public string? ToState
        {
            get => (string?)GetValue(ToStateProperty);
            set => SetValue(ToStateProperty, value);
        }

        /// <summary>
        /// Gets or sets the finite storyboard applied to the local icon host.
        /// </summary>
        /// <remarks>
        /// Put the target property on each double animation. Use Opacity or RenderTransform.Angle
        /// without a target object or name. HoldEnd keeps the final pose until the next state change.
        /// </remarks>
        public Storyboard? Storyboard
        {
            get => (Storyboard?)GetValue(StoryboardProperty);
            set => SetValue(StoryboardProperty, value);
        }

        /// <inheritdoc />
        protected override Freezable CreateInstanceCore()
        {
            return new AnimatedIconTransition();
        }
    }
}
