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
using Fluence.Wpf.Tests.Infrastructure;
using Xunit;

namespace Fluence.Wpf.Tests.Control
{
    /// <summary>
    /// Tests parsing and evaluating expressions entered in a number box.
    /// </summary>
    public sealed class NumberBoxExpressionTests
    {
        /// <summary>
        /// NumberBox evaluates expression operators in WinUI precedence order.
        /// </summary>
        /// <param name="expression">The input expression to evaluate.</param>
        /// <param name="expected">The expected result for these inputs.</param>
        [Theory]
        [InlineData("2+3*4", 14.0)]
        [InlineData("(2+3)*4", 20.0)]
        [InlineData(" -(2 + 3) * +2 ", -10.0)]
        [InlineData("1e-2+3", 3.01)]
        [InlineData("2^3^2", 64.0)]
        public Task ExpressionsUseWinUiOperatorPrecedenceAsync(string expression, double expected)
        {
            return WpfTestSta.RunOnStaAsync(() =>
            {
                Controls.NumberBox box = new()
                {
                    AcceptsExpression = true,
                    Language = XmlLanguage.GetLanguage("en-US"),
                    Text = expression,
                };

                Assert.True(box.TryParseText());
                Assert.Equal(expected, box.Value, precision: 8);
                Assert.Equal(box.Value.ToString(CultureInfo.GetCultureInfo("en-US")), box.Text);
            });
        }

        /// <summary>
        /// Numbers in expressions use the input language's number format.
        /// </summary>
        [Fact]
        public Task ExpressionsUseTheInputLanguageForNumbersAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.NumberBox box = new()
                {
                    AcceptsExpression = true,
                    Language = XmlLanguage.GetLanguage("fr-FR"),
                    Text = "1,5 + 2,25",
                };

                Assert.True(box.TryParseText());
                Assert.Equal(3.75, box.Value);
                Assert.Equal("3,75", box.Text);

                box.Language = XmlLanguage.GetLanguage("en-US");
                box.Value = 1.5;
                Assert.Equal("1.5", box.Text);
                box.Language = XmlLanguage.GetLanguage("de-DE");
                Assert.Equal("1,5", box.Text);
                Assert.True(box.TryParseText());
                Assert.Equal(1.5, box.Value);

                box.Text = "2,5 + 0,5";
                box.Language = XmlLanguage.GetLanguage("fr-FR");
                Assert.Equal("2,5 + 0,5", box.Text);
                Assert.True(box.TryParseText());
                Assert.Equal(3.0, box.Value);
            });
        }

        /// <summary>
        /// Committing an invalid expression preserves the last committed value.
        /// </summary>
        /// <param name="expression">The input expression to evaluate.</param>
        [Theory]
        [InlineData("1/0")]
        [InlineData("2^1024")]
        [InlineData("(2+3")]
        [InlineData("2(3)")]
        [InlineData("1\0+2")]
        [InlineData("NaN")]
        public Task InvalidExpressionsKeepTheCommittedValueAsync(string expression)
        {
            return WpfTestSta.RunOnStaAsync(() =>
            {
                Controls.NumberBox box = new()
                {
                    AcceptsExpression = true,
                    Value = 7,
                    Text = expression,
                };

                Assert.False(box.TryParseText());
                Assert.Equal(7, box.Value);
                Assert.Equal(expression, box.Text);
            });
        }

        /// <summary>
        /// Excessively long or deeply nested expressions leave the value intact.
        /// </summary>
        [Fact]
        public Task LongOrDeepExpressionsLeaveValueIntactAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.NumberBox box = new() { AcceptsExpression = true, Value = 7, Text = new('1', 513) };

                Assert.False(box.TryParseText());
                box.Text = new string('(', 33) + "1" + new string(')', 33);
                Assert.False(box.TryParseText());
                Assert.Equal(7, box.Value);
            });
        }

        /// <summary>
        /// Committing the same value reformats the text and preserves the value binding.
        /// </summary>
        [Fact]
        public Task SameValueIsFormattedAndValueBindingSurvivesCommitAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                FrameworkElement model = new() { Width = 3 };
                Controls.NumberBox box = new() { AcceptsExpression = true };
                _ = box.SetBinding(Controls.NumberBox.ValueProperty, new Binding(nameof(FrameworkElement.Width))
                {
                    Source = model,
                    Mode = BindingMode.TwoWay,
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
                });

                box.Text = "1+2";
                Assert.True(box.TryParseText());
                Assert.Equal("3", box.Text);
                box.Text = "2+2";
                Assert.True(box.TryParseText());
                Assert.Equal(4, model.Width);
                box.Maximum = 6;
                box.Text = "5+6";
                Assert.True(box.TryParseText());
                Assert.Equal(6, box.Value);
                Assert.Equal(6, model.Width);
                Assert.Equal("6", box.Text);
                Assert.True(BindingOperations.IsDataBound(box, Controls.NumberBox.ValueProperty));
                box.Text = " ";
                Assert.False(box.TryParseText());
                Assert.True(double.IsNaN(box.Value));
            });
        }

        /// <summary>
        /// With expressions disabled, NumberBox still accepts ordinary numeric input.
        /// </summary>
        [Fact]
        public Task DisabledExpressionsPreserveThePlainNumberPathAsync()
        {
            return WpfTestSta.RunOnStaAsync(static () =>
            {
                Controls.NumberBox box = new() { Value = 7, Text = "2+3" };
                Assert.False(box.TryParseText());
                Assert.Equal(7, box.Value);

                box.Text = "42";
                Assert.True(box.TryParseText());
                Assert.Equal(42, box.Value);

                box.Maximum = 5;
                box.Text = "8";
                Assert.True(box.TryParseText());
                Assert.Equal(5, box.Value);
                box.Maximum = 10;
                Assert.Equal(8, box.Value);
            });
        }
    }
}
