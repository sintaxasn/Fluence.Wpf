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

using System.Globalization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;
using System.Windows.Markup;
using System.Windows.Media;
using Fluence.Wpf.Controls;
using Fluence.Wpf.Converters;
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests selection and presentation of matching cases.
    /// </summary>
    public sealed class SwitchPresenterTests : IClassFixture<LightThemeFixture>
    {
        /// <summary>
        /// Creates a test instance using the light-theme fixture shared by this class.
        /// </summary>
        /// <param name="fixture">The light-theme fixture shared by this test class.</param>
        public SwitchPresenterTests(LightThemeFixture fixture)
        {
            _ = fixture;
        }

        /// <summary>
        /// The presenter distinguishes a null case from a missing match and reevaluates changed cases.
        /// </summary>
        [Fact]
        public Task Presenter_DistinguishesNullFromMissingAndReevaluatesCasesAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                SwitchPresenter presenter = new() { DefaultContent = "Default" };
                SwitchCase first = new() { Value = "Ready", Content = "First" };
                presenter.Cases.Add(first);
                presenter.Cases.Add(new SwitchCase { Value = "Ready", Content = "Second" });
                presenter.Cases.Add(new SwitchCase { Value = null, Content = "Empty" });

                Assert.Equal("Default", presenter.Content);
                presenter.Value = null;
                Assert.Equal("Empty", presenter.Content);
                presenter.Value = "Ready";
                Assert.Equal("First", presenter.Content);

                first.Value = "Other";
                Assert.Equal("Second", presenter.Content);
                presenter.Value = "Other";
                first.Content = "Changed";
                Assert.Equal("Changed", presenter.Content);
                presenter.ClearValue(SwitchPresenter.ValueProperty);
                Assert.Equal("Default", presenter.Content);
            });
        }

        /// <summary>
        /// Each switch presenter instantiates a shared template independently.
        /// </summary>
        [Fact]
        public Task Presenter_AppliesSharedTemplateIndependentlyAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                const string markup = """<DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"><TextBlock Text="{Binding}" /></DataTemplate>""";
                DataTemplate template = Assert.IsType<DataTemplate>(XamlReader.Parse(markup));
                SwitchCase shared = new() { Value = "Ready", Content = "Item", ContentTemplate = template };
                System.Windows.Controls.Border model = new() { Tag = "Ready" };
                SwitchPresenter left = new() { DataContext = model, DefaultContent = "Default" };
                SwitchPresenter right = new() { DataContext = model };
                _ = left.SetBinding(SwitchPresenter.ValueProperty, new Binding(nameof(FrameworkElement.Tag)));
                _ = right.SetBinding(SwitchPresenter.ValueProperty, new Binding(nameof(FrameworkElement.Tag)));
                left.Cases.Add(shared);
                right.Cases.Add(shared);

                left.Measure(new Size(200, 40));
                right.Measure(new Size(200, 40));
                WpfTestSta.DrainDispatcher(left.Dispatcher);
                Assert.Equal("Item", left.Content);
                Assert.Equal("Item", right.Content);
                Assert.Same(template, left.ContentTemplate);
                Assert.Same(template, right.ContentTemplate);
                System.Windows.Controls.ContentPresenter leftHost = Assert.IsType<System.Windows.Controls.ContentPresenter>(VisualTreeHelper.GetChild(left, 0));
                System.Windows.Controls.ContentPresenter rightHost = Assert.IsType<System.Windows.Controls.ContentPresenter>(VisualTreeHelper.GetChild(right, 0));
                System.Windows.Controls.TextBlock first = Assert.IsType<System.Windows.Controls.TextBlock>(VisualTreeHelper.GetChild(leftHost, 0));
                System.Windows.Controls.TextBlock second = Assert.IsType<System.Windows.Controls.TextBlock>(VisualTreeHelper.GetChild(rightHost, 0));
                Assert.NotSame(first, second);
                Assert.Equal("Item", first.Text);
                Assert.Equal("Item", second.Text);
                Assert.Same(model, left.DataContext);

                model.Tag = "Missing";
                WpfTestSta.DrainDispatcher(left.Dispatcher);
                Assert.Equal("Default", left.Content);
            });
        }

        /// <summary>
        /// A switch presenter preserves another owner's existing element ownership.
        /// </summary>
        [Fact]
        public Task Presenter_CannotStealAnElementFromAnotherOwnerAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                System.Windows.Controls.TextBlock element = new() { Text = "Owned" };
                SwitchCase shared = new() { Value = "Ready", Content = element };
                SwitchPresenter first = new() { Value = "Ready" };
                SwitchPresenter second = new() { Value = "Ready", DefaultContent = "Fallback" };
                first.Cases.Add(shared);
                second.Cases.Add(shared);
                second.Cases.Add(new SwitchCase { Value = "Ready", Content = "Later match" });

                Assert.Same(element, first.Content);
                Assert.Equal("Fallback", second.Content);
                Assert.Same(first, LogicalTreeHelper.GetParent(element));

                first.Value = "Released";
                second.Value = "Retry";
                second.Value = "Ready";
                Assert.Same(element, second.Content);
                Assert.Same(second, LogicalTreeHelper.GetParent(element));

                System.Windows.Controls.TextBlock outside = new() { Text = "Outside" };
                System.Windows.Controls.StackPanel host = new();
                _ = host.Children.Add(outside);
                first.DefaultContent = outside;
                Assert.Null(first.Content);
                Assert.Same(host, LogicalTreeHelper.GetParent(outside));
            });
        }

        /// <summary>
        /// The converter selects the first matching case and preserves its input.
        /// </summary>
        [Fact]
        public Task Converter_UsesFirstCaseAndLeavesSourceUntouchedAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                SwitchConverter converter = new() { DefaultValue = "Unknown" };
                converter.Cases.Add(new SwitchCase { Value = null, Content = "Missing" });
                converter.Cases.Add(new SwitchCase { Value = 4, Content = "First" });
                converter.Cases.Add(new SwitchCase { Value = 4, Content = "Second" });

                Assert.Equal("First", converter.Convert(4, typeof(string), parameter: null, CultureInfo.InvariantCulture));
                Assert.Equal("Missing", converter.Convert(value: null, typeof(string), parameter: null, CultureInfo.InvariantCulture));
                Assert.Equal("Unknown", converter.Convert(DependencyProperty.UnsetValue, typeof(string), parameter: null, CultureInfo.InvariantCulture));
                Assert.Same(Binding.DoNothing, converter.ConvertBack("First", typeof(int), parameter: null, CultureInfo.InvariantCulture));

                System.Windows.Controls.TextBlock element = new();
                converter.Cases.Add(new SwitchCase { Value = "Visual", Content = element });
                Assert.Equal("Unknown", converter.Convert("Visual", typeof(object), parameter: null, CultureInfo.InvariantCulture));
                converter.DefaultValue = element;
                Assert.Same(DependencyProperty.UnsetValue, converter.Convert("Visual", typeof(object), parameter: null, CultureInfo.InvariantCulture));
            });
        }
    }
}
