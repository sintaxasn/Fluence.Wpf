# Control behavior issue briefs

<a id="treeview-selection-can-omit-unrealized-descendants"></a>

## TreeView selection across unrealized descendants

**Supported setup.** Assign an `ITreeViewSelectionAdapter` in Multiple mode. The adapter enumerates the complete data hierarchy and writes its persistent checked state. Bind each container to that same state. [TreeView setup](../controls.md#data-collections-and-people)

**Container-managed fallback.** In Multiple mode without a data adapter, a definite check or uncheck on a collapsed branch records the intended state for each unrealized child occurrence. When WPF generates that child, the tree applies the pending state through the usual checked-state binding and continues the cascade into its descendants. The cascade leaves collapsed branches closed and reconciles the existing `SelectedItems` list as containers become available. WPF evaluates deeper hierarchical bindings when their containers are prepared, so pending intent alone cannot write every descendant's model value or include it in `SelectedItems`. [TreeView.cs](../../Fluence.Wpf/Controls/TreeView.cs) · [TreeViewItem.cs](../../Fluence.Wpf/Controls/TreeViewItem.cs)

**Collection and container lifetime.** A move carries pending intent with the same occurrence. Removal, replacement, or reset discards the affected pending entries. New occurrences keep their own initial checked value, including when an application removes and reinserts the same data item. Pending entries belong to the branch container and expire when it retires or the tree leaves Multiple mode.

**Previous reproduction.** Before deferred replay, a hidden STA probe on .NET Framework 4.7.2 and .NET 10 checked a collapsed parent with a `TwoWay` binding. Its `SelectedItems` list contained only the parent. The child and grandchild remained unchecked after expansion, and the converter supplying the grandchild first ran during child-container preparation. A fresh parent toggle after expansion cascaded to all four items.

**Binding timing.** In a second offscreen probe on both full test frameworks, nested `TwoWay` bindings using `Default` or `PropertyChanged` were already active after base container preparation. `SetCurrentValue` updated the expected child model exactly once there and at `DispatcherPriority.Loaded`. Deferred replay gives collection and generator changes time to settle before matching pending child occurrences.

**Regression coverage.** The collapsed-cascade tests exercise nested expansion, the latest check or uncheck, collection moves, removed and replaced occurrences, reset, and the identity of the live selection list. [TreeViewTests.cs](../../Fluence.Wpf.Tests/Control/TreeViewTests.cs)

**Current behavior.** With an `ITreeViewSelectionAdapter`, a branch check walks the data hierarchy before WPF realizes descendants, writes model state through the adapter, and keeps `SelectedItems` in sync with checked data occurrences. Without an adapter, deferred container replay remains the fallback described above. [TreeView tests](../../Fluence.Wpf.Tests/Control/TreeViewTests.cs)

**Remaining check.** Verify an application's adapter against its own hierarchy changes, especially duplicate item references and replacement of a parent container.

<a id="treeview-multiple-selection-can-realize-every-root-item"></a>

## TreeView multiple selection and virtualization

**Current behavior.** With `DataSelectionAdapter`, a height-constrained Multiple-mode tree can use a virtualizing `VirtualizingStackPanel` and logical scrolling. Selection lives in the data hierarchy while containers recycle. Without the adapter, Multiple mode retains physical scrolling so container-backed checks remain available. [TreeView.xaml](../../Fluence.Wpf/Themes/Controls/TreeView.xaml) · [TreeView.cs](../../Fluence.Wpf/Controls/TreeView.cs)

**Regression coverage.** The existing Single and None opt-in tests, Multiple physical-fallback test, and adapter-backed Multiple test cover bounded realization, unrealized child selection, and mode changes. [TreeViewTests.cs](../../Fluence.Wpf.Tests/Control/TreeViewTests.cs)

**Remaining check.** Keep the viewport bounded and the panel virtualizing in consuming layouts. A caller that disables virtualization or gives the tree unbounded height can still realize the full source.

## DataGrid can briefly report a rejected selection in native collections

**Context and cause.** The native grid can update `SelectedItems` or `SelectedCells` before the Fluence override receives the rejected selection. `OnSelectionChanged` and `OnSelectedCellsChanged` suppress rejected public events. `ScheduleClearSelection` enqueues a `DispatcherPriority.Send` cleanup because native selection bookkeeping is not re-entrant. Fluence separately coerces `SelectedItem`, `SelectedIndex`, and `SelectedValue` while selection is disabled. [DataGrid.cs](../../Fluence.Wpf/Controls/DataGrid.cs)

**Previous work.** Existing tests add a row or cell with selection disabled, drain the dispatcher, and check the empty collections and suppressed consumer events. The rapid re-enable tests protect valid selection that follows a rejected add. A current cell can still enter edit mode through `BeginEdit()`. The November 19 audit verified those paths in source and left physical mouse and keyboard routes for targeted interaction verification. [DataGridTests.cs](../../Fluence.Wpf.Tests/Control/DataGridTests.cs)

**Investigate.** Reproduce separately with full-row and cell selection. Record the collection during its notification, immediately after a direct `Add`, and after the dispatcher drains. Record the three single-selection properties and public event counts alongside the collection. Verify existing selection removal when disabling selection and repeat with immediate re-enable before the queued clear. Determine which originating paths can reject a change before WPF updates the collection. Check the closest native input and editing tests before attempting a synchronous clear.

**Done when.** The fixed path stops exposing rejected entries to observers while keeping single-selection properties empty and rejected events suppressed. Existing selection removal, subsequent valid selection, current-cell navigation, and editing retain their behavior. Report which direct collection and native input paths were verified.

<a id="hidden-navigationview-items-can-keep-a-stale-width"></a>

## Hidden NavigationView item width recovery

**Current behavior.** Top-mode overflow caches each item's natural width. A collapsed item has no ordinary `SizeChanged` signal, so `NavigationViewItem` observes hidden content changes, including nested text, and requests a fresh width measurement and overflow layout. `AutomationProperties.Name` supplies the overflow label independently of width. [NavigationViewItem.cs](../../Fluence.Wpf/Controls/NavigationViewItem.cs) · [NavigationView.cs](../../Fluence.Wpf/Controls/NavigationView.cs)

**Previous work.** The corrected paths evict the width and schedule Top overflow reflow. `NavigationView_TopMode_ReplacingHiddenContentRecoversItemAsync` and `NavigationView_TopMode_ChangingHiddenChildTextRecoversItemAsync` cover replacement and direct text. `NavigationView_TopMode_ExactFitBoundaryDoesNotFlapLastItemAsync` protects the recovery margin from oscillation. [NavigationViewTopModeTests.cs](../../Fluence.Wpf.Tests/Control/NavigationViewTopModeTests.cs)

**Regression coverage.** Top-mode tests cover replacement, direct and nested text changes while hidden, exact-fit recovery, and observer teardown. [NavigationViewTopModeTests.cs](../../Fluence.Wpf.Tests/Control/NavigationViewTopModeTests.cs)

**Remaining check.** Verify custom content whose measured width changes without a text or property notification in the consuming application.

## AutoSuggestBox raises TextChanged for each edit

**Supported setup.** Use `LookupDelay` and `LookupRequested` for delayed user-input lookups. Capture the query before awaiting and apply results only while `CheckCurrent()` is true. The caller can cancel work it has already started. [AutoSuggestBox setup](../controls.md#text-forms-and-pickers)

**Context and cause.** The template editor's `OnTextBoxTextChanged` assigns the public `Text` under the `UserInput` reason. `OnTextPropertyChanged` synchronizes the editor and calls `RaiseTextChanged` synchronously. That method captures the current text for `CheckCurrent()` before notifying subscribers. WinUI's reference implementation has a 150 ms TextChanged timer. [AutoSuggestBox.cs](../../Fluence.Wpf/Controls/AutoSuggestBox.cs) · [WinUI implementation](https://github.com/microsoft/microsoft-ui-xaml/blob/main/dxaml/xcp/dxaml/lib/AutoSuggestBox_Partial.cpp)

**Previous work.** The user-edit and programmatic-edit tests assert their distinct reasons. Commitment runs `SuggestionChosen`, updates text if `UpdateTextOnSelect` is enabled, and then runs `QuerySubmitted`. Keyboard preview restores typed text on cancellation. The embedded token editor also leaves navigation keys to an active input method. The synchronous event still delivers text changes immediately, so applications own the lookup schedule. [AutoSuggestBoxTests.cs](../../Fluence.Wpf.Tests/Control/AutoSuggestBoxTests.cs)

**Investigate.** Record reason, text, event order, and lookup start for several quick edits followed by Enter. Compare with a programmatic update and a committed suggestion. For app-side throttling, cancel the previous lookup or assign a request generation, and use `CheckCurrent()` before applying results. A generation also handles typing back to the same text. For a control change, agree on opt-in coalescing before changing defaults and define cancellation on unload and template replacement. Prefer controllable scheduling to fixed sleep delays in tests.

**Done when.** The chosen policy limits lookups for a typing burst, displays results only for the newest request, and preserves notification reasons and commitment ordering.

<a id="adding-a-datagrid-group-style-after-load-can-miss-the-first-group-level"></a>

## Adding a DataGrid group style after load

**Current behavior.** When `GroupStyle` is empty at load, the grid installs a Fluent fallback. The first application style appended later replaces that owned fallback, so it applies at level zero. Styles supplied before load and a `GroupStyleSelector` remain caller-owned. [DataGrid.cs](../../Fluence.Wpf/Controls/DataGrid.cs) · [WPF group-style selection](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ItemsControl.cs#L1317-L1344)

**Regression coverage.** Tests cover default insertion, late first-style replacement, grouped virtualization, and group expand/collapse behavior. [DataGridTests.cs](../../Fluence.Wpf.Tests/Control/DataGridTests.cs)

**Remaining check.** If a consumer supplies multiple grouping levels, confirm the intended style order after its own collection updates.

<a id="grouping-a-datagrid-can-realize-every-row"></a>

## Grouped DataGrid virtualization

**Current behavior.** The stock theme enables recycling and `VirtualizingPanel.IsVirtualizingWhenGrouping=True`. Its physical-scrolling fallback applies when an application explicitly turns grouped virtualization off. A bounded viewport and compatible group template are still required for bounded realization. [DataGrid.xaml](../../Fluence.Wpf/Themes/Controls/DataGrid.xaml) · [WPF grouped virtualization setting](https://learn.microsoft.com/en-us/dotnet/api/system.windows.controls.virtualizingpanel.isvirtualizingwhengrouping)

**Regression coverage.** Tests bound realization of a large grouped source, check the grouped header contribution to extent, preserve the ungrouped baseline, and cover the explicit opt-out fallback. [DataGridTests.cs](../../Fluence.Wpf.Tests/Control/DataGridTests.cs)

**Remaining check.** If a consumer still realizes all rows, inspect its height constraint, items panel, group template, and local virtualization properties.

<a id="tabview-tabs-cannot-be-reordered-or-torn-off-by-dragging"></a>
<a id="tab-dragging-stays-within-its-current-strip"></a>

## Tab dragging across strips and tear-out handoff

**Supported setup.** Set `CanTransferTabs` on source and destination. The destination can cancel `TabTransferRequested`. Use `TabTearOutRequested` to create and choose the receiving window in the host application. [TabView setup](../controls.md#navigation-and-tabs)

**Current behavior.** `TabView` supports local reorder and opt-in transfer between existing strips. A destination can cancel before the source is removed. `TabTearOutRequested` gives the host application the receiving window choice; the library does not create windows. Transfer a data item or explicitly detach a live WPF visual before attaching it elsewhere. [TabView drag implementation](../../Fluence.Wpf/Controls/TabView.Reorder.cs) · [WinUI TabView interactions](https://learn.microsoft.com/en-us/windows/apps/develop/ui/controls/tab-view#tab-tear-out)

**Regression coverage.** Tests cover local reorder, cross-strip acceptance and cancellation, collection ownership, and selection. The TabView suite also covers retemplating, selected-header reveal, and overflow in both flow directions. [Reorder tests](../../Fluence.Wpf.Tests/Control/TabViewReorderTests.cs) · [TabView tests](../../Fluence.Wpf.Tests/Control/TabViewTests.cs)

**Remaining check.** Native drag gestures need desktop qualification. A host that creates tear-out windows should verify destination lifetime, visual ownership, and focus in its own window manager.
