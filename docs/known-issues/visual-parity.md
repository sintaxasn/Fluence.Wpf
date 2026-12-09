# Visual parity investigation briefs

Use the entry linked from [Known issues](../../KNOWN_ISSUES.md). Compare the named control state at the same width, DPI, theme, and input state. Prefer geometry and state assertions for layout and triggers, then check rendered frames for glyph colors, clipping, or layering.

<a id="selected-text-can-look-different-from-winui"></a>

## Selection foreground across WPF renderers

**Current behavior.** Stock TextBox, PasswordBox, and NumberBox's inner editor assign `TextControlSelectionHighlightBrush` to `SelectionBrush`. On WPF versions with `SelectionTextBrush`, a shared style derives a contrasting glyph foreground from an opaque selection fill; an application can override the foreground locally. WPF's non-adorner renderer uses that foreground. Legacy adorner selection keeps its native rendering and opacity. [TextSelectionStyle](../../Fluence.Wpf/Controls/TextSelectionStyle.cs) · [WPF selection properties](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/TextBoxBase.cs#L729-L766)

**Regression coverage.** Editor tests check foreground contrast for white and black fills and verify that a local foreground override wins. [TextBox tests](../../Fluence.Wpf.Tests/Control/TextBoxTests.cs)

**Remaining check.** Compare active and inactive selected runs in Light, Dark, and High Contrast for both renderer paths on hosts that support them. .NET Framework 4.7.2 may lack the foreground property and retain native selection appearance. [Microsoft's WPF accessibility changes](https://learn.microsoft.com/en-us/dotnet/framework/whats-new/whats-new-in-accessibility#whats-new-in-accessibility-in-net-framework-48)

<a id="picker-text-changes-color-as-a-whole-row-while-scrolling"></a>

## Picker glyph color at the accent band

**Current behavior.** DatePicker and TimePicker put a centered accent band behind their selector columns. The shared `LoopingSelectorList` row draws a second, noninteractive foreground copy clipped to the stationary band. As a row moves across its edge, only the glyph portion inside the band takes `PickerSelectedForegroundBrush`. [Shared row template](../../Fluence.Wpf/Themes/Controls/LoopingSelectorList.xaml) · [clip updates](../../Fluence.Wpf/Controls/LoopingSelectorList.cs) · [WinUI's clipped overlay](https://github.com/microsoft/microsoft-ui-xaml/blob/main/controls/dev/CommonStyles/DatePicker_themeresources.xaml#L289-L297)

**Regression coverage.** A selector test moves a glyph across the band and checks the accent clip. Existing DatePicker and TimePicker tests cover pending-value behavior and focus. [LoopingSelector tests](../../Fluence.Wpf.Tests/Control/LoopingSelectorTests.cs) · [DatePicker tests](../../Fluence.Wpf.Tests/Control/DatePickerTests.cs) · [TimePicker tests](../../Fluence.Wpf.Tests/Control/TimePickerTests.cs)

**Remaining check.** Inspect a moving glyph at both band edges in Light, Dark, and High Contrast with different flow directions and DPI settings. The duplicated foreground must remain aligned without creating a second hit target or automation peer.

<a id="colorpicker-has-one-spectrum-shape-and-layout"></a>

## ColorPicker spectrum shapes and layouts

**Current behavior.** `SpectrumShape` selects a box or ring. `SpectrumAxes` chooses the horizontal and vertical HSV channels, and the remaining channel uses the slider. Minimum and maximum hue, saturation, and value properties limit spectrum interaction. Bitmap generation, pointer and keyboard mapping, and thumb placement use one spectrum mapping; changing the options invalidates the bitmap. The default remains a saturation-by-value box with a hue slider. [ColorPicker source](../../Fluence.Wpf/Controls/ColorPicker.cs) · [template](../../Fluence.Wpf/Themes/Controls/ColorPicker.xaml)

**Regression coverage.** Focused tests cover alternate axes and bounds, ring pixels and pointer mapping, the third-channel slider, and the default keyboard and alpha behavior. [ColorPicker tests](../../Fluence.Wpf.Tests/Control/ColorPickerTests.cs)

**Remaining check.** Compare rendered seams, thumb alignment, and range endpoints in Light, Dark, and High Contrast at 100% and 150% DPI. A local test of mapping does not establish pixel-perfect WinUI parity on every display.

<a id="colorpicker-hex-edits-apply-when-committed"></a>

## ColorPicker hex input timing

**Current behavior.** Hex input still commits on Enter or focus loss by default. Set `IsLiveHexInputEnabled=True` to publish each complete valid RGB or ARGB value while typing; incomplete text stays in the editor without changing `Color`, and the active editor keeps its caret. The hue editor accepts 360 as equivalent to zero. [ColorPicker source](../../Fluence.Wpf/Controls/ColorPicker.cs)

**Regression coverage.** Tests cover commit and invalid recovery, focused-editor updates, hex length and counter behavior, and live publication of complete values without replacing the typed text. [ColorPicker tests](../../Fluence.Wpf.Tests/Control/ColorPickerTests.cs)

**Remaining check.** Exercise paste, focus loss, and external `Color` changes in the consuming application's binding path. The opt-in live mode does not change the default commit timing.

<a id="contentdialog-always-dims-surrounding-content-and-uses-bounded-sizing"></a>

## ContentDialog smoke and sizing customization

**Current customization.** Set a transparent or custom `SmokeFillColorDefaultBrush` in the owner window's resources to change dimming. Set the dialog's local width, maximum size, and alignment for a larger presentation. The modal overlay still blocks input behind the dialog. [ContentDialog source](../../Fluence.Wpf/Controls/ContentDialog.cs) · [style](../../Fluence.Wpf/Themes/Controls/ContentDialog.xaml)

**Regression coverage.** The transparent-smoke and stretch test checks owner layout while the existing modal-input, owner-isolation, and close-path tests retain the interaction contract. [ContentDialog tests](../../Fluence.Wpf.Tests/Control/ContentDialogTests.cs)

<a id="breadcrumbbar-overflow-keeps-the-original-trail-scrollable"></a>

## BreadcrumbBar overflow menu

**Current behavior.** The bar measures the trail, hides leading crumbs that do not fit, and places those hidden locations in the ellipsis menu. The current location remains in the visible trail. A hidden label change schedules another measurement, and a menu entry keeps its originating item and index without reparenting a live `UIElement`. [template](../../Fluence.Wpf/Themes/Controls/BreadcrumbBar.xaml) · [overflow logic](../../Fluence.Wpf/Controls/BreadcrumbBar.cs)

**Regression coverage.** Tests cover narrow and expanded widths, collection changes, readable menu names, custom visual content, item identity, and menu teardown on template replacement. [BreadcrumbBar tests](../../Fluence.Wpf.Tests/Control/BreadcrumbBarTests.cs)

**Remaining check.** Inspect elision and focus in both flow directions at several widths and DPI settings; layout tests do not establish every rendered seam.

<a id="pipspager-arrows-do-not-shrink-when-pressed"></a>

## PipsPager arrow press scale

**Current behavior.** The enabled navigation arrow's glyph scales to 0.875 while pressed and returns to full size on release. The transform does not change the button's measured size or hit target. [PipsPager template](../../Fluence.Wpf/Themes/Controls/PipsPager.xaml)

**Regression coverage.** Navigation tests cover arrow press state, clicking, first and last page bounds, pip morphing, and scroll behavior. [PipsPager tests](../../Fluence.Wpf.Tests/Control/PipsPagerTests.cs)

**Remaining check.** Compare the rendered glyph in both orientations and flow directions at different DPI settings.

<a id="stock-list-tree-and-tab-item-backgrounds-lack-distinct-press-feedback"></a>

## Stock list, tree, and tab item press feedback

**Current behavior.** Stock ListBox, ListView, TreeView, and TabView item templates use the shared item press state for distinct pressed backgrounds. Press state clears on release, pointer leave, disable, unload, and container reuse. Nested buttons retain their own input paths. [Item press state](../../Fluence.Wpf/Controls/ItemPressState.cs) · [ListBox template](../../Fluence.Wpf/Themes/Controls/ListBox.xaml) · [TabView template](../../Fluence.Wpf/Themes/Controls/TabView.xaml)

**Regression coverage.** Item press tests cover state transitions and exit paths; existing tree and tab tests cover selection, keyboard input, and container reuse. [ListBox tests](../../Fluence.Wpf.Tests/Control/ListBoxTests.cs) · [TreeView tests](../../Fluence.Wpf.Tests/Control/TreeViewTests.cs)

**Remaining check.** Inspect selected and unselected item surfaces in Light, Dark, and High Contrast with a real pointer.

<a id="numberbox-compact-shows-spin-buttons-inline"></a>

## NumberBox Compact spin button popup

**Current behavior.** Compact spin buttons appear in `PART_CompactPopup`, anchored to the editor, so the collapsed controls do not reserve field width. The popup follows hover and focus and closes on pointer departure, lost focus, disable, and unload. Inline and Hidden remain separate placement modes. [NumberBox template](../../Fluence.Wpf/Themes/Controls/NumberBox.xaml)

**Regression coverage.** NumberBox tests cover Compact width, popup focus and pointer transitions, stepping, clipping, custom anchor target, and unload, alongside Inline and Hidden behavior. [NumberBox tests](../../Fluence.Wpf.Tests/Control/NumberBoxTests.cs)

**Remaining check.** Compare popup placement and clipping under a scrollable host at 100% and 150% DPI.

<a id="treeview-rows-can-be-taller-than-winui-rows"></a>

## TreeView row minimum height

**Current behavior.** Stock TreeViewItem styles use a 28 DIP minimum row height, matching the referenced WinUI minimum. Content can still increase actual height. The selection indicator and indentation remain part of the item template. [TreeView template](../../Fluence.Wpf/Themes/Controls/TreeView.xaml)

**Regression coverage.** TreeView tests cover row metrics, indicator alignment across depth, its removal in Multiple mode, and selection and virtualization behavior. [TreeView tests](../../Fluence.Wpf.Tests/Control/TreeViewTests.cs)

**Remaining check.** Compare row pitch, text, expansion glyph, and checkbox bounds at 100% and 150% DPI with single-line and wrapped content.

<a id="selected-tabview-tabs-have-square-lower-corners"></a>

## Selected TabView lower joins

**Current behavior.** Selected tabs draw left and right lower join paths between the rounded header plate and content surface. These geometry elements follow the selected header width without changing the tab's hit target. [TabView template](../../Fluence.Wpf/Themes/Controls/TabView.xaml)

**Regression coverage.** TabView tests cover header metrics, separator rules, selected-header reveal, overflow, and right-to-left layout. [TabView tests](../../Fluence.Wpf.Tests/Control/TabViewTests.cs)

**Remaining check.** Inspect both seams for first, middle, and last tabs under Light and Dark at constrained widths and multiple DPI settings.

<a id="settingsexpander-highlights-only-the-chevron-on-hover"></a>

## SettingsExpander header feedback

**Current behavior.** SettingsExpander applies header hover and press brushes to the whole settings surface through its header state seam. The base Expander keeps its own chevron states, including when nested inside settings rows. [SettingsExpander template](../../Fluence.Wpf/Themes/Controls/SettingsExpander.xaml) · [header state](../../Fluence.Wpf/Controls/SettingsExpanderHeaderState.cs)

**Regression coverage.** Tests cover header text and chevron press, whole-surface styling, nested Expander independence, and expansion behavior. [SettingsExpander tests](../../Fluence.Wpf.Tests/Control/SettingsExpanderTests.cs)

**Remaining check.** Inspect Light, Dark, and High Contrast surfaces with both expansion directions and keyboard focus.
