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
using System.Windows;
using System.Windows.Input;

namespace Fluence.Wpf.Commands
{
    /// <summary>
    /// Registers keyboard command gestures in an element's routed input scope.
    /// </summary>
    public static class KeyboardAccelerators
    {
        /// <summary>
        /// Registers an accelerator for the scope and its descendants. A handled child gesture takes precedence.
        /// An unavailable command leaves the event unhandled for other input handlers or ancestor scopes.
        /// </summary>
        /// <param name="scope">The element to receive routed key events.</param>
        /// <param name="accelerator">The gesture and command to register.</param>
        /// <returns>A registration that can be disposed on the scope's dispatcher to remove the accelerator.</returns>
        public static IDisposable Add(FrameworkElement scope, KeyboardAccelerator accelerator)
        {
            ArgumentNullException.ThrowIfNull(scope);
            ArgumentNullException.ThrowIfNull(accelerator);
            scope.VerifyAccess();
            return new Registration(scope, accelerator);
        }

        private sealed class Registration : IDisposable
        {
            private readonly WeakReference<FrameworkElement> _scope;
            private readonly KeyboardAccelerator _accelerator;
            private bool _disposed;

            internal Registration(FrameworkElement scope, KeyboardAccelerator accelerator)
            {
                _scope = new WeakReference<FrameworkElement>(scope);
                _accelerator = accelerator;
                scope.KeyDown += OnKeyDown;
            }

            public void Dispose()
            {
                if (!_disposed && _scope.TryGetTarget(out FrameworkElement? scope))
                {
                    scope.VerifyAccess();
                    scope.KeyDown -= OnKeyDown;
                }

                _disposed = true;
            }

            private void OnKeyDown(object sender, KeyEventArgs args)
            {
                if (args.Handled || !_accelerator.Gesture.Matches(sender, args))
                {
                    return;
                }

                ICommand command = _accelerator.Command;
                object? parameter = _accelerator.CommandParameter;
                if (command is RoutedCommand routed)
                {
                    IInputElement target = args.OriginalSource as IInputElement ?? (FrameworkElement)sender;
                    if (routed.CanExecute(parameter, target))
                    {
                        args.Handled = true;
                        routed.Execute(parameter, target);
                    }
                }
                else if (command.CanExecute(parameter))
                {
                    args.Handled = true;
                    command.Execute(parameter);
                }
            }
        }
    }
}
