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
using System.Windows.Controls;
using System.Windows.Data;

namespace Fluence.Wpf.Controls
{
    internal sealed class RadioButtonsOptionPresenter : ContentPresenter
    {
        public static readonly DependencyProperty IsOptionEnabledProperty =
            DependencyProperty.Register(nameof(IsOptionEnabled), typeof(bool), typeof(RadioButtonsOptionPresenter),
                new PropertyMetadata(defaultValue: true));

        public bool IsOptionEnabled => (bool)GetValue(IsOptionEnabledProperty);

        public DataTemplate? GeneratedTemplate { get; set; }

        protected override DataTemplate ChooseTemplate()
        {
            // The default UIElement template presents an authored radio unchanged, including its DataContext.
            return Content is System.Windows.Controls.RadioButton || GeneratedTemplate is null
                ? base.ChooseTemplate()
                : GeneratedTemplate;
        }

        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);

            if (e.Property != ContentProperty)
            {
                return;
            }

            if (e.NewValue is System.Windows.Controls.RadioButton radio)
            {
                // Disable container input without feeding IsEnabled back into the same radio.
                _ = SetBinding(IsOptionEnabledProperty, new Binding(nameof(IsEnabled)) { Source = radio });
            }
            else
            {
                BindingOperations.ClearBinding(this, IsOptionEnabledProperty);
            }
        }
    }
}
