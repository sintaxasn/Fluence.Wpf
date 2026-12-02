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
using System.Diagnostics;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Navigation;
using Fluence.Wpf.Demo.Helpers;
using Fluence.Wpf.Helpers;

namespace Fluence.Wpf.Demo.Pages
{
    /// <summary>
    /// Colors page brush tile, mirroring the WinUI 3 Gallery <c language="csharp">ColorTile</c> control:
    /// ordinary brush tiles show their documented brush key, while material-reference tiles show
    /// documentation links and copy a real window backdrop setting.
    /// </summary>
    /// <remarks>
    /// Ordinary tiles paint their documented brush, while window material references paint the
    /// named solid preview. In-app acrylic tiles paint their recipe on the rounded content border
    /// and retain the corresponding solid brush as a reference for text contrast.
    /// <see cref="TileCornerRadius"/> lets the first and last tiles in a row round their outer
    /// corners to sit flush inside the rounded tile-grid surface, which WPF's <c language="csharp">Border</c>
    /// does not clip for them.
    /// </remarks>
    internal sealed partial class ColorTile : UserControl
    {
        /// <summary>
        /// Identifies the <see cref="ColorName"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty ColorNameProperty =
            DependencyProperty.Register(
                nameof(ColorName),
                typeof(string),
                typeof(ColorTile),
                new FrameworkPropertyMetadata(string.Empty));

        /// <summary>
        /// Identifies the <see cref="ColorExplanation"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty ColorExplanationProperty =
            DependencyProperty.Register(
                nameof(ColorExplanation),
                typeof(string),
                typeof(ColorTile),
                new FrameworkPropertyMetadata(string.Empty));

        /// <summary>
        /// Identifies the <see cref="ColorBrushName"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty ColorBrushNameProperty =
            DependencyProperty.Register(
                nameof(ColorBrushName),
                typeof(string),
                typeof(ColorTile),
                new FrameworkPropertyMetadata(string.Empty));

        /// <summary>
        /// Identifies the <see cref="CopyPayload"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty CopyPayloadProperty =
            DependencyProperty.Register(
                nameof(CopyPayload),
                typeof(string),
                typeof(ColorTile),
                new FrameworkPropertyMetadata(string.Empty));

        /// <summary>
        /// Identifies the <see cref="IsBackdropReference"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty IsBackdropReferenceProperty =
            DependencyProperty.Register(
                nameof(IsBackdropReference),
                typeof(bool),
                typeof(ColorTile),
                new FrameworkPropertyMetadata(defaultValue: false, propertyChangedCallback: OnIsBackdropReferenceChanged));

        /// <summary>
        /// Identifies the <see cref="ShowSeparator"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty ShowSeparatorProperty =
            DependencyProperty.Register(
                nameof(ShowSeparator),
                typeof(bool),
                typeof(ColorTile),
                new FrameworkPropertyMetadata(defaultValue: true));

        /// <summary>
        /// Identifies the <see cref="TileCornerRadius"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty TileCornerRadiusProperty =
            DependencyProperty.Register(
                nameof(TileCornerRadius),
                typeof(CornerRadius),
                typeof(ColorTile),
                new FrameworkPropertyMetadata(defaultValue: default(CornerRadius)));

        /// <summary>
        /// Identifies the <see cref="AutoContrastForeground"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty AutoContrastForegroundProperty =
            DependencyProperty.Register(
                nameof(AutoContrastForeground),
                typeof(bool),
                typeof(ColorTile),
                new FrameworkPropertyMetadata(defaultValue: false, propertyChangedCallback: OnAutoContrastForegroundChanged));

        private const string PrimaryTextKey = "TextFillColorPrimaryBrush";
        private const string OnAccentTextKey = "TextOnAccentFillColorPrimaryBrush";
        private const string BaseSurfaceKey = "SolidBackgroundFillColorBaseBrush";

        /// <summary>
        /// Initializes a new instance of the <see cref="ColorTile"/> class.
        /// </summary>
        public ColorTile()
        {
            InitializeComponent();
            Unloaded += OnUnloaded;
        }

        internal void SetAcrylicSurface(Brush sourceBrush, string recipeKey)
        {
            Controls.Border source = new() { Background = sourceBrush, IsHitTestVisible = false };
            _ = source.SetBinding(Border.CornerRadiusProperty,
                new Binding(nameof(TileCornerRadius)) { Source = this });
            TileSurfaceGrid.Children.Insert(0, source);
            _ = GalleryAcrylicSurface.Set(TileBackground, Border.BackgroundProperty, source, recipeKey);
            if (AutoContrastForeground)
            {
                ApplyAutoContrastForeground();
            }
        }

        /// <summary>
        /// Gets or sets a value indicating whether the tile picks its own text brush by contrast.
        /// </summary>
        /// <remarks>
        /// The WinUI Gallery paints a few tiles whose brush is light in both themes (the on-accent
        /// disabled and selected-text tiles) with a literal black foreground. The tile compares
        /// its theme text brushes against <see cref="Control.Background"/> using WCAG contrast.
        /// It can select opaque black or white when those brushes miss the target. It re-evaluates
        /// when a theme or accent change republishes the background. A
        /// <see cref="GradientBrush"/> background (for example a tile documenting an elevation
        /// border) is reduced to the equally weighted average of its gradient stops first, since
        /// there is no single tile color to compare against.
        /// </remarks>
        public bool AutoContrastForeground
        {
            get => (bool)GetValue(AutoContrastForegroundProperty);
            set => SetValue(AutoContrastForegroundProperty, value);
        }

        /// <inheritdoc />
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (e.Property == BackgroundProperty && AutoContrastForeground)
            {
                ApplyAutoContrastForeground();
            }
        }

        private static void OnAutoContrastForegroundChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (e.NewValue is true)
            {
                ((ColorTile)d).ApplyAutoContrastForeground();
            }
        }

        private void ApplyAutoContrastForeground()
        {
            bool highContrast = ApplicationThemeManager.ResolvedTheme is ApplicationTheme.HighContrast;
            if (highContrast && TileBackground is not null && GalleryAcrylicSurface.GetController(TileBackground) is not null)
            {
                SetResourceReference(ForegroundProperty, SystemColors.WindowTextBrushKey);
                return;
            }

            Color tileColor;
            if (Background is SolidColorBrush tileBrush)
            {
                tileColor = tileBrush.Color;
            }
            else if (Background is GradientBrush gradientBrush)
            {
                // A gradient tile (for example TextControlElevationBorderBrush) has no single
                // color; average its stops with equal weighting to get a representative color
                // for the contrast comparison below.
                tileColor = AverageGradientStopColor(gradientBrush);
            }
            else
            {
                return;
            }

            Color backing = TryFindResource(BaseSurfaceKey) is SolidColorBrush surface
                && surface.Color.A is byte.MaxValue ? surface.Color : SystemColors.WindowColor;
            tileColor.A = (byte)Math.Round(tileColor.A * Background.Opacity, MidpointRounding.AwayFromZero);
            double primaryRatio = GetTextContrast(PrimaryTextKey, tileColor, backing);
            double accentRatio = GetTextContrast(OnAccentTextKey, tileColor, backing);
            const double minimumContrast = 4.5;
            if (highContrast || Math.Max(primaryRatio, accentRatio) >= minimumContrast)
            {
                SetResourceReference(ForegroundProperty, primaryRatio >= accentRatio ? PrimaryTextKey : OnAccentTextKey);
            }
            else
            {
                Color readable = ColorContrast.ChooseForeground(tileColor, backing, [Colors.Black, Colors.White], minimumContrast);
                Foreground = readable == Colors.Black ? Brushes.Black : Brushes.White;
            }
        }

        private static Color AverageGradientStopColor(GradientBrush gradient)
        {
            GradientStopCollection stops = gradient.GradientStops;
            if (stops.Count is 0)
            {
                return Colors.Transparent;
            }

            double a = 0;
            double r = 0;
            double g = 0;
            double b = 0;
            foreach (GradientStop stop in stops)
            {
                a += stop.Color.A;
                r += stop.Color.R;
                g += stop.Color.G;
                b += stop.Color.B;
            }

            return Color.FromArgb(
                (byte)Math.Round(a / stops.Count, MidpointRounding.AwayFromZero),
                (byte)Math.Round(r / stops.Count, MidpointRounding.AwayFromZero),
                (byte)Math.Round(g / stops.Count, MidpointRounding.AwayFromZero),
                (byte)Math.Round(b / stops.Count, MidpointRounding.AwayFromZero));
        }

        private double GetTextContrast(string key, Color tile, Color backing)
        {
            if (TryFindResource(key) is not SolidColorBrush brush)
            {
                return 0;
            }

            Color text = brush.Color;
            text.A = (byte)Math.Round(text.A * brush.Opacity, MidpointRounding.AwayFromZero);
            return ColorContrast.GetRatio(text, tile, backing);
        }

        /// <summary>
        /// Gets or sets the tile name, for example <c language="text">Text / Primary</c>.
        /// </summary>
        public string ColorName
        {
            get => (string)GetValue(ColorNameProperty);
            set => SetValue(ColorNameProperty, value);
        }

        /// <summary>
        /// Gets or sets the usage note, for example <c language="text">Rest or Hover</c>.
        /// </summary>
        public string ColorExplanation
        {
            get => (string)GetValue(ColorExplanationProperty);
            set => SetValue(ColorExplanationProperty, value);
        }

        /// <summary>
        /// Gets or sets the Fluence brush key displayed on an ordinary brush tile.
        /// Material-reference tiles leave this empty because Mica is a window material, not a brush.
        /// </summary>
        public string ColorBrushName
        {
            get => (string)GetValue(ColorBrushNameProperty);
            set => SetValue(ColorBrushNameProperty, value);
        }

        /// <summary>
        /// Gets or sets the exact text copied by the tile's button. Ordinary tiles copy their
        /// brush key; material-reference tiles copy a <c language="xaml">SystemBackdropType</c> setting.
        /// </summary>
        public string CopyPayload
        {
            get => (string)GetValue(CopyPayloadProperty);
            set => SetValue(CopyPayloadProperty, value);
        }

        /// <summary>
        /// Gets or sets a value indicating whether the tile describes a window backdrop and shows
        /// links to the WinUI material API in place of a brush-key footer.
        /// </summary>
        public bool IsBackdropReference
        {
            get => (bool)GetValue(IsBackdropReferenceProperty);
            set => SetValue(IsBackdropReferenceProperty, value);
        }

        /// <summary>
        /// Gets or sets a value indicating whether the 1px right-hand separator is shown.
        /// </summary>
        public bool ShowSeparator
        {
            get => (bool)GetValue(ShowSeparatorProperty);
            set => SetValue(ShowSeparatorProperty, value);
        }

        /// <summary>
        /// Gets or sets the corner radius of the painted tile surface.
        /// </summary>
        public CornerRadius TileCornerRadius
        {
            get => (CornerRadius)GetValue(TileCornerRadiusProperty);
            set => SetValue(TileCornerRadiusProperty, value);
        }

        internal Action<string, Action<bool>?> ClipboardWriter { get; set; } = DemoClipboard.SetText;

        private void CopyBrushNameButton_Click(object sender, RoutedEventArgs e)
        {
            string copyText = string.IsNullOrWhiteSpace(CopyPayload) ? ColorBrushName : CopyPayload;
            if (string.IsNullOrWhiteSpace(copyText))
            {
                return;
            }

            try
            {
                // The success cue waits for the callback rather than firing here: the clipboard
                // retry runs on a dispatcher timer, so a copy that another process is blocking has
                // not failed yet at this point and a cue shown now would claim a success that may
                // never happen.
                ClipboardWriter(copyText, copied =>
                {
                    if (copied)
                    {
                        ShowCopiedFeedback();
                    }
                });
            }
            catch (ThreadStateException)
            {
                Debug.WriteLine("Clipboard access requires an STA thread.");
            }
        }

        /// <summary>
        /// Swaps the copy glyph for a checkmark for a moment, the way the WinUI Gallery's own
        /// CopyButton plays a success cue after a copy (CopyButton.xaml CopyToClipboardSuccessAnimation).
        /// Without it a successful copy looks like nothing happened.
        /// </summary>
        private void ShowCopiedFeedback()
        {
            if (CopyBrushNameGlyph is null)
            {
                return;
            }

            CopyBrushNameGlyph.SetCurrentValue(Controls.FontIcon.GlyphProperty, CopiedGlyph);
            CopyBrushNameButton?.SetCurrentValue(ToolTipProperty, IsBackdropReference ? BackdropCopiedToolTip : CopiedToolTip);

            _copiedRevert ??= new DispatcherDebouncer(Dispatcher, CopiedFeedbackDuration);
            _copiedRevert.Schedule(ResetCopiedFeedback);
        }

        /// <summary>
        /// Puts the copy glyph and tooltip back once the success cue has been seen.
        /// </summary>
        private void ResetCopiedFeedback()
        {
            CopyBrushNameGlyph?.SetCurrentValue(Controls.FontIcon.GlyphProperty, CopyGlyph);
            CopyBrushNameButton?.SetCurrentValue(ToolTipProperty, IsBackdropReference ? BackdropCopyToolTip : CopyToolTip);
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            if (_copiedRevert is not null)
            {
                _copiedRevert.Dispose();
                _copiedRevert = null;
                ResetCopiedFeedback();
            }
        }

        private static void OnIsBackdropReferenceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ColorTile tile = (ColorTile)d;
            if (tile.CopyBrushNameButton is null)
            {
                return;
            }

            bool isBackdrop = e.NewValue is true;
            AutomationProperties.SetName(tile.CopyBrushNameButton, isBackdrop ? "Copy backdrop setting" : "Copy brush name");
            tile.CopyBrushNameButton.SetCurrentValue(ToolTipProperty, isBackdrop ? BackdropCopyToolTip : CopyToolTip);
        }

        private void DocumentationLink_RequestNavigate(object sender, RequestNavigateEventArgs e)
        {
            _ = Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
            e.Handled = true;
        }

        /// <summary>
        /// The Segoe Fluent Icons copy glyph shown at rest.
        /// </summary>
        private const string CopyGlyph = "";

        /// <summary>
        /// The Segoe Fluent Icons checkmark glyph shown right after a copy.
        /// </summary>
        private const string CopiedGlyph = "";

        /// <summary>
        /// The rest tooltip.
        /// </summary>
        private const string CopyToolTip = "Copy brush name";

        private const string BackdropCopyToolTip = "Copy backdrop setting";

        /// <summary>
        /// The tooltip shown with the success cue, matching the Gallery's copied message.
        /// </summary>
        private const string CopiedToolTip = "Brush name copied to clipboard";

        private const string BackdropCopiedToolTip = "Backdrop setting copied to clipboard";

        /// <summary>
        /// How long the success cue stays up.
        /// </summary>
        private static readonly TimeSpan CopiedFeedbackDuration = TimeSpan.FromMilliseconds(1200);

        /// <summary>
        /// The timer that resets the copied cue after the latest successful copy.
        /// </summary>
        private DispatcherDebouncer? _copiedRevert;
    }
}
