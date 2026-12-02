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
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Navigation;
using System.Windows.Threading;
using Fluence.Wpf.Controls;
using Fluence.Wpf.Demo.Pages;
using Fluence.Wpf.Helpers;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Gdi;

namespace Fluence.Wpf.Demo
{
    /// <summary>
    /// The main gallery window: a <c language="csharp">FluenceWindow</c> with a <c language="csharp">NavigationView</c> shell that
    /// drives the gallery pages listed in <see cref="DemoNavigationCatalog"/>. It owns the title-bar
    /// layout, search suggestions, the back-navigation stack, and the page cache; each page is
    /// created by its catalog entry's factory the first time it is shown.
    /// </summary>
    internal sealed partial class MainWindow : FluenceWindow
    {
        internal const string GalleryWindowTitle = "Fluence.Wpf \u2014 Control Gallery";

        // Fluent "page refresh" transition metrics: incoming content slides up 150 px while
        // fading in over 300 ms on the decelerating spline (Fluent motion-in-practice guidance
        // for top-level navigation page transitions).
        private const double PageRefreshMilliseconds = 300.0;
        private const double PageRefreshOffsetPixels = 150.0;

        // Maps each NavigationViewItem to its DemoNavigationItem metadata (title, route, keywords).
        private readonly Dictionary<NavigationViewItem, DemoNavigationItem> _navigationItemByContainer =
            [];

        // Lazily populated cache: once a page is created for a container it is reused on every
        // subsequent visit so the page state (expanded expanders, selected options) is preserved.
        private readonly Dictionary<NavigationViewItem, object> _pageByContainer =
            [];

        // Shell history carries the prior page, sample and same-page scroll position so Back
        // can restore a manually positioned page before its first sample link was followed.
        private readonly List<PageHistoryEntry> _navigationBackStack = [];
        private bool _userShowIcon;
        private bool _userShowTitle;
        private ImageSource? _userIcon;
        private string _userTitle;
        private readonly DemoNavigationShellState _navigationState;
        private bool _isNavigatingBack;
        private bool _isUpdatingExtendedTitleOverlap;
        private readonly TranslateTransform _navSearchCenterTransform = new();
        private NavigationViewItem? _currentNavigationItem;
        private string? _currentSampleId;
        private (string Route, string SampleId)? _pendingSampleTarget;
        private object? _pendingPageContent;
        private bool _pageContentRendered;
        private System.Windows.Controls.Image? _titleBarIconView;
        private DependencyPropertyDescriptor? _extendsDpd;
        private DependencyPropertyDescriptor? _paneModeDpd;
        private DependencyPropertyDescriptor? _paneOpenDpd;
        private DependencyPropertyDescriptor? _backEnabledDpd;
        private DependencyPropertyDescriptor? _backVisibleDpd;
        private DependencyPropertyDescriptor? _paneToggleVisibleDpd;

        internal event EventHandler? DemoNavigationPaneStateChanged;

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Major Code Smell", "S3366:\"this\" should not be exposed from constructors", Justification = "This is only demo code.")]
        public MainWindow()
        {
            InitializeComponent();

            NavSearchBox.RenderTransform = _navSearchCenterTransform;

            Title = GalleryWindowTitle;
            SystemThemeWatcher.Watch(this);

            _userShowIcon = ShowIcon;
            _userShowTitle = ShowTitle;
            _userIcon = Icon;
            _userTitle = Title;
            _navigationState = new DemoNavigationShellState(DemoNav, ShellTitleBar);
            _navigationState.Changed += DemoNavigationState_Changed;

            DemoNav?.SelectionChanged += DemoNav_SelectionChanged;
            DemoNav?.ItemInvoked += DemoNav_ItemInvoked;

            PopulateNavigation();
            WatchTitleBarDependencies();
            ApplyTitleBarContentVisibility();
        }

        internal void FitStartupWindowToWorkArea()
        {
            // WPF chooses the startup monitor for CenterScreen. Use the created window's DPI
            // transform to interpret that monitor's work area in WPF layout units.
            Size workArea = SystemParameters.WorkArea.Size;
            HWND handle = (HWND)new WindowInteropHelper(this).Handle;
            HMONITOR monitor = PInvoke.MonitorFromWindow(handle, MONITOR_FROM_FLAGS.MONITOR_DEFAULTTONEAREST);
            MONITORINFO monitorInfo = new() { cbSize = (uint)Marshal.SizeOf<MONITORINFO>() };
            if (monitor != IntPtr.Zero && PInvoke.GetMonitorInfo(monitor, ref monitorInfo) &&
                HwndSource.FromHwnd(handle) is { CompositionTarget: { } target })
            {
                RECT work = monitorInfo.rcWork;
                Matrix toLayoutUnits = target.TransformFromDevice;
                workArea = new Size((work.right - work.left) * toLayoutUnits.M11, (work.bottom - work.top) * toLayoutUnits.M22);
            }

            if (workArea.Width > 0 && workArea.Height > 0)
            {
                MinWidth = Math.Min(MinWidth, workArea.Width);
                MinHeight = Math.Min(MinHeight, workArea.Height);
                Width = Math.Min(Width, workArea.Width);
                Height = Math.Min(Height, workArea.Height);
            }
        }

        protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
        {
            base.OnRenderSizeChanged(sizeInfo);
            if (sizeInfo.WidthChanged)
            {
                _navigationState?.UpdateAutomaticPaneLayout(sizeInfo.NewSize.Width);
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            _extendsDpd?.RemoveValueChanged(this, OnTitleBarDependencyChanged);

            if (_paneModeDpd is not null && DemoNav is not null)
            {
                _paneModeDpd.RemoveValueChanged(DemoNav, OnTitleBarDependencyChanged);
            }

            if (_paneOpenDpd is not null && DemoNav is not null)
            {
                _paneOpenDpd.RemoveValueChanged(DemoNav, OnTitleBarDependencyChanged);
            }

            if (_backEnabledDpd is not null && DemoNav is not null)
            {
                _backEnabledDpd.RemoveValueChanged(DemoNav, OnTitleBarDependencyChanged);
            }

            if (_backVisibleDpd is not null && DemoNav is not null)
            {
                _backVisibleDpd.RemoveValueChanged(DemoNav, OnNavigationBackVisibilityChanged);
            }

            if (_paneToggleVisibleDpd is not null && DemoNav is not null)
            {
                _paneToggleVisibleDpd.RemoveValueChanged(DemoNav, OnTitleBarDependencyChanged);
            }

            DemoNav?.SelectionChanged -= DemoNav_SelectionChanged;
            DemoNav?.ItemInvoked -= DemoNav_ItemInvoked;
            _navigationState.Changed -= DemoNavigationState_Changed;

            base.OnClosed(e);
        }

        private void PopulateNavigation()
        {
            if (DemoNav is null)
            {
                return;
            }

            DemoNav.Items.Clear();
            _navigationItemByContainer.Clear();
            _pageByContainer.Clear();
            _navigationBackStack.Clear();
            _currentNavigationItem = null;
            _currentSampleId = null;

            NavigationViewItem? defaultItem = null;
            DemoNavigationItem? previousItem = null;
            foreach (DemoNavigationItem item in DemoNavigationCatalog.Items)
            {
                if (DemoNavigationCatalog.GetSectionHeading(previousItem, item) is string heading)
                {
                    _ = DemoNav.Items.Add(new NavigationViewItemHeader { Content = heading });
                }

                NavigationViewItem navItem = CreateNavigationItem(item);
                _ = DemoNav.Items.Add(navItem);
                _navigationItemByContainer[navItem] = item;
                if (item.IsDefault)
                {
                    defaultItem = navItem;
                }

                previousItem = item;
            }

            // Settings is a FooterMenuItems entry (authored in XAML). Register its catalog entry so
            // it creates its page through the same EnsurePageContent path as the pane items.
            if (SettingsNavigationItem is NavigationViewItem settingsNavigationItem)
            {
                _navigationItemByContainer[settingsNavigationItem] = DemoNavigationCatalog.SettingsItem;
            }

            if (defaultItem is null && DemoNav.Items.Count > 0)
            {
                defaultItem = DemoNav.Items[0] as NavigationViewItem;
            }

            NavigateToItem(defaultItem);
            UpdateBackNavigationState();
        }

        private static NavigationViewItem CreateNavigationItem(DemoNavigationItem item)
        {
            return new NavigationViewItem
            {
                Content = item.Title,
                Tag = item.Route + " " + item.Keywords,
                Icon = new FontIcon { Glyph = item.Glyph, IconFontSize = 16 },
            };
        }

        private void DemoNav_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DemoNav.SelectedItem is NavigationViewItem selected)
            {
                ShowPage(selected);
            }
        }

        /// <summary>
        /// Selects the pane item whose title, route, or keywords match the supplied tag.
        /// </summary>
        /// <param name="tag">Search tag such as "buttons", "progress ring", or "settings".</param>
        public void NavigateTo(string tag)
        {
            if (string.Equals(tag, "data binding", StringComparison.OrdinalIgnoreCase))
            {
                tag = "data";
            }

            if (DemoNav is null || string.IsNullOrWhiteSpace(tag))
            {
                return;
            }

            _pendingSampleTarget = null;

            if (NavSearchBox is not null && !string.IsNullOrWhiteSpace(NavSearchBox.Text))
            {
                NavSearchBox.Text = string.Empty;
                NavSearchBox.ItemsSource = null;
            }

            if (string.Equals(tag.Trim(), DemoNavigationCatalog.SettingsItem.Route, StringComparison.OrdinalIgnoreCase))
            {
                if (SettingsNavigationItem is NavigationViewItem settingsItem)
                {
                    DemoNav.SelectFooterMenuItem(settingsItem);
                }
                return;
            }

            NavigateToItem(FindFirstMatchingItem(tag));
        }

        /// <summary>
        /// Opens a gallery page and brings its named sample into view. The sample identifier is
        /// stable across card reordering and is shared by search results and page links.
        /// </summary>
        /// <param name="route">The page route from <see cref="DemoNavigationCatalog"/>.</param>
        /// <param name="sampleId">The card's <see cref="DemoSampleControl.SampleId"/>.</param>
        public void NavigateToSample(string route, string sampleId)
        {
            if (string.IsNullOrWhiteSpace(route) || string.IsNullOrWhiteSpace(sampleId)
                || !DemoSampleSearchCatalog.Contains(route, sampleId))
            {
                return;
            }

            NavigationViewItem? item = EnumerateSearchNavigationItems()
                .FirstOrDefault(candidate => _navigationItemByContainer.TryGetValue(candidate, out DemoNavigationItem? metadata)
                    && string.Equals(metadata.Route, route, StringComparison.OrdinalIgnoreCase));
            if (item is null)
            {
                return;
            }

            ClearNavSearch();
            bool isSamePage = ReferenceEquals(_currentNavigationItem, item)
                && ReferenceEquals(PageFrame.Content, EnsurePageContent(item));
            if (isSamePage && !string.Equals(_currentSampleId, sampleId, StringComparison.OrdinalIgnoreCase))
            {
                _navigationBackStack.Add(new PageHistoryEntry(item, _currentSampleId,
                    FindPageScrollViewer(PageFrame.Content)?.VerticalOffset));
                UpdateBackNavigationState();
            }

            _pendingSampleTarget = (route, sampleId);
            if (isSamePage)
            {
                _currentSampleId = sampleId;
            }

            NavigateToItem(item);
            if (isSamePage)
            {
                SchedulePendingSampleFocus();
            }
        }

        private void ClearNavSearch()
        {
            if (NavSearchBox is not null)
            {
                NavSearchBox.Text = string.Empty;
                NavSearchBox.ItemsSource = null;
            }
        }

        private void NavigateToItem(NavigationViewItem? item)
        {
            if (item is null || DemoNav is null)
            {
                return;
            }

            // Footer entries (Settings) are not in DemoNav.Items; route them through the control's
            // footer selection so they raise ItemInvoked and show the footer selection indicator.
            if (ReferenceEquals(item, SettingsNavigationItem))
            {
                DemoNav.SelectFooterMenuItem(item);
                return;
            }

            if (ReferenceEquals(DemoNav.SelectedItem, item))
            {
                ShowPage(item);
            }
            else
            {
                DemoNav.SelectedItem = item;
            }
        }

        /// <summary>
        /// Navigates when a footer item (Settings) is invoked. Main-menu items navigate through
        /// <see cref="DemoNav_SelectionChanged"/>; footer items clear the main selection, so they are
        /// handled here instead.
        /// </summary>
        /// <param name="sender">The source of the event.</param>
        /// <param name="e">The event data.</param>
        private void DemoNav_ItemInvoked(object? sender, NavigationViewItemInvokedEventArgs e)
        {
            if (DemoNav is null || !ReferenceEquals(e.InvokedItemContainer, SettingsNavigationItem))
            {
                return;
            }

            ShowPage(SettingsNavigationItem);
        }

        private void UpdateBackNavigationState()
        {
            _navigationState.SetBackEnabled(_navigationBackStack.Count > 0);
            ApplyTitleBarContentVisibility();
        }

        private object? EnsurePageContent(NavigationViewItem item)
        {
            if (item is null)
            {
                return null;
            }

            if (_pageByContainer.TryGetValue(item, out object? page))
            {
                return page;
            }

            if (!_navigationItemByContainer.TryGetValue(item, out DemoNavigationItem? metadata))
            {
                return null;
            }

            page = metadata.CreatePage(this);
            _pageByContainer[item] = page;
            return page;
        }

        private void NavSearchBox_TextChanged(object sender, AutoSuggestBoxTextChangedEventArgs e)
        {
            // Only user edits rebuild suggestions; suggestion previews while
            // cycling with the arrow keys and programmatic clears must not reopen the popup.
            if (e.Reason is not AutoSuggestionBoxTextChangeReason.UserInput)
            {
                return;
            }

            UpdateNavSearchSuggestions();
        }

        private void NavSearchBox_QuerySubmitted(object sender, AutoSuggestBoxQuerySubmittedEventArgs e)
        {
            if (e.ChosenSuggestion is DemoSampleSearchItem sample)
            {
                NavigateToSample(sample.Route, sample.SampleId);
                return;
            }

            if (e.ChosenSuggestion is DemoNavigationItem chosen)
            {
                NavigateTo(chosen.Route);
                return;
            }

            string query = (e.QueryText ?? string.Empty).Trim();
            if (query.Length is 0)
            {
                return;
            }

            DemoSampleSearchItem? sampleMatch = DemoSampleSearchCatalog.Search(query).FirstOrDefault();
            NavigationViewItem? pageMatch = FindFirstMatchingItem(query);
            if (pageMatch is not null && GetSearchMatchRank(pageMatch, query, query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)) >= 3)
            {
                NavigateToItem(pageMatch);
            }
            else if (sampleMatch is not null)
            {
                NavigateToSample(sampleMatch.Route, sampleMatch.SampleId);
            }
            else
            {
                NavigateToItem(pageMatch);
            }
        }

        private void UpdateNavSearchSuggestions()
        {
            if (DemoNav is null || NavSearchBox is null)
            {
                return;
            }

            string query = (NavSearchBox.Text ?? string.Empty).Trim();
            if (query.Length is 0)
            {
                NavSearchBox.ItemsSource = null;
                return;
            }

            List<object> matches = [];
            string[] terms = query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            NavigationViewItem? exactPage = FindMatchingNavigationItems(query)
                .FirstOrDefault(item => GetSearchMatchRank(item, query, terms) is 3);
            if (exactPage is not null && _navigationItemByContainer.TryGetValue(exactPage, out DemoNavigationItem? exactMetadata))
            {
                matches.Add(exactMetadata);
            }

            matches.AddRange(DemoSampleSearchCatalog.Search(query).Take(12));
            foreach (NavigationViewItem item in FindMatchingNavigationItems(query))
            {
                if (!ReferenceEquals(item, exactPage)
                    && _navigationItemByContainer.TryGetValue(item, out DemoNavigationItem? metadata))
                {
                    matches.Add(metadata);
                }
            }

            NavSearchBox.ItemsSource = matches.Count is 0 ? null : matches;
        }

        private NavigationViewItem? FindFirstMatchingItem(string query)
        {
            return DemoNav is null || string.IsNullOrWhiteSpace(query)
                ? null
                : FindMatchingNavigationItems(query.Trim()).FirstOrDefault();
        }

        private IEnumerable<NavigationViewItem> FindMatchingNavigationItems(string query)
        {
            string[] terms = query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            return EnumerateSearchNavigationItems()
                .Select(item => (Item: item, Rank: GetSearchMatchRank(item, query, terms)))
                .Where(static match => match.Rank > 0)
                .OrderByDescending(static match => match.Rank)
                .Select(static match => match.Item);
        }

        private int GetSearchMatchRank(NavigationViewItem item, string query, string[] terms)
        {
            string title = (item.Content as string) ?? string.Empty;
            _ = _navigationItemByContainer.TryGetValue(item, out DemoNavigationItem? metadata);
            if (string.Equals(title, query, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(metadata?.Route, query, StringComparison.OrdinalIgnoreCase) ||
                (string.Equals(metadata?.Route, DemoNavigationCatalog.SettingsItem.Route, StringComparison.Ordinal)
                    && string.Equals(query, "preferences", StringComparison.OrdinalIgnoreCase)))
            {
                return 3;
            }

            string searchableText = title + " " + item.Tag + " " + metadata?.Keywords;
            if (searchableText.Contains(query, StringComparison.OrdinalIgnoreCase))
            {
                return 2;
            }

            bool matchesAllTerms = terms.All(term => searchableText.Contains(term, StringComparison.OrdinalIgnoreCase));
            return matchesAllTerms ? 1 : 0;
        }

        private IEnumerable<NavigationViewItem> EnumerateSearchNavigationItems()
        {
            foreach (object entry in DemoNav.Items)
            {
                if (entry is NavigationViewItem item)
                {
                    yield return item;
                }
            }
            foreach (object entry in DemoNav.FooterMenuItems)
            {
                if (entry is NavigationViewItem item)
                {
                    yield return item;
                }
            }
        }

        /// <summary>
        /// Shows a gallery page in the shell frame. The pages are <see cref="Page"/> objects, which
        /// WPF only lets a <see cref="Window"/> or a <see cref="Frame"/> parent, so the shell
        /// navigates the frame. The window owns the back stack and clears the frame's journal
        /// after WPF records the new navigation.
        /// </summary>
        /// <param name="item">The navigation entry for the page to show.</param>
        private void ShowPage(NavigationViewItem item)
        {
            if (EnsurePageContent(item) is not object page)
            {
                return;
            }

            if (_pendingSampleTarget is { } target && _navigationItemByContainer.TryGetValue(item, out DemoNavigationItem? requested)
                && !string.Equals(requested.Route, target.Route, StringComparison.OrdinalIgnoreCase))
            {
                _pendingSampleTarget = null;
            }

            if (ReferenceEquals(PageFrame.Content, page))
            {
                if (_pendingPageContent is not null)
                {
                    _pendingPageContent = null;
                    PageFrame.StopLoading();
                }

                return;
            }

            if (!ReferenceEquals(_pendingPageContent, page))
            {
                _pendingPageContent = PageFrame.Navigate(page, new PageNavigation(item, _isNavigatingBack)) ? page : null;
            }
        }

        private void PageFrame_Navigated(object sender, NavigationEventArgs e)
        {
            _pageContentRendered = false;
            while (PageFrame.CanGoBack)
            {
                _ = PageFrame.RemoveBackEntry();
            }

            if (e.ExtraData is not PageNavigation navigation)
            {
                return;
            }

            _pendingPageContent = null;
            if (navigation.IsBack)
            {
                _currentSampleId = _navigationBackStack[^1].SampleId;
                _navigationBackStack.RemoveAt(_navigationBackStack.Count - 1);
            }
            else if (_currentNavigationItem is not null)
            {
                _navigationBackStack.Add(new PageHistoryEntry(_currentNavigationItem, _currentSampleId, scrollOffset: null));
                _currentSampleId = null;
            }

            _currentNavigationItem = navigation.Item;
            if (_pendingSampleTarget is (string targetRoute, string targetId)
                && _navigationItemByContainer.TryGetValue(navigation.Item, out DemoNavigationItem? destination)
                && string.Equals(destination.Route, targetRoute, StringComparison.OrdinalIgnoreCase))
            {
                _currentSampleId = targetId;
            }
            else
            {
                _pendingSampleTarget = navigation.IsBack && _currentSampleId is not null
                    && _navigationItemByContainer.TryGetValue(navigation.Item, out DemoNavigationItem? previous)
                        ? (previous.Route, _currentSampleId)
                        : null;
            }

            AnimatePageIn(e.Content);
            UpdateBackNavigationState();
        }

        private void PageFrame_ContentRendered(object sender, EventArgs e)
        {
            // Frame restores the page's logical focus before raising ContentRendered.
            // Its visual descendants are ready for an explicit sample link at this point.
            _pageContentRendered = true;
            FocusPendingSample();
        }

        /// <inheritdoc />
        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            SchedulePendingSampleFocus();
        }

        private void SchedulePendingSampleFocus()
        {
            if (_pageContentRendered && _pendingSampleTarget is not null)
            {
                DispatcherCallbacks.Post(Dispatcher, FocusPendingSample, DispatcherPriority.Input);
            }
        }

        private void FocusPendingSample()
        {
            if (!_pageContentRendered || !IsActive || _pendingSampleTarget is not (string route, string sampleId) target
                || PageFrame.Content is not DependencyObject page || _currentNavigationItem is null
                || !_navigationItemByContainer.TryGetValue(_currentNavigationItem, out DemoNavigationItem? metadata)
                || !string.Equals(metadata.Route, route, StringComparison.OrdinalIgnoreCase)
                || FindSample(page, sampleId) is not DemoSampleControl sample)
            {
                return;
            }

            sample.Focusable = true;
            AutomationProperties.SetName(sample, sample.SampleDescription);
            sample.BringIntoView(new Rect(0, 0, Math.Max(1, sample.ActualWidth), Math.Min(40, Math.Max(1, sample.ActualHeight))));
            if (sample.Focus() && _pendingSampleTarget == target)
            {
                _pendingSampleTarget = null;
            }
        }

        private static DemoSampleControl? FindSample(DependencyObject parent, string sampleId)
        {
            if (parent is DemoSampleControl sample && string.Equals(sample.SampleId, sampleId, StringComparison.OrdinalIgnoreCase))
            {
                return sample;
            }

            for (int index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
            {
                if (FindSample(VisualTreeHelper.GetChild(parent, index), sampleId) is DemoSampleControl found)
                {
                    return found;
                }
            }

            return null;
        }

        private static SmoothScrollViewer? FindPageScrollViewer(object? page)
        {
            if (page is not DependencyObject root)
            {
                return null;
            }

            if (root is SmoothScrollViewer viewer)
            {
                return viewer;
            }

            for (int index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
            {
                if (FindPageScrollViewer(VisualTreeHelper.GetChild(root, index)) is SmoothScrollViewer found)
                {
                    return found;
                }
            }

            return null;
        }

        private readonly struct PageHistoryEntry(NavigationViewItem item, string? sampleId, double? scrollOffset)
        {
            internal NavigationViewItem Item { get; } = item;
            internal string? SampleId { get; } = sampleId;
            internal double? ScrollOffset { get; } = scrollOffset;
        }

        private sealed class PageNavigation(NavigationViewItem item, bool isBack)
        {
            internal NavigationViewItem Item { get; } = item;
            internal bool IsBack { get; } = isBack;
        }

        /// <summary>
        /// Plays the Fluent "page refresh" transition on the incoming page: the content slides
        /// up <see cref="PageRefreshOffsetPixels"/> while fading 0 to 1 over
        /// <see cref="PageRefreshMilliseconds"/> on the 0,0,0,1 decelerating spline (the
        /// Typography.xaml ControlFastOutSlowInKeySpline motion token, mirrored by value).
        /// Top-level navigation switches use page refresh per the Fluent page-transition
        /// guidance (slide up + fade in, 300 ms, decelerate). The start pose is seeded as a
        /// local value before the clocks start: <c language="csharp">BeginAnimation</c> only takes effect on the
        /// next animation tick, so an unseeded start lets the frame composited right after the
        /// content swap render the page at its rest pose (opaque, unshifted) and the following
        /// frame snap it to the transition start - a visible flash on every navigation. The
        /// clocks hold their end value (<see cref="FillBehavior.HoldEnd"/>) and the Completed
        /// handlers stamp the rest pose and release the clocks in one dispatcher callback, so
        /// the seeded local value can never show through at either end of the transition.
        /// </summary>
        /// <param name="page">The page instance that just became the navigation content.</param>
        private static void AnimatePageIn(object page)
        {
            if (page is not FrameworkElement element)
            {
                return;
            }

            if (element.RenderTransform is not TranslateTransform translate)
            {
                translate = new TranslateTransform();
                element.RenderTransform = translate;
            }

            // Reset the local start values as well as removing the animation clocks.
            if (!MotionHelper.IsMotionEnabled)
            {
                translate.BeginAnimation(TranslateTransform.YProperty, animation: null);
                element.BeginAnimation(OpacityProperty, animation: null);
                translate.Y = 0.0;
                element.Opacity = 1.0;
                return;
            }

            // Seed the start pose so the pre-tick frame already shows it (see summary).
            translate.BeginAnimation(TranslateTransform.YProperty, animation: null);
            element.BeginAnimation(OpacityProperty, animation: null);
            translate.Y = PageRefreshOffsetPixels;
            element.Opacity = 0.0;

            DoubleAnimationUsingKeyFrames translateAnimation = CreatePageRefreshAnimation(PageRefreshOffsetPixels, 0.0);
            translateAnimation.Completed += delegate
            {
                translate.BeginAnimation(TranslateTransform.YProperty, animation: null);
                translate.Y = 0.0;
            };

            DoubleAnimationUsingKeyFrames opacityAnimation = CreatePageRefreshAnimation(0.0, 1.0);
            opacityAnimation.Completed += delegate
            {
                element.BeginAnimation(OpacityProperty, animation: null);
                element.Opacity = 1.0;
            };

            translate.BeginAnimation(TranslateTransform.YProperty, translateAnimation);
            element.BeginAnimation(OpacityProperty, opacityAnimation);
        }

        /// <summary>
        /// Builds one track of the page refresh: a discrete start at time zero settling at the
        /// rest value over the page-refresh duration on the decelerating Fluent key spline
        /// (see <see cref="AnimatePageIn"/>). The clock holds
        /// its end value; the caller's Completed handler stamps the rest pose and releases it.
        /// </summary>
        /// <param name="from">The discrete start value.</param>
        /// <param name="to">The rest value reached when the transition settles.</param>
        /// <returns>The keyframe animation for the track.</returns>
        private static DoubleAnimationUsingKeyFrames CreatePageRefreshAnimation(double from, double to)
        {
            return new DoubleAnimationUsingKeyFrames
            {
                FillBehavior = FillBehavior.HoldEnd,
                KeyFrames =
                {
                    new DiscreteDoubleKeyFrame(from, KeyTime.FromTimeSpan(TimeSpan.Zero)),
                    new SplineDoubleKeyFrame(
                        to,
                        KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(PageRefreshMilliseconds)),
                        MotionHelper.FastOutSlowInKeySpline),
                },
            };
        }

        /// <summary>
        /// Records the user's intended title-bar icon visibility before layout rules are applied.
        /// </summary>
        /// <param name="show">Whether the icon should be visible when layout permits it.</param>
        /// <param name="icon">The icon to apply when visible.</param>
        public void SetUserShowIcon(bool show, ImageSource? icon)
        {
            _userShowIcon = show;
            _userIcon = icon;
            ApplyTitleBarContentVisibility();
        }

        internal NavigationViewPaneDisplayMode GetDemoNavigationPaneDisplayMode()
        {
            return _navigationState.PaneDisplayMode;
        }

        internal bool IsDemoNavigationPaneOpen()
        {
            return _navigationState.IsPaneOpen;
        }

        internal bool IsDemoNavigationAutomatic => _navigationState.UsesAutomaticPaneLayout;

        internal void UseAutomaticDemoNavigation()
        {
            _navigationState.UseAutomaticPaneLayout(ActualWidth > 0 ? ActualWidth : Width);
        }

        internal void SetDemoNavigationPaneDisplayMode(NavigationViewPaneDisplayMode mode)
        {
            _navigationState.SetPaneDisplayMode(mode);
            ApplyTitleBarContentVisibility();
        }

        /// <summary>
        /// Records the user's intended title-bar title visibility before layout rules are applied.
        /// </summary>
        /// <param name="show">Whether the title should be visible when layout permits it.</param>
        /// <param name="title">The title text to apply when visible.</param>
        public void SetUserShowTitle(bool show, string title)
        {
            _userShowTitle = show;
            _userTitle = title;
            ApplyTitleBarContentVisibility();
        }

        private void WatchTitleBarDependencies()
        {
            _extendsDpd = DependencyPropertyDescriptor.FromProperty(
                ExtendsContentIntoTitleBarProperty, typeof(FluenceWindow));
            _extendsDpd?.AddValueChanged(this, OnTitleBarDependencyChanged);

            if (DemoNav is not null)
            {
                _paneModeDpd = DependencyPropertyDescriptor.FromProperty(
                    NavigationView.PaneDisplayModeProperty, typeof(NavigationView));
                _paneModeDpd?.AddValueChanged(DemoNav, OnTitleBarDependencyChanged);

                _paneOpenDpd = DependencyPropertyDescriptor.FromProperty(
                    NavigationView.IsPaneOpenProperty, typeof(NavigationView));
                _paneOpenDpd?.AddValueChanged(DemoNav, OnTitleBarDependencyChanged);

                _backEnabledDpd = DependencyPropertyDescriptor.FromProperty(
                    NavigationView.IsBackEnabledProperty, typeof(NavigationView));
                _backEnabledDpd?.AddValueChanged(DemoNav, OnTitleBarDependencyChanged);

                _backVisibleDpd = DependencyPropertyDescriptor.FromProperty(
                    NavigationView.IsBackButtonVisibleProperty, typeof(NavigationView));
                _backVisibleDpd?.AddValueChanged(DemoNav, OnNavigationBackVisibilityChanged);

                _paneToggleVisibleDpd = DependencyPropertyDescriptor.FromProperty(
                    NavigationView.IsPaneToggleButtonVisibleProperty, typeof(NavigationView));
                _paneToggleVisibleDpd?.AddValueChanged(DemoNav, OnTitleBarDependencyChanged);
            }
        }

        private void OnTitleBarDependencyChanged(object? sender, EventArgs e)
        {
            _navigationState.CaptureNavigationStateFromControl(ExtendsContentIntoTitleBar);
            ApplyTitleBarContentVisibility();
        }

        private void OnNavigationBackVisibilityChanged(object? sender, EventArgs e)
        {
            _navigationState.CaptureBackVisibilityFromControl();
            ApplyTitleBarContentVisibility();
        }

        private void ApplyTitleBarContentVisibility()
        {
            bool extendedTitleBar = ExtendsContentIntoTitleBar;
            bool shellTitleBarPresent = ShellTitleBar is not null;

            ShowIcon = !shellTitleBarPresent && !extendedTitleBar && _userShowIcon;
            ShowTitle = !shellTitleBarPresent && !extendedTitleBar && _userShowTitle;
            Icon = _userIcon;
            if (_userShowTitle && !string.IsNullOrWhiteSpace(_userTitle))
            {
                Title = _userTitle;
            }

            _ = NavSearchBox?.Visibility = Visibility.Visible;

            if (ShellTitleBar is not null)
            {
                ShellTitleBar.Title = _userShowTitle ? (_userTitle ?? string.Empty) : string.Empty;
                if (_userShowIcon && _userIcon is not null)
                {
                    ShellTitleBar.Icon = GetTitleBarIconView();
                }
                else
                {
                    ShellTitleBar.ClearValue(Controls.TitleBar.IconProperty);
                }
            }

            _navigationState.ApplyChrome(extendedTitleBar, shellTitleBarPresent);
            ScheduleExtendedTitleOverlapCheck();
        }

        private void DemoNavigationState_Changed(object? sender, EventArgs e)
        {
            DemoNavigationPaneStateChanged?.Invoke(this, EventArgs.Empty);
        }

        private void TitleBarLayout_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            ScheduleExtendedTitleOverlapCheck();
        }

        private System.Windows.Controls.Image GetTitleBarIconView()
        {
            if (_titleBarIconView is null)
            {
                // The gallery title-bar icon fills the 20x20 chrome slot reserved by
                // the TitleBar template for PART_IconPresenter.
                _titleBarIconView = new System.Windows.Controls.Image
                {
                    Width = 20,
                    Height = 20,
                    VerticalAlignment = VerticalAlignment.Center,
                };
                RenderOptions.SetBitmapScalingMode(_titleBarIconView, BitmapScalingMode.HighQuality);
            }

            _titleBarIconView.Source = _userIcon;
            return _titleBarIconView;
        }

        private void ShellTitleBar_PaneToggleRequested(object sender, EventArgs e)
        {
            _navigationState.ToggleLeftPane();
            ApplyTitleBarContentVisibility();
        }

        private void ShellTitleBar_BackRequested(object sender, EventArgs e)
        {
            NavigateBack();
        }

        private void BrowseBack_CanExecute(object sender, CanExecuteRoutedEventArgs e)
        {
            e.CanExecute = _navigationBackStack.Count > 0;
            e.Handled = true;
        }

        private void BrowseBack_Executed(object sender, ExecutedRoutedEventArgs e)
        {
            NavigateBack();
            e.Handled = true;
        }

        private void NavigateBack()
        {
            if (DemoNav is null || _navigationBackStack.Count is 0)
            {
                UpdateBackNavigationState();
                return;
            }

            PageHistoryEntry previous = _navigationBackStack[^1];
            NavigationViewItem previousItem = previous.Item;
            string? previousSampleId = previous.SampleId;
            double? previousScrollOffset = previous.ScrollOffset;
            if (ReferenceEquals(previousItem, _currentNavigationItem))
            {
                _navigationBackStack.RemoveAt(_navigationBackStack.Count - 1);
                _currentSampleId = previousSampleId;
                _pendingSampleTarget = previousSampleId is not null
                    && _navigationItemByContainer.TryGetValue(previousItem, out DemoNavigationItem? samePage)
                        ? (samePage.Route, previousSampleId)
                        : null;
                UpdateBackNavigationState();
                SchedulePendingSampleFocus();
                if (previousSampleId is null && previousScrollOffset is double offset)
                {
                    object page = PageFrame.Content;
                    DispatcherCallbacks.Post(Dispatcher, () =>
                    {
                        if (ReferenceEquals(PageFrame.Content, page)
                            && ReferenceEquals(_currentNavigationItem, previousItem)
                            && _currentSampleId is null)
                        {
                            FindPageScrollViewer(page)?.ScrollToVerticalOffset(offset);
                        }
                    }, DispatcherPriority.Loaded);
                }
                return;
            }

            _pendingSampleTarget = previousSampleId is not null
                && _navigationItemByContainer.TryGetValue(previousItem, out DemoNavigationItem? previousMetadata)
                    ? (previousMetadata.Route, previousSampleId)
                    : null;
            _isNavigatingBack = true;
            try
            {
                NavigateToItem(previousItem);
            }
            finally
            {
                _isNavigatingBack = false;
            }
        }

        private void ScheduleExtendedTitleOverlapCheck()
        {
            DispatcherCallbacks.Post(Dispatcher, UpdateTitleBarLayout, DispatcherPriority.Loaded);
        }

        private void UpdateTitleBarLayout()
        {
            CenterTitleBarSearchInWindow();
            UpdateExtendedTitleOverlap();
        }

        private void CenterTitleBarSearchInWindow()
        {
            if (ShellTitleBar is null || NavSearchBox is null || ShellTitleBar.ActualWidth <= 0.0
                || !IsVisualAncestorOf(this, ShellTitleBar))
            {
                return;
            }

            Rect titleBarBounds = ShellTitleBar.TransformToAncestor(this).TransformBounds(
                new Rect(new Size(ShellTitleBar.ActualWidth, ShellTitleBar.ActualHeight)));
            double center = ActualWidth / 2.0;
            _navSearchCenterTransform.X = center - (titleBarBounds.Left + (titleBarBounds.Width / 2.0));

            // The caption buttons sit outside ShellTitleBar. Keep the field centered in the
            // window while allowing it to shrink before either end reaches the window chrome.
            double halfAvailable = Math.Min(center - titleBarBounds.Left, titleBarBounds.Right - center);
            double searchWidth = Math.Min(NavSearchBox.MaxWidth, Math.Max(0, (halfAvailable - 8.0) * 2.0));
            if (!NavSearchBox.Width.Equals(searchWidth))
            {
                NavSearchBox.Width = searchWidth;
            }
        }

        // Hide the title text when the centered search box would overlap it; runs after every
        // layout pass that could change the title-bar geometry.
        private void UpdateExtendedTitleOverlap()
        {
            if (_isUpdatingExtendedTitleOverlap)
            {
                return;
            }

            _isUpdatingExtendedTitleOverlap = true;
            try
            {
                if (!ExtendsContentIntoTitleBar || ShellTitleBar is null)
                {
                    return;
                }

                string desiredTitle = _userShowTitle ? (_userTitle ?? string.Empty) : string.Empty;
                if (string.IsNullOrWhiteSpace(desiredTitle))
                {
                    ShellTitleBar.Title = string.Empty;
                    return;
                }

                if (!string.Equals(ShellTitleBar.Title, desiredTitle, StringComparison.Ordinal))
                {
                    ShellTitleBar.Title = desiredTitle;
                    _ = ShellTitleBar.ApplyTemplate();
                    ShellTitleBar.UpdateLayout();
                    NavSearchBox?.UpdateLayout();
                }

                System.Windows.Controls.TextBlock? titleText = GetTitleBarTemplatePart<System.Windows.Controls.TextBlock>("PART_TitleText");
                if (titleText is null
                    || NavSearchBox is null
                    || titleText.Visibility is not Visibility.Visible
                    || NavSearchBox.Visibility is not Visibility.Visible
                    || !titleText.IsVisible
                    || !NavSearchBox.IsVisible)
                {
                    return;
                }

                if (!TryGetVisualX(titleText, this, out double titleLeft)
                    || !TryGetVisualX(NavSearchBox, this, out double searchLeft))
                {
                    return;
                }

                // If the app icon itself already overlaps the search box there is no room for the
                // title at all; clear it and bail early rather than attempting to constrain width.
                ContentPresenter? titleIcon = GetTitleBarTemplatePart<ContentPresenter>("PART_IconPresenter");
                if (titleIcon?.Visibility is Visibility.Visible
                    && titleIcon.IsVisible
                    && TryGetVisualX(titleIcon, this, out double titleIconLeft)
                    && titleIconLeft + titleIcon.ActualWidth > searchLeft - 12.0)
                {
                    titleText.ClearValue(MaxWidthProperty);
                    ShellTitleBar.Title = string.Empty;
                    return;
                }

                double availableTitleWidth = searchLeft - titleLeft - 12.0;
                if (availableTitleWidth < 48.0)
                {
                    titleText.ClearValue(MaxWidthProperty);
                    ShellTitleBar.Title = string.Empty;
                    return;
                }

                // Constrain the title width so it cannot bleed into the search box, then check
                // whether even the truncated text still collides (can happen with very long titles
                // and narrow windows).
                titleText.MaxWidth = availableTitleWidth;
                titleText.UpdateLayout();
                if (!TryGetVisualX(titleText, this, out titleLeft))
                {
                    return;
                }

                double titleRight = titleLeft + titleText.ActualWidth;
                if (titleRight > searchLeft - 11.0)
                {
                    ShellTitleBar.Title = string.Empty;
                }
            }
            finally
            {
                _isUpdatingExtendedTitleOverlap = false;
            }
        }

        // Returns the element's left-edge X position relative to the given ancestor; guards
        // TransformToAncestor with an ancestry check because the method throws if called on
        // an element that is not in the ancestor's visual subtree.
        private static bool TryGetVisualX(FrameworkElement element, Visual ancestor, out double x)
        {
            x = 0.0;
            if (!IsVisualAncestorOf(ancestor, element))
            {
                return false;
            }

            GeneralTransform transform = element.TransformToAncestor(ancestor);
            x = transform.Transform(new Point(0, 0)).X;
            return true;
        }

        // Walks the visual-parent chain rather than calling VisualTreeHelper.IsAncestorOf so that
        // non-Visual nodes (e.g. ContentPresenter inside a DataTemplate) do not break the walk.
        private static bool IsVisualAncestorOf(Visual ancestor, DependencyObject descendant)
        {
            DependencyObject? current = descendant;
            while (current is not null)
            {
                if (ReferenceEquals(current, ancestor))
                {
                    return true;
                }

                if (current is not Visual and not System.Windows.Media.Media3D.Visual3D)
                {
                    return false;
                }

                current = VisualTreeHelper.GetParent(current);
            }

            return false;
        }

        private static T? FindVisualChildByName<T>(DependencyObject? root, string name)
            where T : FrameworkElement
        {
            if (root is null)
            {
                return null;
            }

            if (root is T current && string.Equals(current.Name, name, StringComparison.Ordinal))
            {
                return current;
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

        private T? GetTitleBarTemplatePart<T>(string partName)
            where T : FrameworkElement
        {
            if (ShellTitleBar is null)
            {
                return null;
            }

            _ = ShellTitleBar.ApplyTemplate();
            return ShellTitleBar.Template?.FindName(partName, ShellTitleBar) as T;
        }

    }
}
