# Control catalog

This catalog lists the public controls in `Fluence.Wpf.Controls`. Add `xmlns:fluence="http://schemas.fluencewpf.com"` in XAML and call `ApplicationThemeManager.Apply` before creating the first window. The [gallery](../Fluence.Wpf.Demo/README.md) groups live examples by task. The [C# API reference](api/index.md) documents each type's constructors, properties, methods, and events. Follow the [Basic walkthrough](csharp/usage.md) for a runnable XAML example.

## Window and application shell

| Type | Use it for | Start here |
| --- | --- | --- |
| [FluenceWindow](controls/fluence-window.md) | WPF window with a Fluent title bar, caption controls, backdrop policy, and corner preference | [Window guide](how-to/window-and-title-bar.md) |
| [TitleBar](controls/fluence-window.md#title-bar) | Title, back request, pane toggle request, and custom title-area content | [Gallery shell](../Fluence.Wpf.Demo/MainWindow.xaml) |

## Actions and selection

| Types | Use them for | Main behavior |
| --- | --- | --- |
| [Button](controls/button.md), [HyperlinkButton](controls/hyperlink-button.md), [AppBarButton](controls/app-bar-button.md), [RepeatButton](controls/repeat-button.md) | Commands and repeated actions | WPF command and click patterns |
| [ToggleButton](controls/toggle-button.md), [ToggleSwitch](controls/toggle-switch.md) | On/off and optional indeterminate state | Checked state; [ToggleSwitch](controls/toggle-switch.md) exposes a switch presentation |
| [DropDownButton](controls/drop-down-button.md), [SplitButton](controls/split-button.md), [ToggleSplitButton](controls/toggle-split-button.md) | Primary action with a flyout | Flyout opening; toggle split button also reports `IsCheckedChanged` |
| [CheckBox](controls/check-box.md), [RadioButton](controls/radio-button.md) | Independent or exclusive choices | Standard WPF checked state |
| [Slider](controls/slider.md), [RatingControl](controls/rating-control.md) | Select a value or give a rating | Value and change events |

## Text, forms, and pickers

| Types | Use them for | Key detail |
| --- | --- | --- |
| [TextBox](controls/text-box.md), [AutoSuggestBox](controls/auto-suggest-box.md) | Text entry and suggestions | `PlaceholderText`, query and suggestion events, optional delayed lookups |
| Native WPF `PasswordBox` with [PasswordBoxExtensions](controls/password-box-extensions.md) | Password entry | The native sealed control gets an implicit Fluence style and attached properties |
| [NumberBox](controls/number-box.md) | Numeric entry with spin behavior | `Value`, `ValueChanged`, inline buttons or compact chevrons inside the field that open spin buttons on focus |
| [ComboBox](controls/combo-box.md) | Choose from a drop-down list | `ItemsSource` collections, selection, editable text, and placeholder support |
| [DatePicker](controls/date-picker.md), [TimePicker](controls/time-picker.md) | Choose a date or time | Empty fields show separate date or time segments. Set `PlaceholderText` to display a single prompt instead. |
| [ColorPicker](controls/color-picker.md) | Choose a color | `Color`, `ColorChanged`, configurable spectrum and optional live hex input |

Give each editor a visible label and connect it with `AutomationProperties.LabeledBy="{Binding ElementName=FieldLabel}"`, where `FieldLabel` names the label element. Put supplementary instructions in `AutomationProperties.HelpText`. This composition works for Fluence `TextBox` and native WPF `PasswordBox`; a placeholder does not replace the field label.

Set a positive `AutoSuggestBox.LookupDelay` to handle `LookupRequested` after typing pauses. `TextChanged` still fires synchronously. For an asynchronous lookup, capture the query before awaiting and use the event's `CheckCurrent()` before publishing suggestions. The handler owns cancellation of requests it has already started.

`ColorPicker.SpectrumShape` chooses `Box` or `Ring`. `SpectrumAxes` sets the order of two HSV channels and the slider edits the third. Hue limits are in degrees from 0 to 360. When the slider edits hue, its gradient spans the selected limits. Saturation and value limits range from 0 to 1. Enable `IsLiveHexInputEnabled` to fire `ColorChanged` as soon as the text forms a complete valid hex value.

## Navigation and tabs

| Types | Use them for | Main behavior |
| --- | --- | --- |
| [NavigationView](controls/navigation-view.md), [NavigationViewItem](controls/navigation-view.md#navigation-view-item), [NavigationViewItemHeader](controls/navigation-view.md#navigation-view-item-header), [NavigationViewItemSeparator](controls/navigation-view.md#navigation-view-item-separator) | Application destinations in a left or top pane | `ItemInvoked`, `BackRequested`, `PaneDisplayMode`, `FooterMenuItems` |
| [BreadcrumbBar](controls/breadcrumb-bar.md), [BreadcrumbBarItem](controls/breadcrumb-bar.md#breadcrumb-bar-item) | Location hierarchy | Leading crumbs move into the ellipsis menu on narrow layouts. `ItemClicked` reports the original item and index. |
| [PipsPager](controls/pips-pager.md) | A compact sequence of pages | `SelectedIndexChanged` |
| [SelectorBar](controls/selector-bar.md), [SelectorBarItem](controls/selector-bar.md#selector-bar-item) | A compact choice among views | WPF selection model |
| [SlideNavigationPresenter](controls/slide-navigation-presenter.md) | Transition between navigation content | `TransitionEffect` supports directional slides, a crossfade, or an immediate switch. |
| [TabView](controls/tab-view.md), [TabViewItem](controls/tab-view.md#tab-view-item) | Document-like tabs | Add and close requests, `TabWidthMode`, opt-in reorder and data tab transfer |

Set `CanTransferTabs` on both strips to accept moves between separate writable, unshaped item lists on the same dispatcher. The destination can cancel `TabTransferRequested`. Handle `TabTearOutRequested` on the source to create a host window and call `TryTransferTabTo` when the application accepts the move.

## Data, collections, and people

| Types | Use them for | Key detail |
| --- | --- | --- |
| [ListBox](controls/list-box.md), [ListBoxItem](controls/list-box.md#list-box-item), [ListView](controls/list-view.md) | Data-bound item lists | Familiar WPF items, templates, and selection; `ListView.ItemsLayout` chooses layout |
| [TreeView](controls/tree-view.md), [TreeViewItem](controls/tree-view.md#tree-view-item) | Hierarchical collections | Expansion and selection. Supply a `DataSelectionAdapter` to update collapsed descendants before their containers are generated. |
| [DataGrid](controls/data-grid.md) | Tables with sorting, grouping, editing, and validation | WPF columns, sorting, and editing. The stock style enables grouped virtualization in a bounded viewport. |
| [PersonPicture](controls/person-picture.md) | Initials or avatar imagery | Person representation |

For Multiple selection, implement `ITreeViewSelectionAdapter` over the complete synchronous hierarchy and bind `TreeViewItem.IsSelectionChecked` to the same checked state. Notify the binding when `SetChecked` runs and raise `StateChanged` on the UI dispatcher after external model or hierarchy changes. `SelectedItems` updates in place for unrealized and visible nodes. To virtualize the stock template in this mode, enable `VirtualizingPanel.IsVirtualizing` and give the tree a bounded viewport. A tree that uses only hierarchical templates applies pending checks as containers are generated.

## Menus, flyouts, and dialogs

| Types | Use them for | Main behavior |
| --- | --- | --- |
| [Menu](controls/menu.md), [MenuItem](controls/menu.md#menu-item), [ContextMenu](controls/context-menu.md), [ToolTip](controls/tool-tip.md) | Conventional menus and hints | WPF menu and popup interactions |
| [FlyoutBase](controls/flyout.md#flyout-base), [Flyout](controls/flyout.md), [FlyoutPresenter](controls/flyout.md#flyout-presenter) | Attached or programmatic anchored content | `ShowAt`, `Hide`, opening and closing events |
| [CommandBarFlyout](controls/command-bar-flyout.md), [CommandBarFlyoutPresenter](controls/command-bar-flyout.md#command-bar-flyout-presenter) | A flyout with command actions | Provides command buttons in a popup |
| [TeachingTip](controls/teaching-tip.md) | Contextual instruction anchored to UI | `IsOpen`, action and close events |
| [ContentDialog](controls/content-dialog.md) | Modal decision inside an owner window | `ShowAsync`, result enum, button click events |

## Status and layout

| Types | Use them for | Main behavior |
| --- | --- | --- |
| [InfoBar](controls/info-bar.md), [InfoBadge](controls/info-badge.md) | Inline message or compact status | Severity/style and open or close behavior |
| [ProgressBar](controls/progress-bar.md), [ProgressRing](controls/progress-ring.md) | Determinate or indeterminate progress | Progress value or ring state |
| [AcrylicElement](controls/acrylic-element.md) | In-app translucent content surface | Blurs an explicit same-window visual behind sharp content and uses a solid fallback when needed |
| [Card](controls/card.md) | Passive or clickable content panel | `IsClickable` enables its `Click` event. Set `BorderBrush` to customize the default variant's outline. |
| [Border](controls/border.md), [StackPanel](controls/stack-panel.md), [DockPanel](controls/dock-panel.md), [Separator](controls/separator.md), [Expander](controls/expander.md) | Layout and grouped content | WPF layout patterns with Fluent defaults |
| [SmoothScrollViewer](controls/smooth-scroll-viewer.md), [ScrollBarExtensions](controls/smooth-scroll-viewer.md#scroll-bar-extensions) | Scrolling and native scroll bar behavior | Smooth scrolling and attached extensions |

## Text, icons, and images

| Types | Use them for | Key detail |
| --- | --- | --- |
| [TextBlock](controls/text-block.md), [TextBlockExtensions](controls/text-block.md#text-block-extensions) | Fluent typography | Fluence [TextBlock](controls/text-block.md) is a templated `ContentControl`; extensions also serve native text |
| [FontIcon](controls/font-icon.md) | Segoe Fluent icon glyphs | Set `Glyph` and optional icon font size |
| [Image](controls/image.md) | Images with templated corner clipping | Not a subclass of native WPF [Image](https://learn.microsoft.com/dotnet/api/system.windows.controls.image) |

## Accessibility and extensibility

Custom controls expose UI Automation peers under `Fluence.Wpf.Automation`. The gallery includes focus, keyboard, high contrast, and right-to-left examples. Use the [accessibility reference](reference/accessibility.md) when checking an interaction. `Fluence.Wpf.Markup` adds `ThemeResourceExtension` and theme dictionaries for app-authored theme values; see the [theme guide](theming.md#theme-aware-markup).

The `Fluence.Wpf` namespace also contains theme managers, enums, and typed event arguments used by these controls. The [API reference](api/index.md) explains where to look them up.

## Acrylic materials

Apply the theme before creating the first window. Place an explicit backdrop source and every acrylic output in the same WPF window, with the source in a separate sibling subtree. This example uses a fixed recipe for the decorative `Border.Background` surface on the left and a published Light/Dark recipe for the content host on the right.

```xml
<Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
      xmlns:fluence="http://schemas.fluencewpf.com"
      MinHeight="160">
  <Grid.Resources>
    <fluence:AcrylicMaterialRecipe x:Key="FixedAcrylic"
                                   TintColor="#CCFFFFFF"
                                   TintOpacity="1"
                                   FallbackColor="#FFF9F9F9" />
  </Grid.Resources>

  <Grid x:Name="BackdropRoot" Background="DarkSlateBlue">
    <Rectangle Width="160" HorizontalAlignment="Left" Fill="Coral" />
    <Rectangle Width="160" HorizontalAlignment="Right" Fill="MediumAquamarine" />
  </Grid>

  <Grid Margin="24">
    <Grid.ColumnDefinitions>
      <ColumnDefinition Width="*" />
      <ColumnDefinition Width="*" />
    </Grid.ColumnDefinitions>
    <Border Grid.Column="0" Margin="8"
            Background="{fluence:AcrylicBrush BackdropSourceName=BackdropRoot, Recipe={StaticResource FixedAcrylic}}" />
    <fluence:AcrylicElement Grid.Column="1" Margin="8" Padding="20"
                            BackdropSource="{Binding ElementName=BackdropRoot}"
                            Recipe="{DynamicResource AcrylicInAppDefaultRecipe}">
      <TextBlock Foreground="{DynamicResource TextFillColorPrimaryBrush}" Text="Theme-aware host" />
    </fluence:AcrylicElement>
  </Grid>
</Grid>
```

The direct extension creates a separate `VisualBrush` for each concrete `Border.Background`, `Rectangle.Fill`, or `Ellipse.Fill` use. Its `StaticResource` recipe is fixed for that use; a markup-extension property cannot take a live `DynamicResource`. Set `DynamicResource` on the host's `Recipe` property to follow theme and accent changes for the published neutral and accent recipes. The five recipe values are `TintColor`, `TintOpacity`, `TintLuminosityOpacity` (null for automatic), `FallbackColor`, and `AlwaysUseFallback`. The host exposes read-only `IsUsingFallback` for a visible state indicator. Set `AlwaysUseFallback` on a recipe to request the solid mode. See [theme resources](theming.md#acrylic-recipes) for the published values.

| Source or target | Result |
| --- | --- |
| Separate source and output siblings in one `HwndSource`, with translation or axis-aligned scale | Live in-app material when graphics and policy permit |
| Missing or detached source, source/host cycle, rotated or skewed mapping, or nonrectangular source clip | Opaque fallback |
| Source in a `Popup`, another window, or an `HwndHost` airspace region | Opaque fallback; no desktop or cross-window sampling |
| Direct brush in a style setter, shared extension resource, or unsupported deferred target | Unsupported XAML target; use a concrete target or `AcrylicElement` |

High Contrast uses the live opaque system window color. Design mode, `AlwaysUseFallback`, disabled Windows transparency effects, an active saver or unknown power state, unsupported source or graphics, and blend/device failure use an opaque, noise-free fallback. The policy follows Battery Saver and listens for the separate Energy Saver signal on Windows 11 version 24H2 and newer. Software rendering cannot run this PS 3.0 material shader. Keep text and controls in the host content or an unaffected sibling, outside the backdrop effect. The [PowerShell Controls Tour](../Fluence.Wpf.PowerShell.Module/examples/README.md) has a moving same-window source and fallback switch.

The process-wide budget across all windows allows up to four live acrylic surfaces. Each surface can use up to 2,146,176 padded physical pixels, with up to 2,172,672 shared by all surfaces. The source map counts the visible target plus blur padding at its actual DPI. A host that exceeds a limit switches to its opaque, noise-free fallback and can recover when another host unloads, closes, shrinks, loses its source, or enters fallback. These limits contain the measured workload; they do not promise a frame rate. Budget releases queue a retry. Transitions switch directly between the material and its solid fallback. See the [acrylic budget limits](../KNOWN_ISSUES.md#large-or-competing-acrylic-surfaces-can-become-opaque).

## Upstream components

The Gallery's [Settings controls](../Fluence.Wpf.Demo/Pages/GalleryUpstreamPage.xaml) page demonstrates SettingsCard and SettingsExpander. Inputs pairs RangeSelector with Slider. Selection demonstrates RadioButtons, and Data groups ItemContainer and FlipView with its collection examples. Menus shows command bars and radio menu items, Navigation shows SplitView and SelectorBar transitions, Pickers shows ColorPickerButton and the native calendar, and Status shows Shimmer. The main NumberBox example in Inputs includes arithmetic, and Layout includes splitters. The [PowerShell Controls Tour](../Fluence.Wpf.PowerShell.Module/examples/06-ControlsTour.ps1) has a Workflows page.

| Types or resources | Use them for | Important behavior |
| --- | --- | --- |
| [SettingsCard](controls/settings-card.md), [SettingsExpander](controls/settings-expander.md) | Display a setting or a group of settings | A setting's command region leaves the content control independent. The expander uses native expansion semantics and binds its rows through `ItemsSource`. |
| `SegmentedSelectorBarStyle`, `VerticalSegmentedSelectorBarStyle`, [RadioButtons](controls/radio-buttons.md) | Choose one option in a segmented or radio group | Segmented styles opt into a joined treatment on `SelectorBar`. Radio groups provide single selection and an optional header. Data items use Fluent radio buttons and their item template supplies the option label. You can also supply a radio button as an item. |
| [CommandBar](controls/command-bar.md), `CommandBarItem`, [AppBarToggleButton](controls/app-bar-toggle-button.md), `AppBarSeparatorStyle` | Present primary commands and secondary actions | Commands with lower `OverflowPriority` move first. Toggle state stays on the item across presentations. Declare inline commands in a `CommandBarItemCollection` to bind to the bar's data context. |
| `KeyboardAccelerator`, `KeyboardAccelerators`, [RadioMenuFlyoutItem](controls/radio-menu-flyout-item.md) | Add focused shortcuts or exclusive menu choices | Register shortcuts on the element whose focused descendants should receive them. Dispose the registration when that scope closes. Set the same `GroupName` on peer radio items in the owning menu. |
| [RangeSelector](controls/range-selector.md), [ColorPickerButton](controls/color-picker-button.md), `FluentCalendarDatePickerStyle`, `FluentCalendarStyle` | Choose a range, color, or date | Range endpoints stay ordered. The color flyout updates `Color`. Apply the calendar styles to native WPF `DatePicker` and `Calendar` controls. |
| [Shimmer](controls/shimmer.md), [SplitView](controls/split-view.md), `FluentGridSplitterStyle` | Display loading content or divide a surface | Shimmer wraps content: `IsActive` shows a rounded placeholder with a moving highlight; turning it off reveals the content. It keeps a stationary placeholder when motion is disabled or High Contrast is active. SplitView supports `Inline`, `Overlay`, `CompactInline`, and `CompactOverlay`. An open overlay keeps Tab focus within the pane and can return focus to its opener when it closes. The splitter style keeps native resizing and preview. |
| `IncrementalLoadingCollection<T>`, [SwitchPresenter](controls/switch-presenter.md), `SwitchCase`, `SwitchConverter` | Load data in pages or choose content from a value | Construct the collection on the binding dispatcher and request pages explicitly through `LoadMoreAsync`. A switch uses the first matching case or its default. |
| [ItemContainer](controls/item-container.md), [FlipView](controls/flip-view.md) | Show a standalone selection state or browse one item at a time | Embedded controls remain separate from the outer item action. FlipView presents the selected item and exposes previous and next affordances. |
| `NumberBox.AcceptsExpression`, `SlideNavigationPresenter.TransitionEffect` | Parse arithmetic or choose how content changes | Enable expression parsing to evaluate grouped arithmetic with `+`, `-`, `*`, `/`, and `^` on commit. Committed values follow the input language when it changes, and pending edits stay in the field. Navigation can opt into `Fade` or `None`. |

## Layout and editing controls

The Gallery's [Editing](../Fluence.Wpf.Demo/Pages/GalleryToolkitExtensionsPage.xaml) page demonstrates ImageCropper, RichTextEditor, and TokenizingTextBox. The [Layout](../Fluence.Wpf.Demo/Pages/GalleryLayoutPage.xaml) page demonstrates layout panels, PropertySizer alongside GridSplitter, and conditional content with SwitchPresenter. Buttons shows reusable icon sources and AnimatedIcon, and Tabs demonstrates tab reordering in the main TabView sample. The [PowerShell Controls Tour](../Fluence.Wpf.PowerShell.Module/examples/06-ControlsTour.ps1) has Editing and Panels pages.

| Types or resources | Use them for | Key behavior |
| --- | --- | --- |
| [IconSourceElement](controls/icon-source-element.md), `PathIconSource`, `BitmapIconSource`, `ImageIconSource`, [AnimatedIcon](controls/animated-icon.md), `AnimatedIconSource` | Reuse icon definitions and animate named states | Each presenter renders its own visual. Bitmap icons mask the foreground by default. Set `ShowAsMonochrome` to `False` to retain the original bitmap colors and the same visible crop. |
| [VirtualizingUniformGrid](controls/virtualizing-uniform-grid.md), [StaggeredPanel](controls/staggered-panel.md), [SpacedWrapPanel](controls/spaced-wrap-panel.md), [RelativePanel](controls/relative-panel.md) | Arrange fixed cells, variable-height columns, wrapping lines, or sibling-relative content | For uniform virtualization, set `ItemWidth` and `ItemHeight` and use an ungrouped items control with `ScrollViewer.CanContentScroll` and a finite viewport. Use `ElementName` bindings for `RelativePanel` sibling references. Its desired size accounts for opposing anchors and wrapping on an unbounded axis. |
| [ImageCropper](controls/image-cropper.md), [PropertySizer](controls/property-sizer.md), `ControlSizeTrigger` | Crop a bitmap, resize a bound value, or react to a breakpoint | Use source pixels for crop rectangles and `SaveCrop` to write PNG to a stream. The resize handle follows the visible selection. If the selection is fully clipped, use the full-image reset. The sizer clamps `Value` to its range. Enable the size trigger on a loaded element and bind to its `IsActive` result. Size thresholds use device-independent pixels, inclusive minima, and exclusive maxima. |
| [RichTextEditor](controls/rich-text-editor.md), [TokenizingTextBox](controls/tokenizing-text-box.md), `TextBoxExtensions.AutoSelectOnFocus` | Edit rich text, collect tokens, or select text on focus | Assign each rich-text editor its own `FlowDocument`. `IsReadOnly` disables its formatting toolbar. In token input, bind `Tokens` separately from pending `Text` and give the field an accessible name or an associated label. Enter commits the pending text or the selected suggestion. Auto-selection preserves pointer drag selection. |
| `TabView.CanReorderTabs`, `ListViewExtensions.ItemInvokedCommand` | Reorder tabs locally or invoke a command for an item | Tabs move within one strip by drag or Ctrl+Shift+Left/Right. Handle `TabReorderRequested` for sorted views (including custom comparers), filtered or grouped views, and other application-controlled sources. A plain click or Enter on a list item supplies that item to the command. |
| [MetadataControl](controls/metadata-control.md), `MetadataItem`, `ColorContrast` | Present inline metadata with links or compute a color contrast ratio | Metadata can use different spoken and visual separators. For translucent colors, supply an explicit opaque backing color. |
| `BooleanToVisibilityConverter`, `ThresholdToVisibilityConverter`, `EnumValuesExtension` | Bind conditional visibility or populate enum options | The visibility threshold includes equality by default and uses the binding culture. Enum values include duplicate values for aliases. Nullable enums start with a null entry. |

For a loading card, wrap the avatar and each detail in its own `Shimmer` so their placeholder shapes match the eventual content. Bind all the shapes to the same loading flag. They fade into place together, then reveal the details in those same positions when the data arrives. Use `CornerRadius` for the shape and `ShimmerWidth`, `ShimmerOpacity`, and `ShimmerDuration` for the repeating highlight. The Status page uses a user-details card with a name, role, department, email, and phone number, and an explicit loading preview.
