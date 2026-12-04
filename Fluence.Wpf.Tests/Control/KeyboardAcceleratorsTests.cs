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
using System.Globalization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Fluence.Wpf.Commands;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests registration and invocation of keyboard accelerators.
    /// </summary>
    public sealed class KeyboardAcceleratorsTests
    {
        /// <summary>
        /// Prefers the closest accelerator scope and falls back when that registration is unavailable.
        /// </summary>
        [Fact]
        public Task Registration_PrefersClosestScopeAndFallsBackWhenUnavailableAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                StackPanel host = new();
                StackPanel left = new();
                StackPanel right = new();
                Button leftChild = new();
                Button rightChild = new();
                _ = host.Children.Add(left);
                _ = host.Children.Add(right);
                _ = left.Children.Add(leftChild);
                _ = right.Children.Add(rightChild);

                KeyGesture key = new(Key.F9);
                int leftCalls = 0;
                int rightCalls = 0;
                int hostCalls = 0;
                bool leftEnabled = true;
                RoutedCommand leftCommand = new();
                _ = left.CommandBindings.Add(new CommandBinding(leftCommand, (_, _) => leftCalls++, (_, args) => args.CanExecute = leftEnabled));
                RoutedCommand rightCommand = new();
                _ = right.CommandBindings.Add(new CommandBinding(rightCommand, (_, _) => rightCalls++));
                RoutedCommand hostCommand = new();
                _ = host.CommandBindings.Add(new CommandBinding(hostCommand, (_, _) => hostCalls++));
                KeyboardAccelerator leftAccelerator = new(key, leftCommand);
                using IDisposable leftRegistration = KeyboardAccelerators.Add(left, leftAccelerator);
                using IDisposable rightRegistration = KeyboardAccelerators.Add(right, new KeyboardAccelerator(key, rightCommand));
                using IDisposable hostRegistration = KeyboardAccelerators.Add(host, new KeyboardAccelerator(key, hostCommand));

                Window window = new() { Content = host, Width = 250, Height = 140, ShowActivated = false };
                try
                {
                    window.Show();
                    WpfTestSta.DrainDispatcher(window.Dispatcher);
                    Assert.True(RaiseKey(leftChild, window));
                    Assert.True(RaiseKey(rightChild, window));
                    Assert.Equal(1, leftCalls);
                    Assert.Equal(1, rightCalls);
                    Assert.Equal(0, hostCalls);

                    leftEnabled = false;
                    Assert.True(RaiseKey(leftChild, window));
                    Assert.Equal(1, leftCalls);
                    Assert.Equal(1, hostCalls);

                    leftRegistration.Dispose();
                    leftEnabled = true;
                    Assert.True(RaiseKey(leftChild, window));
                    Assert.Equal(1, leftCalls);
                    Assert.Equal(2, hostCalls);
                    Assert.Equal(key.GetDisplayStringForCulture(CultureInfo.CurrentUICulture), leftAccelerator.DisplayText, StringComparer.Ordinal);
                }
                finally
                {
                    VisualTree.CloseWindowAndDrain(window);
                }
            });
        }

        private static bool RaiseKey(UIElement target, Window window)
        {
            PresentationSource source = Assert.IsType<PresentationSource>(PresentationSource.FromVisual(window), exactMatch: false);
            KeyEventArgs args = new(Keyboard.PrimaryDevice, source, 0, Key.F9)
            {
                RoutedEvent = Keyboard.KeyDownEvent,
            };
            target.RaiseEvent(args);
            return args.Handled;
        }
    }
}
