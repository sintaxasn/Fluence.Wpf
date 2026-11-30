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
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Fluence.WindowProbe
{
    // Screen pixels are observed only for this process's foreground, visible client HWND.
    // Ownership sampling is a guard, not proof against every shaped or transparent overlay.
    internal static class PairedCapture
    {
        private const int Srccopy = 0x00CC0020;
        private const uint MonitorDefaultToNull = 0;

        internal static string TryCapture(Window window, IntPtr hwnd, string prefix)
        {
            try
            {
                if (!NativeMethods.GetClientRect(hwnd, out Rect client))
                {
                    return "rejected: client bounds unavailable";
                }

                Point origin = new();
                if (!NativeMethods.ClientToScreen(hwnd, ref origin))
                {
                    return "rejected: client origin unavailable";
                }
                client.Right += origin.X;
                client.Bottom += origin.Y;
                client.Left = origin.X;
                client.Top = origin.Y;

                int width = client.Right - client.Left;
                int height = client.Bottom - client.Top;
                if (width <= 0 || height <= 0 || width > 8192 || height > 8192)
                {
                    return "rejected: invalid client dimensions";
                }

                Point[] points = SamplePoints(client.Left, client.Top, width, height);
                IntPtr monitor = NativeMethods.MonitorFromPoint(points[0], MonitorDefaultToNull);
                uint dpi = NativeMethods.GetDpiForWindow(hwnd);
                if (dpi == 0)
                {
                    return "rejected: window DPI unavailable";
                }

                if (!Guard(hwnd, points, monitor))
                {
                    return "rejected: visibility, foreground, monitor, or sampled ownership changed";
                }

                IntPtr screen = NativeMethods.GetDC(IntPtr.Zero);
                if (screen == IntPtr.Zero)
                {
                    return "rejected: screen DC unavailable";
                }

                IntPtr memory = IntPtr.Zero;
                IntPtr bitmap = IntPtr.Zero;
                IntPtr previous = IntPtr.Zero;
                BitmapSource screenImage;
                try
                {
                    memory = NativeMethods.CreateCompatibleDC(screen);
                    bitmap = NativeMethods.CreateCompatibleBitmap(screen, width, height);
                    if (memory == IntPtr.Zero || bitmap == IntPtr.Zero)
                    {
                        return "rejected: GDI bitmap unavailable";
                    }

                    previous = NativeMethods.SelectObject(memory, bitmap);
                    if (previous == IntPtr.Zero || !NativeMethods.BitBlt(memory, 0, 0, width, height, screen, client.Left, client.Top, Srccopy))
                    {
                        return "rejected: BitBlt failed";
                    }

                    screenImage = Imaging.CreateBitmapSourceFromHBitmap(bitmap, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                    screenImage.Freeze();
                }
                finally
                {
                    if (previous != IntPtr.Zero && memory != IntPtr.Zero)
                    {
                        _ = NativeMethods.SelectObject(memory, previous);
                    }

                    if (bitmap != IntPtr.Zero)
                    {
                        _ = NativeMethods.DeleteObject(bitmap);
                    }

                    if (memory != IntPtr.Zero)
                    {
                        _ = NativeMethods.DeleteDC(memory);
                    }

                    _ = NativeMethods.ReleaseDC(IntPtr.Zero, screen);
                }

                if (window.Content is not Visual visual || window.Content is not FrameworkElement content)
                {
                    return "rejected: content visual unavailable";
                }

                PresentationSource? source = PresentationSource.FromVisual(visual);
                if (source?.CompositionTarget is null)
                {
                    return "rejected: visual presentation source unavailable";
                }

                Matrix scale = source.CompositionTarget.TransformToDevice;
                int visualWidth = (int)Math.Ceiling(content.ActualWidth * scale.M11);
                int visualHeight = (int)Math.Ceiling(content.ActualHeight * scale.M22);
                if (visualWidth <= 0 || visualHeight <= 0)
                {
                    return "rejected: visual dimensions unavailable";
                }

                RenderTargetBitmap visualImage = new(visualWidth, visualHeight, 96 * scale.M11, 96 * scale.M22, PixelFormats.Pbgra32);
                visualImage.Render(visual);
                Point afterOrigin = new();
                if (!Guard(hwnd, points, monitor) || NativeMethods.GetDpiForWindow(hwnd) != dpi || !NativeMethods.GetClientRect(hwnd, out Rect after) ||
                    !NativeMethods.ClientToScreen(hwnd, ref afterOrigin) || afterOrigin.X != client.Left || afterOrigin.Y != client.Top ||
                    after.Right != width || after.Bottom != height)
                {
                    return "rejected: capture conditions changed";
                }

                string timestamp = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
                Save(prefix + ".visual.png", visualImage);
                Save(prefix + ".composed-client.png", screenImage);
                // The diagnostic runs synchronously on the UI dispatcher before the probe closes.
#pragma warning disable MA0045
                File.WriteAllText(prefix + ".capture.txt",
                    "UTC=" + timestamp + Environment.NewLine +
                    "HWND=0x" + hwnd.ToInt64().ToString("X", CultureInfo.InvariantCulture) + Environment.NewLine +
                    "screenMethod=GetDC(NULL)+BitBlt; visible composed desktop client pixels" + Environment.NewLine +
                    "visualMethod=RenderTargetBitmap(window.Content)" + Environment.NewLine +
                    "clientPhysical=" + client.Left.ToString(CultureInfo.InvariantCulture) + "," + client.Top.ToString(CultureInfo.InvariantCulture) + "," + width.ToString(CultureInfo.InvariantCulture) + "," + height.ToString(CultureInfo.InvariantCulture) + Environment.NewLine +
                    "visualPixels=" + visualWidth.ToString(CultureInfo.InvariantCulture) + "x" + visualHeight.ToString(CultureInfo.InvariantCulture) + Environment.NewLine +
                    "dpi=" + dpi.ToString(CultureInfo.InvariantCulture) + Environment.NewLine +
                    "dpiScale=" + scale.M11.ToString(CultureInfo.InvariantCulture) + "," + scale.M22.ToString(CultureInfo.InvariantCulture) + Environment.NewLine +
                    "guard=foreground, visible, not minimized, same monitor, 25 sampled points, stable bounds" + Environment.NewLine);
#pragma warning restore MA0045
                return "saved: " + prefix;
            }
#pragma warning disable CA1031 // Diagnostic failures are reported in the NDJSON phase rather than crashing the probe.
            catch (Exception exception)
            {
                return "failed: " + exception.GetType().Name + ": " + exception.Message;
            }
#pragma warning restore CA1031
        }

        private static bool Guard(IntPtr hwnd, Point[] points, IntPtr monitor)
        {
            if (monitor == IntPtr.Zero || NativeMethods.GetForegroundWindow() != hwnd || !NativeMethods.IsWindowVisible(hwnd) || NativeMethods.IsIconic(hwnd) ||
                NativeMethods.DwmGetWindowAttribute(hwnd, 14, out int cloaked, sizeof(int)) < 0 || cloaked is not 0)
            {
                return false;
            }

            foreach (Point point in points)
            {
                IntPtr hit = NativeMethods.WindowFromPoint(point);
                if (NativeMethods.GetAncestor(hit, 2) != hwnd || NativeMethods.MonitorFromPoint(point, MonitorDefaultToNull) != monitor)
                {
                    return false;
                }
            }

            return true;
        }

        private static Point[] SamplePoints(int left, int top, int width, int height)
        {
            Point[] points = new Point[25];
            for (int y = 0; y < 5; y++)
            {
                for (int x = 0; x < 5; x++)
                {
                    points[(y * 5) + x] = new Point { X = left + ((width - 1) * ((2 * x) + 1) / 10), Y = top + ((height - 1) * ((2 * y) + 1) / 10) };
                }
            }

            return points;
        }

        private static void Save(string path, BitmapSource image)
        {
            PngBitmapEncoder encoder = new();
            encoder.Frames.Add(BitmapFrame.Create(image));
#pragma warning disable MA0045 // PNG encoding is synchronous and runs once on the UI dispatcher.
            using FileStream file = new(path, FileMode.Create, FileAccess.Write);
            encoder.Save(file);
#pragma warning restore MA0045
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Point { internal int X; internal int Y; }

        [StructLayout(LayoutKind.Sequential)]
        private struct Rect { internal int Left; internal int Top; internal int Right; internal int Bottom; }

#pragma warning disable SYSLIB1054
        private static class NativeMethods
        {
            [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
            [DllImport("dwmapi.dll")] internal static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out int value, int size);
            [DllImport("user32.dll")] internal static extern uint GetDpiForWindow(IntPtr hwnd);
            [DllImport("user32.dll")][return: MarshalAs(UnmanagedType.Bool)] internal static extern bool IsWindowVisible(IntPtr hwnd);
            [DllImport("user32.dll")][return: MarshalAs(UnmanagedType.Bool)] internal static extern bool IsIconic(IntPtr hwnd);
            [DllImport("user32.dll")] internal static extern IntPtr WindowFromPoint(Point point);
            [DllImport("user32.dll")] internal static extern IntPtr GetAncestor(IntPtr hwnd, uint flags);
            [DllImport("user32.dll")] internal static extern IntPtr MonitorFromPoint(Point point, uint flags);
            [DllImport("user32.dll")][return: MarshalAs(UnmanagedType.Bool)] internal static extern bool GetClientRect(IntPtr hwnd, out Rect rect);
            [DllImport("user32.dll")][return: MarshalAs(UnmanagedType.Bool)] internal static extern bool ClientToScreen(IntPtr hwnd, ref Point point);
            [DllImport("user32.dll")] internal static extern IntPtr GetDC(IntPtr hwnd);
            [DllImport("user32.dll")] internal static extern int ReleaseDC(IntPtr hwnd, IntPtr dc);
            [DllImport("gdi32.dll")] internal static extern IntPtr CreateCompatibleDC(IntPtr dc);
            [DllImport("gdi32.dll")] internal static extern IntPtr CreateCompatibleBitmap(IntPtr dc, int width, int height);
            [DllImport("gdi32.dll")] internal static extern IntPtr SelectObject(IntPtr dc, IntPtr bitmap);
            [DllImport("gdi32.dll")][return: MarshalAs(UnmanagedType.Bool)] internal static extern bool BitBlt(IntPtr target, int x, int y, int width, int height, IntPtr source, int sourceX, int sourceY, int operation);
            [DllImport("gdi32.dll")][return: MarshalAs(UnmanagedType.Bool)] internal static extern bool DeleteObject(IntPtr obj);
            [DllImport("gdi32.dll")][return: MarshalAs(UnmanagedType.Bool)] internal static extern bool DeleteDC(IntPtr dc);
        }
#pragma warning restore SYSLIB1054
    }
}
