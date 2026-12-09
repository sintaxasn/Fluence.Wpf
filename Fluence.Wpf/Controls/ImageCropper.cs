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
using System.ComponentModel;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Fluence.Wpf.Controls
{
    /// <summary>
    /// Allows moving and resizing a rectangular crop in the coordinate space of a WPF bitmap.
    /// </summary>
    /// <remarks>
    /// Use the arrow keys to move the crop by a source pixel, Shift with an arrow to resize it,
    /// Home to select the full image, or Escape to cancel a drag.
    /// </remarks>
    [TemplatePart(Name = PART_Image, Type = typeof(System.Windows.Controls.Image))]
    [TemplatePart(Name = PART_Overlay, Type = typeof(Canvas))]
    [TemplatePart(Name = PART_MoveThumb, Type = typeof(Thumb))]
    [TemplatePart(Name = PART_ResizeThumb, Type = typeof(Thumb))]
    [TemplatePart(Name = PART_ResetButton, Type = typeof(ButtonBase))]
    public sealed class ImageCropper : Control
    {
        private const string PART_Image = "PART_Image";
        private const string PART_Overlay = "PART_Overlay";
        private const string PART_MoveThumb = "PART_MoveThumb";
        private const string PART_ResizeThumb = "PART_ResizeThumb";
        private const string PART_ResetButton = "PART_ResetButton";
        private const double GripSize = 12;

        /// <summary>
        /// Identifies the <see cref="Source"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty SourceProperty =
            DependencyProperty.Register(nameof(Source), typeof(BitmapSource), typeof(ImageCropper), new PropertyMetadata(defaultValue: null, OnSourceChanged));

        /// <summary>
        /// Identifies the <see cref="CropRectangle"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty CropRectangleProperty =
            DependencyProperty.Register(
                nameof(CropRectangle),
                typeof(Rect),
                typeof(ImageCropper),
                new FrameworkPropertyMetadata(Rect.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnCropRectangleChanged, CoerceCropRectangle),
                IsValidCropRectangle);

        /// <summary>
        /// Identifies the <see cref="AspectRatio"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty AspectRatioProperty =
            DependencyProperty.Register(
                nameof(AspectRatio),
                typeof(double),
                typeof(ImageCropper),
                new PropertyMetadata(0.0, OnAspectRatioChanged),
                static value => value is double ratio && ratio >= 0 && IsFinite(ratio));

        /// <summary>
        /// Identifies the <see cref="Stretch"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty StretchProperty =
            DependencyProperty.Register(
                nameof(Stretch),
                typeof(Stretch),
                typeof(ImageCropper),
                new PropertyMetadata(Stretch.Uniform),
                static value => value is Stretch.None or Stretch.Fill or Stretch.Uniform or Stretch.UniformToFill);

        private System.Windows.Controls.Image? _image;
        private Canvas? _overlay;
        private Thumb? _moveThumb;
        private Thumb? _resizeThumb;
        private ButtonBase? _resetButton;
        private Thumb? _dragThumb;
        private Int32Rect _sourceBounds;
        private DispatcherOperation? _pendingSourceRefresh;
        private bool _isInitializing;
        private bool _dragging;
        private bool _resizing;
        private Rect _dragStart;
        private Point _dragPoint;

        static ImageCropper()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(ImageCropper), new FrameworkPropertyMetadata(typeof(ImageCropper)));
        }

        /// <summary>
        /// Initializes the crop surface.
        /// </summary>
        public ImageCropper()
        {
            LayoutUpdated += OnLayoutUpdated;
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        /// <summary>
        /// Gets or sets the input bitmap.
        /// </summary>
        public BitmapSource? Source
        {
            get => (BitmapSource?)GetValue(SourceProperty);
            set => SetValue(SourceProperty, value);
        }

        /// <summary>
        /// Gets or sets the selected rectangle in source pixels. An empty request selects the full bitmap before applying the aspect ratio.
        /// </summary>
        /// <remarks>
        /// A request outside the image is clipped to its bounds. If a request has no overlap,
        /// the effective rectangle is empty and the template offers a new full-image selection.
        /// The same reset is available when stretching clips the entire selection out of view.
        /// </remarks>
        public Rect CropRectangle
        {
            get => (Rect)GetValue(CropRectangleProperty);
            set => SetValue(CropRectangleProperty, value);
        }

        /// <summary>
        /// Gets or sets the required crop width divided by height. Zero allows an unrestricted aspect ratio.
        /// </summary>
        public double AspectRatio
        {
            get => (double)GetValue(AspectRatioProperty);
            set => SetValue(AspectRatioProperty, value);
        }

        /// <summary>
        /// Gets or sets how the source is fitted into the display area.
        /// </summary>
        public Stretch Stretch
        {
            get => (Stretch)GetValue(StretchProperty);
            set => SetValue(StretchProperty, value);
        }

        /// <summary>
        /// Creates a bitmap view of the selected area without copying the full input bitmap.
        /// </summary>
        /// <returns>The cropped bitmap or null when there is no nonempty selection.</returns>
        /// <remarks>Fractional bounds expand outward to include every touched source pixel.</remarks>
        public CroppedBitmap? GetCroppedBitmap()
        {
            if (_sourceBounds.IsEmpty)
            {
                RefreshSourceBounds();
            }

            if (Source is not BitmapSource source || CropRectangle is not { IsEmpty: false } crop)
            {
                return null;
            }

            int left = (int)Math.Floor(crop.Left);
            int top = (int)Math.Floor(crop.Top);
            int right = (int)Math.Min(_sourceBounds.Width, Math.Ceiling(crop.Right));
            int bottom = (int)Math.Min(_sourceBounds.Height, Math.Ceiling(crop.Bottom));
            return right > left && bottom > top
                ? new CroppedBitmap(source, new Int32Rect(left, top, right - left, bottom - top))
                : null;
        }

        /// <summary>
        /// Encodes the selected area as PNG and leaves the destination stream open.
        /// </summary>
        /// <param name="destination">The caller-owned writable output stream.</param>
        /// <returns>True if a crop was written, or false for an empty selection.</returns>
        /// <exception cref="ArgumentNullException">The destination is null.</exception>
        /// <exception cref="ArgumentException">The destination is read-only.</exception>
        public bool SaveCrop(Stream destination)
        {
            ArgumentNullException.ThrowIfNull(destination);
            if (!destination.CanWrite)
            {
                throw new ArgumentException("The destination stream must be writable.", nameof(destination));
            }

            CroppedBitmap? bitmap = GetCroppedBitmap();
            if (bitmap is null)
            {
                return false;
            }

            PngBitmapEncoder encoder = new();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            encoder.Save(destination);
            return true;
        }

        /// <inheritdoc />
        public override void BeginInit()
        {
            base.BeginInit();
            _isInitializing = true;
        }

        /// <inheritdoc />
        public override void EndInit()
        {
            _isInitializing = false;
            base.EndInit();
            ScheduleSourceRefresh();
        }

        /// <inheritdoc />
        public override void OnApplyTemplate()
        {
            EndSelection(cancel: true);
            WireThumb(_moveThumb, attach: false);
            WireThumb(_resizeThumb, attach: false);
            _resetButton?.Click -= OnResetButtonClick;

            base.OnApplyTemplate();
            _image = GetTemplateChild(PART_Image) as System.Windows.Controls.Image;
            _overlay = GetTemplateChild(PART_Overlay) as Canvas;
            _moveThumb = GetTemplateChild(PART_MoveThumb) as Thumb;
            _resizeThumb = GetTemplateChild(PART_ResizeThumb) as Thumb;
            WireThumb(_moveThumb, attach: true);
            WireThumb(_resizeThumb, attach: true);
            _resetButton = GetTemplateChild(PART_ResetButton) as ButtonBase;
            _resetButton?.Click += OnResetButtonClick;

            UpdateOverlay();
        }

        /// <inheritdoc />
        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new ImageCropperAutomationPeer(this);
        }

        /// <inheritdoc />
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Handled)
            {
                return;
            }

            ModifierKeys modifiers = Keyboard.Modifiers;
            if (modifiers is ModifierKeys.None && e.Key is Key.Escape && _dragging)
            {
                EndSelection(cancel: true);
                e.Handled = true;
            }
            else if (modifiers is ModifierKeys.None or ModifierKeys.Shift)
            {
                e.Handled = ApplySelectionKey(e.Key, modifiers is ModifierKeys.Shift);
            }
        }

        internal bool ApplySelectionKey(Key key, bool resize)
        {
            if (key is Key.Home && !resize && !_sourceBounds.IsEmpty)
            {
                ResetSelection();
                return true;
            }

            if (CropRectangle.IsEmpty || key is not (Key.Left or Key.Right or Key.Up or Key.Down))
            {
                return false;
            }

            double direction = key is Key.Left or Key.Up ? -1 : 1;
            Vector delta = key is Key.Left or Key.Right ? new Vector(direction, 0) : new Vector(0, direction);
            EditSelection(CropRectangle, delta, resize);
            return true;
        }

        internal void BeginSelection(Point position, bool resize)
        {
            _dragStart = CropRectangle;
            _dragPoint = position;
            _resizing = resize;
            _dragging = !_dragStart.IsEmpty;
        }

        internal void MoveSelection(Point position)
        {
            if (_dragging)
            {
                EditSelection(_dragStart, position - _dragPoint, _resizing);
            }
        }

        internal void EndSelection(bool cancel)
        {
            if (!_dragging)
            {
                return;
            }

            _dragging = false;
            Thumb? thumb = _dragThumb;
            _dragThumb = null;
            if (cancel)
            {
                SetCurrentValue(CropRectangleProperty, _dragStart);
            }

            if (thumb?.IsDragging is true)
            {
                thumb.CancelDrag();
            }
        }

        internal bool TryGetSourcePoint(Point overlayPoint, out Point sourcePoint)
        {
            Rect display = GetDisplayRectangle();
            if (_sourceBounds.IsEmpty || display.IsEmpty)
            {
                sourcePoint = default;
                return false;
            }

            sourcePoint = new Point(
                (overlayPoint.X - display.X) * _sourceBounds.Width / display.Width,
                (overlayPoint.Y - display.Y) * _sourceBounds.Height / display.Height);
            return true;
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        private static double Clamp(double value, double minimum, double maximum)
        {
            return Math.Max(minimum, Math.Min(value, maximum));
        }

        private static bool IsValidCropRectangle(object value)
        {
            return value is Rect rectangle && (rectangle.IsEmpty ||
                (IsFinite(rectangle.X) && IsFinite(rectangle.Y) &&
                 IsFinite(rectangle.Width) && IsFinite(rectangle.Height) &&
                 rectangle.Width > 0 && rectangle.Height > 0));
        }

        private static object CoerceCropRectangle(DependencyObject element, object baseValue)
        {
            ImageCropper cropper = (ImageCropper)element;
            Int32Rect bounds = cropper._sourceBounds;
            if (bounds.IsEmpty)
            {
                return Rect.Empty;
            }

            Rect image = new(0, 0, bounds.Width, bounds.Height);
            Rect requested = (Rect)baseValue;
            Rect crop = requested.IsEmpty ? image : Rect.Intersect(requested, image);
            if (crop.IsEmpty || crop.Width <= 0 || crop.Height <= 0)
            {
                return Rect.Empty;
            }

            if (cropper.AspectRatio > 0)
            {
                double width = Math.Min(crop.Width, crop.Height * cropper.AspectRatio);
                if (width <= 0)
                {
                    return Rect.Empty;
                }

                crop.Size = new Size(width, width / cropper.AspectRatio);
            }

            return crop;
        }

        private static void OnSourceChanged(DependencyObject element, DependencyPropertyChangedEventArgs args)
        {
            ImageCropper cropper = (ImageCropper)element;
            if (!ReferenceEquals(args.OldValue, args.NewValue))
            {
                cropper.EndSelection(cancel: false);
                cropper.CancelSourceRefresh();
            }

            cropper.RefreshSourceBounds();
            cropper.ScheduleSourceRefresh();
            cropper.UpdateOverlay();
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "VSTHRD001", Justification = "The control retains the native dispatcher operation to coalesce or cancel pending UI work.")]
        private void ScheduleSourceRefresh()
        {
            if (!_isInitializing && _sourceBounds.IsEmpty && Source is not null)
            {
                _pendingSourceRefresh ??= Dispatcher.InvokeAsync(
                    RefreshDeferredSourceBounds, DispatcherPriority.Loaded, CancellationToken.None);
            }
        }

        private void RefreshDeferredSourceBounds()
        {
            _pendingSourceRefresh = null;
            RefreshSourceBounds();
        }

        private void CancelSourceRefresh()
        {
            _ = _pendingSourceRefresh?.Abort();
            _pendingSourceRefresh = null;
        }

        private void RefreshSourceBounds()
        {
            BitmapSource? source = Source;
            // Compiled XAML can assign a mutable bitmap before the object writer calls its EndInit.
            Int32Rect bounds = _isInitializing && source is ISupportInitialize && !source.IsFrozen
                ? Int32Rect.Empty
                : ReadSourceBounds(source);
            if (_sourceBounds != bounds)
            {
                EndSelection(cancel: false);
                _sourceBounds = bounds;
                CoerceValue(CropRectangleProperty);
            }
        }

        private static Int32Rect ReadSourceBounds(BitmapSource? source)
        {
            if (source?.IsDownloading is not false)
            {
                return Int32Rect.Empty;
            }

            try
            {
                int width = source.PixelWidth;
                int height = source.PixelHeight;
                // A delayed decoder can start downloading as a result of querying its size.
                return width > 0 && height > 0 && !source.IsDownloading
                    ? new Int32Rect(0, 0, width, height)
                    : Int32Rect.Empty;
            }
            catch (InvalidOperationException) when (source is ISupportInitialize && !source.IsFrozen)
            {
                return Int32Rect.Empty;
            }
        }

        private static void OnAspectRatioChanged(DependencyObject element, DependencyPropertyChangedEventArgs args)
        {
            ImageCropper cropper = (ImageCropper)element;
            cropper.EndSelection(cancel: false);
            cropper.CoerceValue(CropRectangleProperty);
        }

        private static void OnCropRectangleChanged(DependencyObject element, DependencyPropertyChangedEventArgs args)
        {
            ((ImageCropper)element).UpdateOverlay();
        }

        private void EditSelection(Rect start, Vector delta, bool resize)
        {
            if (_sourceBounds.IsEmpty)
            {
                return;
            }

            Rect result = resize
                ? ResizeSelection(start, delta)
                : new Rect(
                    Clamp(start.X + delta.X, 0, Math.Max(0, _sourceBounds.Width - start.Width)),
                    Clamp(start.Y + delta.Y, 0, Math.Max(0, _sourceBounds.Height - start.Height)),
                    start.Width,
                    start.Height);

            SetCurrentValue(CropRectangleProperty, result);
        }

        private Rect ResizeSelection(Rect start, Vector delta)
        {
            double maximumWidth = _sourceBounds.Width - start.X;
            double maximumHeight = _sourceBounds.Height - start.Y;
            if (AspectRatio > 0)
            {
                double maximum = Math.Min(maximumWidth, maximumHeight * AspectRatio);
                if (maximum <= 0)
                {
                    return start;
                }

                double requested = Math.Abs(delta.X) >= Math.Abs(delta.Y)
                    ? start.Width + delta.X
                    : (start.Height + delta.Y) * AspectRatio;
                double width = Clamp(requested, Math.Min(maximum, Math.Max(1, AspectRatio)), maximum);
                return new Rect(start.X, start.Y, width, width / AspectRatio);
            }

            return new Rect(
                start.X,
                start.Y,
                Clamp(start.Width + delta.X, Math.Min(1, maximumWidth), maximumWidth),
                Clamp(start.Height + delta.Y, Math.Min(1, maximumHeight), maximumHeight));
        }

        private void WireThumb(Thumb? thumb, bool attach)
        {
            if (thumb is null)
            {
                return;
            }

            if (attach)
            {
                thumb.DragStarted += OnDragStarted;
                thumb.DragDelta += OnDragDelta;
                thumb.DragCompleted += OnDragCompleted;
            }
            else
            {
                thumb.DragStarted -= OnDragStarted;
                thumb.DragDelta -= OnDragDelta;
                thumb.DragCompleted -= OnDragCompleted;
            }
        }

        private void OnDragStarted(object sender, DragStartedEventArgs args)
        {
            if (_overlay is null || !TryGetSourcePoint(Mouse.GetPosition(_overlay), out Point point))
            {
                return;
            }

            _ = Focus();
            BeginSelection(point, ReferenceEquals(sender, _resizeThumb));
            _dragThumb = (Thumb)sender;
        }

        private void OnDragDelta(object sender, DragDeltaEventArgs args)
        {
            if (_overlay is not null && TryGetSourcePoint(Mouse.GetPosition(_overlay), out Point point))
            {
                MoveSelection(point);
            }
        }

        private void OnDragCompleted(object sender, DragCompletedEventArgs args)
        {
            EndSelection(args.Canceled);
        }

        private void OnResetButtonClick(object sender, RoutedEventArgs args)
        {
            if (IsKeyboardFocusWithin)
            {
                _ = Focus();
            }

            ResetSelection();
        }

        private void ResetSelection()
        {
            EndSelection(cancel: false);
            SetCurrentValue(CropRectangleProperty, Rect.Empty);
        }

        private void OnLoaded(object sender, RoutedEventArgs args)
        {
            RefreshSourceBounds();
            UpdateOverlay();
        }

        private void OnUnloaded(object sender, RoutedEventArgs args)
        {
            EndSelection(cancel: false);
            CancelSourceRefresh();
        }

        private void OnLayoutUpdated(object? sender, EventArgs args)
        {
            if (IsLoaded && _sourceBounds.IsEmpty && Source is not null)
            {
                // The template Image requests layout when its source finishes downloading.
                RefreshSourceBounds();
            }

            UpdateOverlay();
        }

        private Rect GetDisplayRectangle()
        {
            return _image is null || _overlay is null || _image.ActualWidth <= 0 || _image.ActualHeight <= 0
                ? Rect.Empty
                : new Rect(_image.TranslatePoint(default, _overlay), _image.RenderSize);
        }

        private void UpdateOverlay()
        {
            Rect display = GetDisplayRectangle();
            Rect selection = Rect.Empty;
            Rect visibleSelection = Rect.Empty;
            if (_overlay is not null && !_sourceBounds.IsEmpty && !display.IsEmpty &&
                CropRectangle is { IsEmpty: false } crop)
            {
                double xScale = display.Width / _sourceBounds.Width;
                double yScale = display.Height / _sourceBounds.Height;
                selection = new Rect(
                    display.X + (crop.X * xScale),
                    display.Y + (crop.Y * yScale),
                    crop.Width * xScale,
                    crop.Height * yScale);
                visibleSelection = Rect.Intersect(selection, new Rect(_overlay.RenderSize));
            }

            bool canReachSelection = !visibleSelection.IsEmpty && visibleSelection.Width > 0 && visibleSelection.Height > 0;
            bool showReset = !_sourceBounds.IsEmpty && (CropRectangle.IsEmpty || (!selection.IsEmpty && !canReachSelection));
            _resetButton?.SetCurrentValue(VisibilityProperty, showReset ? Visibility.Visible : Visibility.Collapsed);
            PlaceThumb(_moveThumb, canReachSelection ? selection : Rect.Empty);
            if (!canReachSelection)
            {
                PlaceThumb(_resizeThumb, Rect.Empty);
                return;
            }

            // Stretch can put the crop's actual edge outside the viewport. Keep the grip
            // reachable without changing the crop rectangle or source-pixel drag mapping.
            double gripWidth = Math.Min(GripSize, visibleSelection.Width);
            double gripHeight = Math.Min(GripSize, visibleSelection.Height);
            PlaceThumb(_resizeThumb, new Rect(visibleSelection.Right - gripWidth, visibleSelection.Bottom - gripHeight, gripWidth, gripHeight));
        }

        private static void PlaceThumb(Thumb? thumb, Rect rectangle)
        {
            if (thumb is null)
            {
                return;
            }

            if (rectangle.IsEmpty)
            {
                thumb.SetCurrentValue(VisibilityProperty, Visibility.Collapsed);
                return;
            }

            thumb.SetCurrentValue(Canvas.LeftProperty, rectangle.X);
            thumb.SetCurrentValue(Canvas.TopProperty, rectangle.Y);
            thumb.SetCurrentValue(WidthProperty, rectangle.Width);
            thumb.SetCurrentValue(HeightProperty, rectangle.Height);
            thumb.SetCurrentValue(VisibilityProperty, Visibility.Visible);
        }

        private sealed class ImageCropperAutomationPeer(ImageCropper owner) : FrameworkElementAutomationPeer(owner)
        {
            protected override string GetClassNameCore()
            {
                return nameof(ImageCropper);
            }

            protected override AutomationControlType GetAutomationControlTypeCore()
            {
                return AutomationControlType.Custom;
            }
        }
    }
}
