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

using System.Collections.Generic;
using Fluence.Wpf.Demo.Pages;

namespace Fluence.Wpf.Demo
{
    /// <summary>
    /// The single source of truth for the gallery pages: their navigation entries, order, routes,
    /// and page factories.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Every entry in <see cref="Items"/> drives one row in the left-pane <c language="csharp">NavigationView</c>,
    /// in array order, and <c language="csharp">MainWindow</c> creates the page through the entry's
    /// <see cref="DemoNavigationItem.CreatePage"/> factory. The gallery shell and sample contract tests
    /// read their page lists from this catalog too. To add a gallery page, add one
    /// <see cref="DemoNavigationItem"/> to the <c language="csharp">CatalogItems</c> array below.
    /// </para>
    /// <para>
    /// The Settings page is not in <see cref="Items"/> because it lives in the
    /// <c language="xaml">NavigationView.FooterMenuItems</c> slot. Its entry is <see cref="SettingsItem"/>.
    /// </para>
    /// </remarks>
    internal static class DemoNavigationCatalog
    {
        private static readonly (GalleryControlFamily Family, string Title, string Description)[] FamilyDescriptors =
        [
            (GalleryControlFamily.Design, "Design", "Color, icons, typography, materials, and accessibility"),
            (GalleryControlFamily.InputAndEditing, "Input and editing", "Fields, choices, dates, and rich editing"),
            (GalleryControlFamily.CommandsAndFeedback, "Commands and feedback", "Buttons, command bars, InfoBars, and progress indicators"),
            (GalleryControlFamily.CollectionsAndData, "Collections and data", "ListView, DataGrid, and TreeView"),
            (GalleryControlFamily.Navigation, "Navigation", "NavigationView, SplitView, and TabView"),
            (GalleryControlFamily.LayoutAndSettings, "Layout and settings", "Layout panels, GridSplitter, and SettingsCard"),
        ];

        internal static IReadOnlyList<(GalleryControlFamily Family, string Title, string Description)> Families => FamilyDescriptors;

        private static readonly DemoNavigationItem[] CatalogItems =
        [
            DemoNavigationItem.Create("Home", "home", "overview welcome start", "\uE80F", isDefault: true, static _ => new GalleryHomePage()),
            DemoNavigationItem.Create("Colors", "colors", "color brush swatch theme resource high contrast accent", "\uE790", isDefault: false, static _ => new GalleryColorsPage(), GalleryControlFamily.Design, "Color tokens and theme brushes", "RadialGradientBrush.png"),
            DemoNavigationItem.Create("Icons", "icons", "fonticon icon segoe fluent symbols", "\uED58", isDefault: false, static _ => new GalleryIconsPage(), GalleryControlFamily.Design, "Fluent glyphs and icon sources", "IconElement.png"),
            DemoNavigationItem.Create("Typography", "typography", "text textblock font style type ramp", "\uE8D2", isDefault: false, static _ => new GalleryTypographyPage(), GalleryControlFamily.Design, "Type ramp and text styles", "TextBlock.png"),
            DemoNavigationItem.Create("Acrylic", "acrylic", "acrylic material blur backdrop tint opacity luminosity fallback", "\uE790", isDefault: false, static _ => new GalleryAcrylicPage(), GalleryControlFamily.Design, "Acrylic material and backdrop", "Acrylic.png"),
            DemoNavigationItem.Create("Accessibility", "accessibility", "screen reader narrator automation keyboard focus contrast rtl", "\uE776", isDefault: false, static _ => new GalleryAccessibilityPage(), GalleryControlFamily.Design, "Keyboard, contrast, and automation", "Accessibility.png"),
            DemoNavigationItem.Create("Inputs", "inputs", "textbox passwordbox numberbox slider rangeselector range selector text input validation", "\uE70F", isDefault: false, static _ => new GalleryInputsPage(), GalleryControlFamily.InputAndEditing, "TextBox, NumberBox, Slider", "TextBox.png"),
            DemoNavigationItem.Create("Selection", "selection", "checkbox radio radiobutton radiobuttons toggle switch toggleswitch combobox rating", "\uE73E", isDefault: false, static _ => new GallerySelectionPage(), GalleryControlFamily.InputAndEditing, "CheckBox, RadioButtons, ComboBox", "ComboBox.png"),
            DemoNavigationItem.Create("Pickers", "forms", "forms datepicker calendar datepicker timepicker time picker colorpicker colorpickerbutton color picker swatch", "\uE7C3", isDefault: false, static _ => new GalleryFormsPage(), GalleryControlFamily.InputAndEditing, "DatePicker, TimePicker, ColorPicker", "DatePicker.png"),
            DemoNavigationItem.Create("Editing", "toolkit-extensions", "imagecropper crop tokenizingtextbox token richtexteditor rich text", "\uE943", isDefault: false, static _ => new GalleryToolkitExtensionsPage(), GalleryControlFamily.InputAndEditing, "ImageCropper, RichTextEditor", "RichEditBox.png"),
            DemoNavigationItem.Create("Buttons", "buttons", "button dropdownbutton splitbutton hyperlinkbutton repeatbutton togglebutton togglesplitbutton splittogglebutton accent icon iconsourceelement animatedicon icon sources animated icon", "\uE8E5", isDefault: false, static _ => new GalleryButtonsPage(), GalleryControlFamily.CommandsAndFeedback, "Buttons and command actions", "Button.png"),
            DemoNavigationItem.Create("Menus", "menus", "menu menubar contextmenu tooltip dropdown split flyout command dialog message box contentdialog teachingtip commandbar appbartogglebutton app bar toggle radiomenuflyoutitem radio menu", "\uE115", isDefault: false, static _ => new GalleryMenusPage(), GalleryControlFamily.CommandsAndFeedback, "Menus and flyouts", "MenuFlyout.png"),
            DemoNavigationItem.Create("Status", "status", "infobar info bar progressbar progressring progress ring busy shimmer skeleton loading", "\uE916", isDefault: false, static _ => new GalleryStatusPage(), GalleryControlFamily.CommandsAndFeedback, "InfoBar and progress", "InfoBar.png"),
            DemoNavigationItem.Create("Data", "data", "collections card listbox listview collection empty state data binding observablecollection datatemplate selection items layout personpicture person picture flipview flip view itemcontainer item container metadatacontrol metadata image", "\uE8FD", isDefault: false, static _ => new GalleryDataPage(), GalleryControlFamily.CollectionsAndData, "Lists and collections", "ListView.png"),
            DemoNavigationItem.Create("DataGrid", "data grid", "datagrid table tableview grid rows columns sort group filter edit validation", "\uE80A", isDefault: false, static _ => new GalleryDataGridPage(), GalleryControlFamily.CollectionsAndData, "Rows, columns, and sorting", "GridView.png"),
            DemoNavigationItem.Create("Trees", "trees", "treeview hierarchy expand collapse selection", "\uE8EB", isDefault: false, static _ => new GalleryTreesPage(), GalleryControlFamily.CollectionsAndData, "Hierarchical data", "TreeView.png"),
            DemoNavigationItem.Create("Navigation", "navigation", "navigationview pane left top compact splitview split view breadcrumbbar breadcrumb pipspager pager selectorbar slide navigation presenter slidenavigationpresenter crossfade infobadge info badge", "\uE700", isDefault: false, static _ => new GalleryNavigationPage(), GalleryControlFamily.Navigation, "NavigationView and wayfinding", "NavigationView.png"),
            DemoNavigationItem.Create("Tabs", "tabs", "tabcontrol tabview tab tabs document close add", "\uF22C", isDefault: false, static _ => new GalleryTabsPage(), GalleryControlFamily.Navigation, "Tabbed workspaces", "TabView.png"),
            DemoNavigationItem.Create("Layout", "layout", "border dockpanel stackpanel expander separator layout surface gridsplitter smoothscrollviewer virtualizinguniformgrid virtualizing grid staggeredpanel staggered spacedwrappanel wrap panel relativepanel relative panel propertysizer property sizer switchpresenter switch presenter", "\uECA5", isDefault: false, static _ => new GalleryLayoutPage(), GalleryControlFamily.LayoutAndSettings, "Panels and layout", "Grid.png"),
            DemoNavigationItem.Create("Settings controls", "upstream", "settingscard settings card settingsexpander settings expander", "\uE8F1", isDefault: false, static _ => new GalleryUpstreamPage(), GalleryControlFamily.LayoutAndSettings, "SettingsCard and SettingsExpander", "Expander.png"),
        ];

        /// <summary>
        /// Gets the ordered sequence of navigation items that populate the gallery left pane.
        /// </summary>
        public static IEnumerable<DemoNavigationItem> Items => CatalogItems;

        internal static string? GetSectionHeading(DemoNavigationItem? previous, DemoNavigationItem item)
        {
            return item.Family is GalleryControlFamily family && previous?.Family != family
                ? FamilyDescriptors[(int)family].Title
                : null;
        }

        /// <summary>
        /// Gets the Settings entry. The shell shows it in the navigation footer, not in <see cref="Items"/>,
        /// and passes itself to the page so Settings can change the shell's backdrop and chrome.
        /// </summary>
        public static DemoNavigationItem SettingsItem { get; } =
            DemoNavigationItem.Create("Settings", "settings", "settings options preferences", "", isDefault: false, static owner => new GallerySettingsPage(owner));
    }
}
