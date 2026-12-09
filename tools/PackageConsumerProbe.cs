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
 * ARISING IN ANY WAY OUT OF THE USE OF THIS SOFTWARE, EVEN IF ADVISED OF THE
 * POSSIBILITY OF SUCH DAMAGE.
 */

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Resources;
using Fluence.Wpf;

namespace Fluence.PackageConsumer
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application app = new Application();
            ApplicationThemeManager.Apply(ApplicationTheme.Light);
            SolidColorBrush lightForeground = GetForeground(app);

            Type[] samples = typeof(Program).Assembly.GetTypes()
                .Where(type => !type.IsAbstract && typeof(UserControl).IsAssignableFrom(type))
                .ToArray();
            int expectedCount = int.Parse(args[0], CultureInfo.InvariantCulture);
            if (samples.Length != expectedCount)
            {
                throw new InvalidOperationException($"Found {samples.Length} compiled samples, expected {expectedCount}.");
            }

            List<Exception> sampleErrors = new List<Exception>();
            foreach (Type sample in samples)
            {
                try
                {
                    UserControl content = (UserControl)Activator.CreateInstance(sample)!;
                    content.Measure(new Size(800, 600));
                    content.Arrange(new Rect(0, 0, 800, 600));
                }
                catch (Exception exception)
                {
                    sampleErrors.Add(new InvalidOperationException($"The copied Gallery sample {sample.FullName} did not initialize.", exception));
                }
            }
            if (sampleErrors.Count > 0)
            {
                throw new AggregateException("One or more copied Gallery samples failed to initialize.", sampleErrors);
            }

            foreach (string asset in args.Skip(1))
            {
                StreamResourceInfo resource = Application.GetResourceStream(new Uri("/" + asset, UriKind.Relative))
                    ?? throw new InvalidOperationException("Missing compiled sample asset " + asset);
                using (resource.Stream)
                {
                    BitmapFrame image = BitmapFrame.Create(resource.Stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                    if (image.PixelWidth <= 0 || image.PixelHeight <= 0)
                    {
                        throw new InvalidOperationException("Invalid compiled sample asset " + asset);
                    }
                }
            }

            ApplicationThemeManager.Apply(ApplicationTheme.Dark);
            if (GetForeground(app).Color == lightForeground.Color)
            {
                throw new InvalidOperationException("The packaged Light and Dark foregrounds did not change.");
            }

            Console.WriteLine($"Loaded a packaged WPF application and initialized {samples.Length} copied Gallery samples.");
        }

        private static SolidColorBrush GetForeground(Application app)
        {
            return app.TryFindResource("TextFillColorPrimaryBrush") as SolidColorBrush
                ?? throw new InvalidOperationException("The packaged theme could not load the primary text brush.");
        }
    }
}
