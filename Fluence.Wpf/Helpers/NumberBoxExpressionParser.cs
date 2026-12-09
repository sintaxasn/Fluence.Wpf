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

namespace Fluence.Wpf.Helpers
{
    internal sealed class NumberBoxExpressionParser(string text, NumberFormatInfo format)
    {
        private const int MaxLength = 512;
        private const int MaxDepth = 32;

        private int _offset;

        internal static bool TryParse(string text, CultureInfo culture, out double value)
        {
            value = 0.0;
            if (text.Length > MaxLength)
            {
                return false;
            }

            NumberBoxExpressionParser parser = new(text, culture.NumberFormat);
            if (!parser.TryReadExpression(1, 0, out value))
            {
                return false;
            }

            parser.SkipWhitespace();
            return parser._offset == text.Length;
        }

        private bool TryReadExpression(int minimumPrecedence, int depth, out double value)
        {
            if (!TryReadOperand(depth, out value))
            {
                return false;
            }

            while (true)
            {
                SkipWhitespace();
                char operation = Current;
                int precedence = operation switch
                {
                    '+' or '-' => 1,
                    '*' or '/' => 2,
                    '^' => 3,
                    _ => 0,
                };

                if (precedence < minimumPrecedence)
                {
                    return true;
                }

                _offset++;
                // Advancing the right side's precedence makes every operator left-associative.
                // WinUI also evaluates operators with equal precedence from left to right.
                if (!TryReadExpression(precedence + 1, depth, out double right) ||
                    (operation is '/' && right is 0.0))
                {
                    return false;
                }

                value = operation switch
                {
                    '+' => value + right,
                    '-' => value - right,
                    '*' => value * right,
                    '/' => value / right,
                    _ => Math.Pow(value, right),
                };

                if (!IsFinite(value))
                {
                    return false;
                }
            }
        }

        private bool TryReadOperand(int depth, out double value)
        {
            value = 0.0;
            SkipWhitespace();
            bool negative = TryConsumeSign(format.NegativeSign, '-');
            if (!negative)
            {
                _ = TryConsumeSign(format.PositiveSign, '+');
            }

            SkipWhitespace();
            if (Current is '(')
            {
                _offset++;
                if (depth == MaxDepth || !TryReadExpression(1, depth + 1, out value) || Current is not ')')
                {
                    return false;
                }

                _offset++;
            }
            else if (!TryReadNumber(out value))
            {
                return false;
            }

            value = negative ? -value : value;
            return true;
        }

        private bool TryReadNumber(out double value)
        {
            int start = _offset;
            ReadDigits();
            while (TryConsumeGroupSeparator())
            {
                ReadDigits();
            }

            if (TryConsume(format.NumberDecimalSeparator))
            {
                ReadDigits();
            }

            // Scientific notation's optional sign belongs to the literal, not to the expression.
            if (Current is 'e' or 'E')
            {
                _offset++;
                if (!TryConsume(format.NegativeSign))
                {
                    _ = TryConsume(format.PositiveSign);
                }

                ReadDigits();
            }

            return double.TryParse(
                text[start.._offset],
                NumberStyles.Float | NumberStyles.AllowThousands,
                format,
                out value) && IsFinite(value);
        }

        private bool TryConsumeGroupSeparator()
        {
            string separator = format.NumberGroupSeparator;
            if (string.Equals(separator, format.NumberDecimalSeparator, StringComparison.Ordinal) ||
                !Matches(separator) ||
                _offset + separator.Length >= text.Length ||
                !IsDigit(text[_offset + separator.Length]))
            {
                return false;
            }

            _offset += separator.Length;
            return true;
        }

        private bool TryConsumeSign(string cultureSign, char operatorSign)
        {
            if (TryConsume(cultureSign))
            {
                return true;
            }

            if (Current == operatorSign)
            {
                _offset++;
                return true;
            }

            return false;
        }

        private bool TryConsume(string token)
        {
            if (!Matches(token))
            {
                return false;
            }

            _offset += token.Length;
            return true;
        }

        private bool Matches(string token)
        {
            return token.Length > 0 &&
                _offset + token.Length <= text.Length &&
                string.CompareOrdinal(text, _offset, token, 0, token.Length) is 0;
        }

        private void ReadDigits()
        {
            while (IsDigit(Current))
            {
                _offset++;
            }
        }

        private void SkipWhitespace()
        {
            while (char.IsWhiteSpace(Current))
            {
                _offset++;
            }
        }

        private char Current => _offset < text.Length ? text[_offset] : '\0';

        private static bool IsDigit(char value)
        {
            return value is >= '0' and <= '9';
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}
