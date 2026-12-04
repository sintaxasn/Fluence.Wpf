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
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Xunit;

namespace Fluence.Wpf.Tests.Infrastructure
{
    /// <summary>
    /// The one simulated-key-event raiser and simulated-click raiser for the suite. Every test
    /// class brings these into scope with a using static
    /// Fluence.Wpf.Tests.Infrastructure.InputSimulation directive so the call sites read exactly
    /// as they did when each partial carried its own private copy.
    /// </summary>
    internal static class InputSimulation
    {
        internal static void RaiseKeyEvent(UIElement target, Key key, RoutedEvent routedEvent, ModifierKeys modifiers = ModifierKeys.None)
        {
            PresentationSource source = Assert.IsType<PresentationSource>(PresentationSource.FromVisual(target), exactMatch: false);
            using IDisposable keyModifiers = WpfTestSta.UseSyntheticKeyModifiers(modifiers);
            target.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, key)
            {
                RoutedEvent = routedEvent,
            });
        }

        internal static void RaiseButtonClick(ButtonBase button)
        {
            button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        }

        internal static void SetHoverStateForTest(UIElement element, bool value)
        {
            // WPF's getter uses a CoreFlags cache in addition to its read-only DP.
            // This changes only the test element's programmatic state, not the OS pointer.
            FieldInfo keyField = Assert.IsType<FieldInfo>(typeof(UIElement).GetField(
                "IsMouseOverPropertyKey", BindingFlags.Static | BindingFlags.NonPublic), exactMatch: false);
            DependencyPropertyKey key = Assert.IsType<DependencyPropertyKey>(keyField.GetValue(null));
            Type flagsType = Assert.IsType<Type>(typeof(UIElement).Assembly.GetType("System.Windows.CoreFlags"), exactMatch: false);
            MethodInfo writeFlag = Assert.IsType<MethodInfo>(typeof(UIElement).GetMethod(
                "WriteFlag", BindingFlags.Instance | BindingFlags.NonPublic), exactMatch: false);
            _ = writeFlag.Invoke(element, [Enum.Parse(flagsType, "IsMouseOverCache"), value]);
            element.SetValue(key, value);
            Assert.Equal(value, element.IsMouseOver);
        }
    }
}
