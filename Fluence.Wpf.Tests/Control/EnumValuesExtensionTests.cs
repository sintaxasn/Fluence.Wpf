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
using System.Collections;
using System.ComponentModel.Design;
using System.Linq;
using System.Windows.Input;
using Xunit;

namespace Fluence.Wpf.Tests.Control
{
    public sealed class EnumValuesExtensionTests
    {
        [Flags]
        private enum SampleOptions
        {
            None = 0,
            First = 1,
            Second = 2,
        }

        [Fact]
        public void ProvidesReadOnlyTypedValuesAndRetainsAliases()
        {
            using ServiceContainer provider = new();
            Markup.EnumValuesExtension extension = new(typeof(SampleOptions));
            IList values = Assert.IsType<IList>(extension.ProvideValue(provider), exactMatch: false);
            Assert.True(values.IsReadOnly);
            Assert.Equal([SampleOptions.None, SampleOptions.First, SampleOptions.Second], values.Cast<SampleOptions>());
            extension.EnumType = typeof(Key);
            IList keyValues = Assert.IsType<IList>(extension.ProvideValue(provider), exactMatch: false);
            Assert.Equal(2, keyValues.Cast<Key>().Count(static key => key is Key.Return));
        }

        [Fact]
        public void NullableEnumStartsWithNullAndInvalidTypeFails()
        {
            using ServiceContainer provider = new();
            Markup.EnumValuesExtension extension = new(typeof(SampleOptions?));
            IList values = Assert.IsType<IList>(extension.ProvideValue(provider), exactMatch: false);
            Assert.Null(values[0]);
            Assert.Equal(SampleOptions.None, values[1]);
            extension.EnumType = typeof(string);
            _ = Assert.Throws<InvalidOperationException>(() => extension.ProvideValue(provider));
        }
    }
}
