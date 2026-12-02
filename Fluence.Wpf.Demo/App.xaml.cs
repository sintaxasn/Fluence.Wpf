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
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Fluence.Wpf.Demo.Pages;
using Fluence.Wpf.Helpers;

namespace Fluence.Wpf.Demo
{
    internal sealed partial class App : Application
    {
        private const string SmokeTestArgument = "--smoke-test";
        private static readonly Uri DemoSharedStylesUri = new(
            "/Fluence.Wpf.Demo;component/Resources/DemoSharedStyles.xaml",
            UriKind.Relative);

        /// <summary>
        /// Application entry point. Initializes the theme engine, applies the system accent
        /// color, merges shared demo styles, and shows the main gallery window. The startup
        /// sequence is: apply theme (seeds all three resource-dictionary slots) -&gt; apply accent
        /// -&gt; load demo shared styles -&gt; show window.
        /// </summary>
        /// <param name="e">The startup event arguments.</param>
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            if (IsSmokeTest(e.Args))
            {
                ShutdownMode = ShutdownMode.OnExplicitShutdown;
                DispatcherCallbacks.Post(Dispatcher, RunSmokeTest, DispatcherPriority.ApplicationIdle);
                return;
            }

            _ = OpenGallery(smokeTest: false);
        }

        private MainWindow OpenGallery(bool smokeTest)
        {
            ApplicationThemeManager.Apply(ApplicationTheme.Auto, WindowBackdropType.Mica);
            ApplicationAccentColorManager.ApplySystemAccent();
            LoadDemoSharedStyles();

            MainWindow mainWindow = new();
            if (smokeTest)
            {
                mainWindow.ShowActivated = false;
                mainWindow.ShowInTaskbar = false;
                mainWindow.Opacity = 0;
            }

            MainWindow = mainWindow;
            mainWindow.SourceInitialized += (_, _) => mainWindow.FitStartupWindowToWorkArea();
            // Create the source before Show so WPF centers the window using its fitted size.
            _ = new WindowInteropHelper(mainWindow).EnsureHandle();
            mainWindow.Show();
            return mainWindow;
        }

        [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "The executable smoke test reports any startup or navigation failure through its exit code.")]
        private void RunSmokeTest()
        {
            List<InvalidOperationException> bitmapFailures = [];

            void RecordBitmapFailure(object? sender, FirstChanceExceptionEventArgs e)
            {
                if (Dispatcher.CheckAccess() && e.Exception is InvalidOperationException error &&
                    (error.TargetSite?.DeclaringType == typeof(BitmapImage) ||
                     error.StackTrace?.IndexOf("System.Windows.Media.Imaging.BitmapImage.", StringComparison.Ordinal) >= 0))
                {
                    bitmapFailures.Add(error);
                }
            }

            int exitCode;
            AppDomain.CurrentDomain.FirstChanceException += RecordBitmapFailure;
            try
            {
                MainWindow mainWindow = OpenGallery(smokeTest: true);
                foreach (DemoNavigationItem item in DemoNavigationCatalog.Items)
                {
                    ExerciseSmokePage(mainWindow, item);
                }

                ExerciseSmokePage(mainWindow, DemoNavigationCatalog.SettingsItem);
                ExerciseSmokeChrome(mainWindow);
                ApplicationThemeManager.Apply(ApplicationTheme.HighContrast);
                ApplicationThemeManager.Apply(ApplicationTheme.Light);
                DrainDispatcher(mainWindow.Dispatcher);

                if (bitmapFailures.Count is not 0)
                {
                    throw new InvalidOperationException("Gallery navigation raised a BitmapImage exception.", bitmapFailures[0]);
                }

                Console.WriteLine("Fluence Gallery smoke test passed.");
                exitCode = 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error);
                exitCode = 1;
            }
            finally
            {
                AppDomain.CurrentDomain.FirstChanceException -= RecordBitmapFailure;
            }

            Shutdown(exitCode);
        }

        private static void ExerciseSmokePage(MainWindow mainWindow, DemoNavigationItem item)
        {
            mainWindow.NavigateTo(item.Route);
            mainWindow.UpdateLayout();
            DrainDispatcher(mainWindow.Dispatcher);
            if (mainWindow.PageFrame.Content is not Page page || page.GetType() != item.PageType || !page.IsLoaded)
            {
                throw new InvalidOperationException($"Gallery route '{item.Route}' did not load {item.PageType.Name}.");
            }

            if (page is GalleryIconsPage)
            {
                RealizeIconsList(page);
            }

            if (page is GalleryToolkitExtensionsPage &&
                (page.FindName("CropSample") is not Controls.ImageCropper cropper ||
                 cropper.GetCroppedBitmap() is not { PixelWidth: > 0, PixelHeight: > 0 }))
            {
                throw new InvalidOperationException($"Gallery route '{item.Route}' did not produce a cropped bitmap.");
            }

            ExerciseSmokePageThemes(mainWindow);
        }

        private static void ExerciseSmokePageThemes(MainWindow mainWindow)
        {
            ApplicationThemeManager.Apply(ApplicationTheme.Light);
            mainWindow.UpdateLayout();
            DrainDispatcher(mainWindow.Dispatcher);

            ApplicationThemeManager.Apply(ApplicationTheme.Dark);
            mainWindow.UpdateLayout();
            DrainDispatcher(mainWindow.Dispatcher);
        }

        private static void ExerciseSmokeChrome(MainWindow mainWindow)
        {
            ApplicationAccentColorManager.ApplyCustomAccent(Color.FromRgb(0xC3, 0x00, 0x52));
            mainWindow.UpdateLayout();
            DrainDispatcher(mainWindow.Dispatcher);

            ApplySmokeBackdrop(mainWindow, WindowBackdropType.Mica);
            ApplySmokeBackdrop(mainWindow, WindowBackdropType.Acrylic);
            ApplySmokeBackdrop(mainWindow, WindowBackdropType.Tabbed);
            ApplySmokeBackdrop(mainWindow, WindowBackdropType.None);

            ApplicationAccentColorManager.ApplySystemAccent();
        }

        private static void ApplySmokeBackdrop(MainWindow mainWindow, WindowBackdropType backdrop)
        {
            mainWindow.SystemBackdropType = backdrop;
            ApplicationThemeManager.Apply(ApplicationTheme.Light, backdrop);
            mainWindow.UpdateLayout();
            DrainDispatcher(mainWindow.Dispatcher);
        }

        private void LoadDemoSharedStyles()
        {
            Resources.MergedDictionaries.Add(new ResourceDictionary { Source = DemoSharedStylesUri });
        }

        private static void RealizeIconsList(DependencyObject root)
        {
            ListView list = FindVisualChildByName<ListView>(root, "IconCatalogList") ?? throw new InvalidOperationException("The Icons page did not create IconCatalogList.");
            _ = list.ApplyTemplate();
            list.UpdateLayout();
            if (list.Items.Count is 0)
            {
                throw new InvalidOperationException("The Icons page did not load any icon rows.");
            }

            list.ScrollIntoView(list.Items[0]);
            list.UpdateLayout();

            if (list.ItemContainerGenerator.ContainerFromIndex(0) is not FrameworkElement firstContainer)
            {
                throw new InvalidOperationException("The Icons page did not realize the first icon row.");
            }

            _ = firstContainer.ApplyTemplate();
            firstContainer.UpdateLayout();

            int lastIndex = list.Items.Count - 1;
            list.ScrollIntoView(list.Items[lastIndex]);
            list.UpdateLayout();
            DrainDispatcher(list.Dispatcher);

            if (list.ItemContainerGenerator.ContainerFromIndex(lastIndex) is not FrameworkElement lastContainer)
            {
                throw new InvalidOperationException("The Icons page did not realize the final icon row after scrolling.");
            }

            _ = lastContainer.ApplyTemplate();
            lastContainer.UpdateLayout();
        }

        private static T? FindVisualChildByName<T>(DependencyObject root, string name)
            where T : FrameworkElement
        {
            if (root is null)
            {
                return null;
            }

            if (root is T rootElement && string.Equals(rootElement.Name, name, StringComparison.Ordinal))
            {
                return rootElement;
            }

            int childCount = VisualTreeHelper.GetChildrenCount(root);
            for (int i = 0; i < childCount; i++)
            {
                T? match = FindVisualChildByName<T>(VisualTreeHelper.GetChild(root, i), name);
                if (match is not null)
                {
                    return match;
                }
            }

            return null;
        }

        [SuppressMessage("Usage", "VSTHRD001:Avoid legacy thread switching APIs", Justification = "The synchronous smoke host waits for queued layout and rendering work on its own WPF dispatcher.")]
        private static void DrainDispatcher(Dispatcher dispatcher)
        {
            _ = dispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(static delegate { }));
        }

        private static bool IsSmokeTest(string[] args)
        {
            if (args is null)
            {
                return false;
            }

            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], SmokeTestArgument, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
