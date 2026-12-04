# Known issues

This register records reported behavior, available fixes and workarounds, and remaining platform and verification limits. The issue titles and summaries describe the original reports.

Last reviewed: 2026-11-24

Start with [AGENTS.md](AGENTS.md) and the nearest guidance for files you change. Open the technical brief for the assigned issue. Reproduce it with the stated runtime and settings, check the linked tests, and record whether your evidence came from source, automation, or the native desktop. Use [CONTRIBUTING.md](CONTRIBUTING.md) for verification commands. Update the status when the documented completion criteria are met.

Start at the top of the list when choosing work. **P1** covers credential handling, host stability, state correctness, and accessibility. **P2** covers shared rendering and layout work and prerequisites for reliable verification. **P3** covers targeted visual and interaction differences. Dependency links identify the work that must come first.

## An embedded PowerShell UI host can fail during shutdown

Priority: P1.

Summary: Leaving an owned WPF dispatcher running during runspace disposal can trigger a shutdown assertion.

Affects: Inline STA, child-runspace, and custom PowerShell hosts.

Status: Verified with dispatcher-owner cleanup. Primary PowerShell STA and MTA, a non-owning child runspace, and an embedded Default Host exited successfully in dedicated processes.

Workaround: Finish UI work and close owned windows. Shut down the dispatcher on the STA thread that owns it before disposing that runspace. Leave shared dispatcher shutdown to its owner.

[Technical brief](docs/known-issues/reliability-and-accessibility.md#an-embedded-powershell-ui-host-can-fail-during-shutdown)

Last updated: 2026-11-24.

<a id="treeview-selection-can-omit-unrealized-descendants"></a>

## TreeView selection across unrealized descendants

Priority: P1.

Summary: An adapter-backed tree updates data-bound descendants and `SelectedItems` before their containers are generated. Without an adapter, a collapsed branch replays pending state as WPF generates descendants.

Affects: Data-bound `TreeView` in `Multiple` selection mode.

Status: Addressed for adapter-backed trees. A complete `DataSelectionAdapter` supplies the descendants and their persistent check state.

Guidance: Bind each item's check state to the same model used by the adapter. [TreeView setup](docs/controls.md#data-collections-and-people)

Related: [TreeView multiple selection and virtualization](#treeview-multiple-selection-can-realize-every-root-item) uses adapter-owned state beyond generated containers.

[Technical brief](docs/known-issues/control-behavior.md#treeview-selection-can-omit-unrealized-descendants)

Last updated: 2026-11-24.

## DataGrid can briefly report a rejected selection in native collections

Priority: P1.

Summary: WPF can add a rejected native row or cell selection before Fluence clears it. The single-selection properties stay empty.

Affects: `DataGrid` with `IsItemSelectable=False`. Current-cell state and programmatic editing remain available.

Status: WPF limitation. The native public collections can report entries before Fluence receives a notification to remove them.

Workaround: Use the single-selection properties or application-owned state when selection is disabled. Avoid acting on transient changes to the native selection collections. Call `BeginEdit()` when the application owns the edit action.

[Technical brief](docs/known-issues/control-behavior.md#datagrid-can-briefly-report-a-rejected-selection-in-native-collections)

Last updated: 2026-11-24.

## A screen reader can announce ContentDialog as a window

Priority: P1.

Summary: The peer reports a Window role. The overlay contains tab focus and announces its title through a live region.

Affects: `ContentDialog` and assistive technology that uses the WPF peer's dialog metadata.

Status: Modern WPF supplies `AutomationProperties.IsDialog` by default. Framework hosts retain the title announcement. Narrator speech still needs a native check.

Guidance: Use a descriptive title, especially on legacy hosts.

[Technical brief](docs/known-issues/reliability-and-accessibility.md#a-screen-reader-can-announce-contentdialog-as-a-window)

Last updated: 2026-11-24.

## Screen readers can miss structured item positions on older WPF

Priority: P1.

Summary: Legacy WPF can omit structured item position and count. A pager button's name can still contain an ordinal.

Affects: Framework 4.7.2 item hosts and the custom `PipsPager` button panel.

Status: PipsPager supplies position and count when the running WPF version exposes those properties. Older runtimes use the numbered accessible names.

Workaround: Use newer WPF for automatic metadata on standard item controls, or use the documented accessibility switches when a legacy-targeted app runs on .NET Framework 4.8. See [Microsoft's WPF accessibility guidance](https://learn.microsoft.com/en-us/dotnet/framework/whats-new/whats-new-in-accessibility#whats-new-in-accessibility-in-net-framework-48).

[Technical brief](docs/known-issues/reliability-and-accessibility.md#screen-readers-can-miss-structured-item-positions-on-older-wpf)

Last updated: 2026-11-24.

## TextBox and PasswordBox need a separate field label

Priority: P1.

Summary: The default templates have no header slot. Fluence `TextBox` supplies `HelperText`.

Affects: Fluence `TextBox` and decorated native WPF `PasswordBox` in labeled forms.

Status: The Gallery sign-in form links its visible labels to both editors. Separate labels are the supported composition for these templates.

Workaround: Add a visible label, connect it using `AutomationProperties.LabeledBy`, and use `HelperText` on Fluence `TextBox` or visible help with `AutomationProperties.HelpText` on native `PasswordBox`.

[Technical brief](docs/known-issues/reliability-and-accessibility.md#textbox-and-passwordbox-need-a-separate-field-label)

Last updated: 2026-11-24.

<a id="in-app-acrylic-source-and-rendering-limits"></a>

## Acrylic uses a solid fill with an unsupported source

Priority: P2.

Summary: Live blur requires an explicit source that is a separate visual subtree in the same WPF window.

Affects: In-app acrylic over a `Popup`, desktop, native `HwndHost`, detached or cyclic source, unsupported transform, or nonrectangular source clip.

Status: Documented source constraint. Unsupported sources use the solid fallback.

Workaround: Place the source and `AcrylicElement` in separate subtrees of the same WPF window. Use a solid fill for a separate popup. See the [in-app acrylic examples](docs/controls.md#acrylic-materials).

Verification prerequisite: establish source ownership and overlap before diagnosing [Large or competing acrylic surfaces can become opaque](#large-or-competing-acrylic-surfaces-can-become-opaque) or [Acrylic blur can look sharper at higher display scales](#acrylic-blur-can-look-sharper-at-higher-display-scales).

[Technical brief](docs/known-issues/material-and-windowing.md#acrylic-uses-a-solid-fill-with-an-unsupported-source)

Last updated: 2026-11-24.

## In-app acrylic can become opaque under rendering restrictions

Priority: P2.

Summary: Acrylic uses opaque fallback when rendering or system policy disallows live material. High Contrast uses the system Window color.

Affects: Software rendering, High Contrast, transparency settings, unreadable power status, missing blend resources, and device or shader limitations.

Status: Documented fallback policy. Hardware and system state determine whether live acrylic is available.

Workaround: Use a hardware-rendered session with transparency effects enabled where appropriate. Choose an opaque `FallbackColor` in a custom or cloned recipe for modes other than High Contrast.

[Technical brief](docs/known-issues/material-and-windowing.md#in-app-acrylic-can-become-opaque-under-rendering-restrictions)

Last updated: 2026-11-24.

## Windows Energy Saver can leave in-app acrylic active

Priority: P2.

Summary: The policy listens to Battery Saver. A separate Energy Saver state may leave the blur active.

Affects: Windows systems that expose Energy Saver separately from Battery Saver.

Status: The policy listens for Energy Saver on Windows 11 24H2 and newer. Native registration and initial delivery were observed. Live power transitions remain to be qualified.

Workaround: Assign a custom or cloned recipe with `AlwaysUseFallback=True` when the application needs to disable live acrylic regardless of power mode.

[Technical brief](docs/known-issues/material-and-windowing.md#windows-energy-saver-can-leave-in-app-acrylic-active)

Last updated: 2026-11-24.

## Large or competing acrylic surfaces can become opaque

Priority: P2.

Summary: Up to four live surfaces share a padded physical-pixel budget. A wide blur can move a full-size pane over the limit.

Affects: Large or competing live acrylic surfaces, especially on scaled displays.

Status: Documented resource limit. The padded-pixel budget bounds allocation and the live surface count.

Workaround: Reduce the acrylic area, use one live surface, or use an opaque fallback for larger surfaces.

Unblocks: [Acrylic blur can look sharper at higher display scales](#acrylic-blur-can-look-sharper-at-higher-display-scales) needs bounded allocation and timing measurements before changing blur stages.

[Technical brief](docs/known-issues/material-and-windowing.md#large-or-competing-acrylic-surfaces-can-become-opaque)

Last updated: 2026-11-24.

## Acrylic blur can look sharper at higher display scales

Priority: P2.

Summary: Both Gaussian stages can hit WPF's per-pass radius cap at high DPI.

Affects: In-app acrylic at higher display scales. The Default Light comparison at 150% met the color and cyan-edge tolerances.

Status: Open for native qualification. The blur cap and performance tradeoff require GPU timing and pixel measurements at the affected display scales.

Workaround: Use the solid fallback where a consistent appearance matters across display scales.

[Technical brief](docs/known-issues/material-and-windowing.md#acrylic-blur-can-look-sharper-at-higher-display-scales)

Last updated: 2026-11-24.

## RenderTargetBitmap screenshots omit window backdrop effects

Priority: P2.

Summary: A visual-tree snapshot omits the DWM-composed material behind an HWND.

Affects: `RenderTargetBitmap` captures and the ordinary gallery screenshot route.

Status: The window probe supports paired visual and composed client captures of its own foreground window. Repeatable native capture qualification is pending.

Guidance: Use the owned-window capture mode when comparing live native backdrops. [Window probe instructions](tools/Fluence.WindowProbe/README.md)

Verification prerequisite: use a composed-window capture for [Window acrylic uses a different effect on Windows 10](#window-acrylic-uses-a-different-effect-on-windows-10) and [Mica layer colors can vary by display path](#mica-layer-colors-can-vary-by-display-path).

[Technical brief](docs/known-issues/material-and-windowing.md#rendertargetbitmap-screenshots-omit-window-backdrop-effects)

Last updated: 2026-11-24.

## Window acrylic uses a different effect on Windows 10

Priority: P2.

Summary: Windows 10 can take the legacy accent route, which uses fixed alpha and simpler blur during window moves or resizes.

Affects: `FluenceWindow` on eligible Windows 10 builds. Native tint, drag, and glass-frame qualification is open.

Status: Open for qualification on an eligible Windows 10 system.

Workaround: Use `SystemBackdropType="None"` with a solid background when the window must look consistent across systems.

[Technical brief](docs/known-issues/material-and-windowing.md#window-acrylic-uses-a-different-effect-on-windows-10)

Last updated: 2026-11-24.

## Mica layer colors can vary by display path

Priority: P2.

Summary: An SDR 10-bit path with advanced color off showed coarse alpha blending over Mica. Results depend on the reported display path.

Affects: Window Mica and translucent content layers on affected Windows display paths.

Status: Open for qualification on the affected 10-bit SDR display path.

Workaround: Use a solid content layer or set `SystemBackdropType="None"` when exact layer colors matter.

[Technical brief](docs/known-issues/material-and-windowing.md#mica-layer-colors-can-vary-by-display-path)

Last updated: 2026-11-24.

<a id="treeview-multiple-selection-can-realize-every-root-item"></a>

## TreeView multiple selection and virtualization

Priority: P2.

Summary: Multiple mode uses logical scrolling and WPF virtualization when a data adapter supplies persistent selection; container-managed Multiple mode retains physical scrolling.

Affects: Large `TreeView` data sets in `Multiple` selection mode.

Status: Addressed for adapter-backed trees in a bounded viewport with WPF virtualization enabled. Container-managed Multiple mode uses physical scrolling.

Guidance: Enable `VirtualizingPanel.IsVirtualizing` with a `DataSelectionAdapter` and a bounded viewport for large selectable trees.

Related: [TreeView selection across unrealized descendants](#treeview-selection-can-omit-unrealized-descendants) describes the data adapter contract.

[Technical brief](docs/known-issues/control-behavior.md#treeview-multiple-selection-can-realize-every-root-item)

Last updated: 2026-11-24.

<a id="hidden-navigationview-items-can-keep-a-stale-width"></a>

## Hidden NavigationView item width recovery

Priority: P2.

Summary: The strip remeasures hidden content replacement, nested text changes, and explicit width changes. A custom visual that changes its natural width without a notification can retain a stale cached width.

Affects: `NavigationView` Top mode with overflowed custom visual content.

Status: Addressed for nested logical text and explicit width changes. Custom visuals can still need a content replacement to invalidate measurement.

Guidance: Replace the hidden item's `Content` if a custom visual changes width without a supported notification. Set `AutomationProperties.Name` when that visual needs a readable overflow label.

[Technical brief](docs/known-issues/control-behavior.md#hidden-navigationview-items-can-keep-a-stale-width)

Last updated: 2026-11-24.

<a id="adding-a-datagrid-group-style-after-load-can-miss-the-first-group-level"></a>

## Adding a DataGrid group style after load

Priority: P2.

Summary: A grid that loads without an application group style inserts Fluence's fallback; the first app style added later replaces it at level zero.

Affects: Grouped `DataGrid` when the first app-defined style is appended after load.

Status: Addressed. The first application style added after load takes level zero in place of the fallback.

Guidance: Set `GroupStyleSelector` to choose styles per group, or add the first `GroupStyle` in XAML, before load, or at runtime.

[Technical brief](docs/known-issues/control-behavior.md#adding-a-datagrid-group-style-after-load-can-miss-the-first-group-level)

Last updated: 2026-11-24.

<a id="grouping-a-datagrid-can-realize-every-row"></a>

## Grouped DataGrid virtualization

Priority: P2.

Summary: The stock theme opts into grouped virtualization. A bounded viewport and compatible group template keep the realized row count bounded.

Affects: Large grouped `DataGrid` sources with standard WPF virtualization settings.

Status: The stock DataGrid opts into grouped virtualization. A bounded viewport and virtualization-compatible group templates are required.

Guidance: Constrain the grid's height and keep native row virtualization enabled.

[Technical brief](docs/known-issues/control-behavior.md#grouping-a-datagrid-can-realize-every-row)

Last updated: 2026-11-24.

## AutoSuggestBox raises TextChanged for each edit

Priority: P2.

Summary: The synchronous event can start multiple requests during a fast edit sequence.

Affects: `AutoSuggestBox.TextChanged` handlers that query a remote or slow provider.

Status: An opt-in quiet interval coalesces user edits into `LookupRequested`. `TextChanged` remains synchronous.

Guidance: For asynchronous lookups, check `CheckCurrent()` before publishing results and let the caller cancel requests it has started.

[Technical brief](docs/known-issues/control-behavior.md#autosuggestbox-raises-textchanged-for-each-edit)

Last updated: 2026-11-24.

<a id="tabview-tabs-cannot-be-reordered-or-torn-off-by-dragging"></a>
<a id="tab-dragging-stays-within-its-current-strip"></a>

## Tab dragging across strips and tear-out handoff

Priority: P3.

Summary: Enable `CanReorderTabs` to reorder in one strip. Set `CanTransferTabs` on source and destination for cross-strip transfer. `TabTearOutRequested` asks the application to supply a destination window.

Affects: Applications that need cross-strip or cross-window `TabView` transfers.

Status: Data lists can opt into transfer across strips on the same dispatcher. A tear-out request lets the application own the new window. Native drag gestures remain to be qualified.

Guidance: Enable `CanTransferTabs` on both strips. Transfers between sorted, filtered, grouped, read-only, or UI-element sources remain application-owned.

[Technical brief](docs/known-issues/control-behavior.md#tab-dragging-stays-within-its-current-strip)

Last updated: 2026-11-24.

<a id="selected-text-can-look-different-from-winui"></a>

## Selection foreground across WPF renderers

Priority: P3.

Summary: Stock editors derive a contrasting glyph foreground from an opaque selection fill where WPF exposes `SelectionTextBrush`. Legacy adorner selection keeps native glyph and opacity behavior.

Affects: Fluence `TextBox`, native `PasswordBox`, and the `NumberBox` inner editor.

Status: Stock editors resolve a contrasting selection foreground on supported WPF versions. Older hosts that use adorner selection keep native rendering.

Workaround: On WPF versions that support `SelectionTextBrush`, set it with non-adorner selection enabled. For `NumberBox`, style the inner editor. On .NET Framework 4.7.2, use the native selection appearance. See [Microsoft's WPF selection guidance](https://learn.microsoft.com/en-us/dotnet/framework/whats-new/whats-new-in-accessibility#whats-new-in-accessibility-in-net-framework-48).

[Technical brief](docs/known-issues/visual-parity.md#selected-text-can-look-different-from-winui)

Last updated: 2026-11-24.

<a id="picker-text-changes-color-as-a-whole-row-while-scrolling"></a>

## Picker glyph color at the accent band

Priority: P3.

Summary: Stock picker rows clip a second foreground rendering to the stationary accent band as glyphs cross its edge.

Affects: Scrolling `DatePicker` and `TimePicker` looping selectors.

Status: Stock text and numeric rows clip the accent glyph foreground to the fixed band. Custom item templates own their foreground rendering.

[Technical brief](docs/known-issues/visual-parity.md#picker-text-changes-color-as-a-whole-row-while-scrolling)

Last updated: 2026-11-24.

<a id="colorpicker-has-one-spectrum-shape-and-layout"></a>

## ColorPicker spectrum shapes and layouts

Priority: P3.

Summary: The default picker uses a rectangular saturation-by-value spectrum and a hue slider; applications can choose a ring, alternate HSV axes, and bounds.

Affects: ColorPicker layouts that need a ring, another orientation, component order, or custom range.

Status: The picker supports box and ring shapes, HSV axis order and ranges, and a third-channel slider.

Guidance: Set `SpectrumShape`, `SpectrumAxes`, and the needed HSV bounds. [ColorPicker setup](docs/controls.md#text-forms-and-pickers)

[Technical brief](docs/known-issues/visual-parity.md#colorpicker-has-one-spectrum-shape-and-layout)

Last updated: 2026-11-24.

<a id="colorpicker-hex-edits-apply-when-committed"></a>

## ColorPicker hex input timing

Priority: P3.

Summary: Hex edits commit on Enter or focus loss. Hue text also accepts 360 as equivalent to zero.

Affects: `ColorPicker` text entry and app logic that expects live updates.

Status: `IsLiveHexInputEnabled` publishes complete valid edits as they are typed. The default publishes on commit.

Guidance: Enable `IsLiveHexInputEnabled` for live hex edits, or press Enter to apply an edit and keep focus.

[Technical brief](docs/known-issues/visual-parity.md#colorpicker-hex-edits-apply-when-committed)

Last updated: 2026-11-24.

<a id="contentdialog-always-dims-surrounding-content-and-uses-bounded-sizing"></a>

## ContentDialog smoke and sizing customization

Priority: P3.

Summary: The stock overlay creates a smoke layer and uses bounded dialog sizing.

Affects: `ContentDialog` hosts that need transparent smoke or full-window layout.

Status: Existing customization supports a transparent smoke brush and local size and alignment overrides while retaining modal input.

Guidance: Set the size and alignment on the dialog. Override `SmokeFillColorDefaultBrush` on the owner for custom dimming.

[Technical brief](docs/known-issues/visual-parity.md#contentdialog-always-dims-surrounding-content-and-uses-bounded-sizing)

Last updated: 2026-11-24.

<a id="breadcrumbbar-overflow-keeps-the-original-trail-scrollable"></a>

## BreadcrumbBar overflow menu

Priority: P3.

Summary: Narrow layouts hide leading crumbs in an ellipsis menu while keeping the current location visible in the trail.

Affects: Narrow `BreadcrumbBar` layouts.

Status: Addressed in the stock template. The ellipsis holds the hidden leading items and the current location stays visible.

Guidance: Use the ellipsis menu to reach hidden leading locations. Visible crumbs stay available in the trail.

[Technical brief](docs/known-issues/visual-parity.md#breadcrumbbar-overflow-keeps-the-original-trail-scrollable)

Last updated: 2026-11-24.

<a id="pipspager-arrows-do-not-shrink-when-pressed"></a>

## PipsPager arrow press scale

Priority: P3.

Summary: The default previous and next glyphs change color and scale to 0.875 while pressed.

Affects: Stock `PipsPager` navigation buttons.

Status: The stock arrow glyph scales while pressed. The button retains its layout and hit area.

[Technical brief](docs/known-issues/visual-parity.md#pipspager-arrows-do-not-shrink-when-pressed)

Last updated: 2026-11-24.

<a id="stock-list-tree-and-tab-item-backgrounds-lack-distinct-press-feedback"></a>

## Stock list, tree, and tab item press feedback

Priority: P3.

Summary: Stock list, tree, and tab items use a distinct pressed background alongside hover and selection styling.

Affects: Default list box, list view, tree view, and tab item backgrounds.

Status: Stock item templates style the pressed surface. Custom templates own their interaction visuals.

Guidance: Custom item templates can use their own pressed visual and should clear it when input ends or a container is recycled.

[Technical brief](docs/known-issues/visual-parity.md#stock-list-tree-and-tab-item-backgrounds-lack-distinct-press-feedback)

Last updated: 2026-11-24.

<a id="numberbox-compact-shows-spin-buttons-inline"></a>

## NumberBox Compact spin button popup

Priority: P3.

Summary: Hover or keyboard focus reveals a spin popup without reserving space inside the editor row.

Affects: `NumberBox` Compact mode.

Status: Compact mode uses a spin popup without reserving inline space.

Guidance: Set `SpinButtonPlacementMode=Inline` if the spin buttons should stay visible.

[Technical brief](docs/known-issues/visual-parity.md#numberbox-compact-shows-spin-buttons-inline)

Last updated: 2026-11-24.

<a id="treeview-rows-can-be-taller-than-winui-rows"></a>

## TreeView row minimum height

Priority: P3.

Summary: The stock Fluence row minimum is 28 DIPs, matching the comparable WinUI resource. Larger content can increase actual row height.

Affects: Stock `TreeViewItem` geometry.

Status: The stock row minimum is 28 DIPs. Custom content can still request a taller row.

Guidance: Apply an item style with the row height your layout requires.

[Technical brief](docs/known-issues/visual-parity.md#treeview-rows-can-be-taller-than-winui-rows)

Last updated: 2026-11-24.

<a id="selected-tabview-tabs-have-square-lower-corners"></a>

## Selected TabView lower joins

Priority: P3.

Summary: The stock selected tab draws left and right lower joins with the content pane.

Affects: Stock `TabViewItem` geometry.

Status: The stock selected tab has lower join shapes. Native DPI and display qualification remains open.

[Technical brief](docs/known-issues/visual-parity.md#selected-tabview-tabs-have-square-lower-corners)

Last updated: 2026-11-24.

<a id="settingsexpander-highlights-only-the-chevron-on-hover"></a>

## SettingsExpander header feedback

Priority: P3.

Summary: The SettingsExpander header changes its full surface on hover and press while a nested general Expander retains its own chevron states.

Affects: Default SettingsExpander header styling.

Status: The stock SettingsExpander header styles the entire toggle surface on hover and press.

[Technical brief](docs/known-issues/visual-parity.md#settingsexpander-highlights-only-the-chevron-on-hover)

Last updated: 2026-11-24.
