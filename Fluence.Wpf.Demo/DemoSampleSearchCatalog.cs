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
using System.Linq;
using System.Text;

namespace Fluence.Wpf.Demo
{
    /// <summary>
    /// Search index for live cards. This metadata does not construct pages, so the gallery
    /// retains lazy page creation until a result is chosen.
    /// </summary>
    internal static class DemoSampleSearchCatalog
    {
        private const string InputsRoute = "inputs";
        private const string SelectionRoute = "selection";
        private const string FormsRoute = "forms";
        private const string LayoutRoute = "layout";
        private const string ButtonsRoute = "buttons";
        private const string MenusRoute = "menus";
        private const string StatusRoute = "status";
        private const string TreesRoute = "trees";
        private const string NavigationRoute = "navigation";

        private static readonly DemoSampleSearchItem[] Samples =
        [
            Item(InputsRoute, "text-box", "Text Box", "Use text boxes for short text entry. Add icons, clear buttons, and limits when they clarify the expected input."),
            Item(InputsRoute, "text-box-validation", "Text Box Validation", "Show helper text for guidance and validation states for committed feedback."),
            Item(InputsRoute, "auto-suggest-box", "AutoSuggestBox", "Use AutoSuggestBox for search and autocomplete: handle TextChanged to filter suggestions and QuerySubmitted to act on the choice."),
            Item(InputsRoute, "password-box", "Password Box", "Use password boxes for protected text entry, with reveal and strength affordances when appropriate."),
            Item(InputsRoute, "number-box", "Number Box", "Enter numbers with inline or compact spin buttons, or type a calculation in the keyboard-only field."),
            Item(InputsRoute, "slider", "Slider", "Use sliders when a relative value is easier to choose visually than typing a precise number."),
            Item(SelectionRoute, "check-box", "Check Box", "Use check boxes for independent options. Add three-state only when an indeterminate value has meaning."),
            Item(SelectionRoute, "radio-buttons", "Radio Buttons", "Use RadioButtons to choose one configuration. Each option describes what it changes."),
            Item(SelectionRoute, "toggle-switch", "Toggle Switch", "Use toggle switches for settings that take effect immediately."),
            Item(SelectionRoute, "rating-control", "RatingControl", "Use rating when a compact ordered preference is more natural than a numeric input."),
            Item(SelectionRoute, "combo-box", "Combo Box", "Use a combo box when the choices are useful but do not need to stay visible."),
            Item(SelectionRoute, "combo-box-editable", "Combo Box Editable", "Bind to a changing list, or allow typing and commit the editable text."),
            Item(InputsRoute, "range-selector", "RangeSelector", "Use RangeSelector to choose a minimum and maximum together. Press Tab to reach each thumb, then use arrow keys to change the selected interval."),
            Item("data", "item-container", "ItemContainer", "ItemContainer. Flag the selected item for review without changing its selection."),
            Item("data", "flip-view", "FlipView", "Browse one item at a time in FlipView. Use its previous and next controls or keyboard, then compare the compact page indicator in PipsPager."),
            Item(FormsRoute, "time-picker", "TimePicker", "Choose a time from hour and minute columns, with an AM/PM column for 12-hour clocks."),
            Item(FormsRoute, "date-picker", "DatePicker", "Choose a date from month, day, and year columns. This sample uses US date order; other cultures follow their own date order by default."),
            Item(FormsRoute, "calendar-date-picker", "CalendarDatePicker", "Calendar date picker. Choose or type a date in the native WPF DatePicker with a Fluent calendar."),
            Item(FormsRoute, "color-picker", "ColorPicker", "Use ColorPicker for choosing a color from a saturation/value spectrum with a hue slider, alpha, RGB/HSV channel text input, and hex input."),
            Item(FormsRoute, "color-picker-button", "ColorPickerButton", "ColorPickerButton. Open a color picker from a swatch."),
            Item("toolkit-extensions", "image-cropper", "Image Cropper", "ImageCropper. Move or resize a crop, then preview the selected pixels."),
            Item(LayoutRoute, "property-sizer", "PropertySizer", "PropertySizer. Drag or use the arrow keys to change the preview width."),
            Item("toolkit-extensions", "rich-text-editor", "Rich Text Editor", "RichTextEditor. Select text and apply formatting with the toolbar or keyboard."),
            Item("toolkit-extensions", "tokenizing-text-box", "Tokenizing Text Box", "TokenizingTextBox. Type a recipient, choose a suggestion, or press Enter to create a token."),
            Item(ButtonsRoute, "button-text", "Button Text", "A simple Button with text content."),
            Item(ButtonsRoute, "button-graphical", "Button Graphical", "A Button with graphical content."),
            Item(ButtonsRoute, "button-appearances", "Button Appearances", "Built-in appearances applied to Button: Accent for the primary action, Subtle for low-emphasis commands."),
            Item(ButtonsRoute, "button-icons", "Button Icons", "Place icons before or after text when the symbol helps the action scan faster."),
            Item(ButtonsRoute, "hyperlink-button", "Hyperlink Button", "Use HyperlinkButton for lightweight navigation and related secondary actions."),
            Item(ButtonsRoute, "drop-down-button", "Drop Down Button", "Use DropDownButton when all available actions live in the flyout."),
            Item(ButtonsRoute, "split-button", "Split Button", "Use SplitButton when there is one default action plus alternate actions in the flyout."),
            Item(ButtonsRoute, "repeat-button", "Repeat Button", "Use RepeatButton when holding the pointer should raise Click repeatedly."),
            Item(ButtonsRoute, "toggle-button", "Toggle Button", "Use ToggleButton when a command switches a state on or off and should look pressed while active."),
            Item(ButtonsRoute, "toggle-split-button", "Toggle Split Button", "Use ToggleSplitButton when the primary half toggles a state and the flyout chooses which variant of that state to apply."),
            Item(ButtonsRoute, "animated-icon", "Animated Icon", "Icon sources and AnimatedIcon. Reuse one radar icon on both buttons and play each two-second sweep independently."),
            Item(MenusRoute, "menu", "Menu", "Use Menu for persistent command groups. Open View to toggle individual settings or select one reading layout."),
            Item(MenusRoute, "context-menu", "Context Menu", "Use ContextMenu for actions that apply to a selected item or region."),
            Item(MenusRoute, "tool-tip", "Tool Tip", "Use ToolTip for short hints that clarify icons, disabled commands, or risky actions."),
            Item(MenusRoute, "flyout", "Flyout", "Use Flyout for lightweight, light-dismiss popups (details, quick forms, confirmations) anchored to a control."),
            Item(MenusRoute, "content-dialog", "Content Dialog", "Use ContentDialog for modal prompts that require an explicit choice (confirmations, errors, sign-in)."),
            Item(MenusRoute, "teaching-tip", "Teaching Tip", "Use TeachingTip for contextual, non-blocking coaching anchored to a UI element."),
            Item(MenusRoute, "command-bar-flyout", "CommandBarFlyout", "Use CommandBarFlyout for a compact command strip with an overflow menu; commands dismiss the flyout when invoked."),
            Item(MenusRoute, "command-bar", "Command Bar", "CommandBar. Pin and Favorite use AppBarToggleButton. Open More commands to find Protect and Mark as reviewed."),
            Item(StatusRoute, "progress-bar", "Progress Bar", "Use ProgressBar for measurable work where the current value can be reported."),
            Item(StatusRoute, "progress-bar-indeterminate", "Progress Bar Indeterminate", "Use indeterminate mode when work is active but no reliable percentage is available."),
            Item(StatusRoute, "step-progress", "Step Progress", "Use step progress for ordered tasks where users understand the current milestone."),
            Item(StatusRoute, "progress-ring", "Progress Ring", "Use ProgressRing when space is tight or when progress belongs next to compact content."),
            Item(StatusRoute, "info-bar", "Info Bar", "Use InfoBar for inline messages that explain status, validation, or recoverable outcomes."),
            Item(StatusRoute, "shimmer", "Shimmer", "Shimmer. Toggle a loading state for a complete profile card: avatar, name, role, department, email and phone reveal when loading ends."),
            Item("data", "list-view", "List View", "Bind ListView to a collection and use an item template to show each row. Add and remove items, or switch the layout and selection mode. Remove every item to see the empty state."),
            Item("data", "list-box", "List Box", "Use ListBox for compact selection lists. Switch between Single, Multiple, and Extended selection, then select items to compare the behavior."),
            Item("data", "person-picture", "Person Picture", "Use PersonPicture to represent people and contact status in data-heavy views."),
            Item("data", "card", "Card", "Use Card variants to group related data with different levels of visual emphasis."),
            Item("data", "image", "Image", "Use Image to present pictures with a theme-aware stroke; CornerRadius drives the rounded clip from square to circular."),
            Item("data", "metadata-control", "MetadataControl", "Choose a separator to see how MetadataControl presents a document title, format, and reading time on one line."),
            Item("data grid", "data-grid-basic", "DataGrid basics", "A DataGrid with 1,000 rows. Click a header to sort, drag a header edge to resize, and scroll sideways: the first column stays frozen."),
            Item("data grid", "data-grid-grouping", "DataGrid grouping", "Group rows through an ICollectionView and filter them as you type. Group headers collapse and expand."),
            Item("data grid", "data-grid-editing", "DataGrid editing", "Select stars to update a product's rating. Double-click a Product or Quantity cell, then clear the name or enter a negative quantity to see a validation error. Clear rows to see the empty state."),
            Item(TreesRoute, "tree-view-nesting", "Tree View Nesting", "Use TreeViewItem nesting for compact folder, outline, or category hierarchies."),
            Item(TreesRoute, "tree-view-selection", "Tree View Selection", "Handle SelectedItemChanged when selecting a node should update related content."),
            Item(TreesRoute, "tree-view-multiple-selection", "Tree View Multiple Selection", "Use multiple selection when people need to select several nodes from the same hierarchy."),
            Item(TreesRoute, "tree-view-expansion", "Tree View Expansion", "Set IsExpanded directly, or walk the item collection when a command controls the tree."),
            Item(NavigationRoute, "navigation-view-left", "Navigation View Left", "Use a left pane for persistent destinations. Headers and separators group the items, and badges highlight activity."),
            Item(NavigationRoute, "navigation-view-top", "Navigation View Top", "Use top navigation for a small set of peer destinations that should leave the full width for content."),
            Item(NavigationRoute, "navigation-view-compact", "Navigation View Compact", "Use compact mode to preserve space, and enable the back button when the current view can navigate backward."),
            Item(NavigationRoute, "breadcrumb-bar", "Breadcrumb Bar", "Use BreadcrumbBar to show the path to the current location and jump back to any ancestor."),
            Item(NavigationRoute, "pips-pager", "Pips Pager", "Use PipsPager for compact page indication and switching, as in carousels and onboarding flows."),
            Item(NavigationRoute, "slide-navigation-presenter", "Slide Navigation Presenter", "Choose a transition, then switch between Recent, Shared, and Favorites to compare how SlideNavigationPresenter changes views."),
            Item(NavigationRoute, "split-view", "Split View", "SplitView. Use the Project pane switch to open or close the pane. Escape or a click outside the pane also closes it."),
            Item("tabs", "tab-control", "Tab Control", "Use TabControl for related panels that share the same space. Change Tab placement to move the tab strip."),
            Item("tabs", "tab-view", "Tab View", "Use TabView to add and close document tabs. To reorder, drag a tab or focus its header and press Ctrl+Shift+Left or Right."),
            Item(LayoutRoute, "border-and-stack-panel", "Border And Stack Panel", "Border frames a workspace settings group, StackPanel spaces its rows, and Separator divides two independent preferences."),
            Item(LayoutRoute, "dock-panel", "Dock Panel", "DockPanel keeps Clear search on the right while the search field fills the toolbar. Typing filters the file list below."),
            Item(LayoutRoute, "expander", "Expander", "Expander keeps secondary report preferences collapsed until needed, then reveals two toggles and a time-range choice."),
            Item(LayoutRoute, "smooth-scroll-viewer", "Smooth Scroll Viewer", "SmoothScrollViewer holds 60 review items inside a 220-pixel viewport. Scroll to see the full list and position indicator."),
            Item(LayoutRoute, "grid-splitter", "Grid Splitter", "GridSplitter. Drag the separator to resize full file and detail panes, or use the arrow keys when focused."),
            Item(LayoutRoute, "virtualizing-uniform-grid", "Virtualizing Uniform Grid", "VirtualizingUniformGrid. Scroll 10,000 fixed-size items in a bounded viewport."),
            Item(LayoutRoute, "staggered-panel", "Staggered Panel", "StaggeredPanel. Twelve cards of different heights flow into the shortest available column; resize the gallery to see reflow."),
            Item(LayoutRoute, "spaced-wrap-panel", "Spaced Wrap Panel", "SpacedWrapPanel. Eight region cards wrap across several rows; the last card in each row fills the remaining width."),
            Item(LayoutRoute, "relative-panel", "Relative Panel", "RelativePanel. A project workspace anchors owner details, notifications, and a project details expander to neighboring cards in both rows and columns."),
            Item(LayoutRoute, "switch-presenter", "SwitchPresenter", "Choose Details to make SwitchPresenter replace the summary with a breakdown of the reports."),
            Item("upstream", "settings-card", "SettingsCard", "SettingsCard. Select the heading to read the current setting; the independent toggle updates the details immediately."),
            Item("upstream", "settings-expander", "SettingsExpander", "SettingsExpander. Expand a group of optional settings."),
            Item("typography", "type-ramp", "Type Ramp", "Type ramp"),
            Item("acrylic", "acrylic-default", "Acrylic Default", "Default in-app acrylic softens the shapes behind a panel. The material follows the current theme."),
            Item("acrylic", "acrylic-custom-tint", "Acrylic Custom Tint", "Adjust the tint color, tint opacity, and solid fallback color on a custom acrylic brush."),
            Item("acrylic", "acrylic-luminosity", "Acrylic Luminosity", "Compare tint opacity with luminosity opacity to see how each changes the acrylic material."),
        ];

        /// <summary>
        /// Gets the sample links in catalog order.
        /// </summary>
        public static IReadOnlyList<DemoSampleSearchItem> Items => Samples;

        /// <summary>
        /// Finds a sample by its stable page and card identifiers.
        /// </summary>
        /// <param name="route">The owning gallery page route.</param>
        /// <param name="sampleId">The card identifier on that page.</param>
        /// <returns>Whether the sample exists in the search index.</returns>
        public static bool Contains(string route, string sampleId)
        {
            return Samples.Any(item => string.Equals(item.Route, route, StringComparison.OrdinalIgnoreCase)
                && string.Equals(item.SampleId, sampleId, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Ranks sample matches by exact control identity, prefix, phrase, then all words.
        /// </summary>
        /// <param name="query">The user-entered search text.</param>
        /// <returns>The matching samples in relevance order.</returns>
        public static IEnumerable<DemoSampleSearchItem> Search(string query)
        {
            query = query?.Trim() ?? string.Empty;
            string normalized = Normalize(query);
            string[] terms = query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            return Samples.Select(item => (Item: item, Rank: Rank(item, query, normalized, terms)))
                .Where(match => normalized.Length > 0 && match.Rank > 0)
                .OrderByDescending(static match => match.Rank)
                .ThenBy(static match => match.Item.Title, StringComparer.OrdinalIgnoreCase)
                .Select(static match => match.Item);
        }

        private static int Rank(DemoSampleSearchItem item, string query, string normalized, string[] terms)
        {
            string identity = Normalize(item.SampleId);
            string label = item.DisplayTitle;
            string searchable = item.SampleId + " " + label + " " + item.Keywords;
            return string.Equals(identity, normalized, StringComparison.Ordinal)
                || string.Equals(Normalize(label), normalized, StringComparison.Ordinal)
                    ? 100
                    : identity.StartsWith(normalized, StringComparison.OrdinalIgnoreCase)
                        ? 70
                        : searchable.Contains(query, StringComparison.OrdinalIgnoreCase)
                            ? 50
                            : terms.All(term => searchable.Contains(term, StringComparison.OrdinalIgnoreCase)) ? 20 : 0;
        }

        private static string Normalize(string text)
        {
            StringBuilder result = new(text.Length);
            foreach (char character in text)
            {
                if (char.IsLetterOrDigit(character))
                {
                    _ = result.Append(char.ToLowerInvariant(character));
                }
            }
            return result.ToString();
        }

        private static DemoSampleSearchItem Item(string route, string sampleId, string title, string keywords = "")
        {
            return new DemoSampleSearchItem(route, sampleId, title, PageTitle(route), keywords);
        }

        private static string PageTitle(string route)
        {
            return string.Equals(route, "upstream", StringComparison.Ordinal) ? "Settings controls" :
                DemoNavigationCatalog.Items.FirstOrDefault(item => string.Equals(item.Route, route, StringComparison.Ordinal))?.Title
                ?? route;
        }
    }
}
