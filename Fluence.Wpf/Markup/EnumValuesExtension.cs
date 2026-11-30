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
using System.Windows.Markup;

namespace Fluence.Wpf.Markup
{
    /// <summary>
    /// Provides a read-only sequence of enum constants in their underlying numeric order.
    /// </summary>
    /// <remarks>
    /// Aliases retain their positions in the enumeration. A nullable enum adds a null entry at the beginning.
    /// </remarks>
    [MarkupExtensionReturnType(typeof(System.Collections.IEnumerable))]
    public sealed class EnumValuesExtension : MarkupExtension
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="EnumValuesExtension"/> class.
        /// </summary>
        public EnumValuesExtension()
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="EnumValuesExtension"/> class with an enum type.
        /// </summary>
        /// <param name="enumType">An enum or a nullable enum type.</param>
        public EnumValuesExtension(Type enumType)
        {
            EnumType = enumType;
        }

        /// <summary>
        /// Gets or sets the enum or nullable enum type to enumerate.
        /// </summary>
        [ConstructorArgument("enumType")]
        public Type? EnumType { get; set; }

        /// <inheritdoc />
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            Type? nullableType = EnumType is Type declaredType ? Nullable.GetUnderlyingType(declaredType) : null;
            Type? enumType = nullableType ?? EnumType;
            if (enumType?.IsEnum is not true)
            {
                throw new InvalidOperationException("EnumValues requires an enum or nullable enum type.");
            }

            Array values = Enum.GetValues(enumType);
            int offset = nullableType is null ? 0 : 1;
            object?[] items = new object?[values.Length + offset];
            values.CopyTo(items, offset);
            return Array.AsReadOnly(items);
        }
    }
}
