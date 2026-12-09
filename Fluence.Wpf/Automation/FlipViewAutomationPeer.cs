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
using System.Globalization;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using Fluence.Wpf.Controls;

namespace Fluence.Wpf.Automation
{
    internal sealed class FlipViewAutomationPeer(FlipView owner) : FrameworkElementAutomationPeer(owner), ISelectionProvider
    {
        private bool _childrenRefreshQueued;
        private FlipViewPageAutomationPeer? _pagePeer;

        bool ISelectionProvider.CanSelectMultiple => false;

        bool ISelectionProvider.IsSelectionRequired => false;

        IRawElementProviderSimple[] ISelectionProvider.GetSelection()
        {
            FlipViewPageAutomationPeer? currentPage = FindSelectedPage();
            IRawElementProviderSimple? provider = currentPage is null ? null : ProviderFromPeer(currentPage);
            return provider is null ? [] : [provider];
        }

        public override object GetPattern(PatternInterface patternInterface)
        {
            return patternInterface is PatternInterface.Selection ? this : base.GetPattern(patternInterface);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "MA0134", Justification = "This WPF notification schedules UI work and has no asynchronous caller to await its operation.")]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "VSTHRD001", Justification = "UI callbacks must run on the owning WPF dispatcher at the specified priority.")]
        internal void QueueChildrenRefresh()
        {
            if (_childrenRefreshQueued || Dispatcher.HasShutdownStarted)
            {
                return;
            }

            // Rebuild the automation children after the content presenter realizes the new page.
            _childrenRefreshQueued = true;
            _ = Dispatcher.InvokeAsync(RefreshChildren, DispatcherPriority.Loaded, CancellationToken.None);
        }

        private void RefreshChildren()
        {
            _childrenRefreshQueued = false;
            ResetChildrenCache();
            RaiseAutomationEvent(AutomationEvents.SelectionPatternOnInvalidated);
        }

        protected override string GetClassNameCore()
        {
            return nameof(FlipView);
        }

        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.List;
        }

        protected override List<AutomationPeer> GetChildrenCore()
        {
            List<AutomationPeer> peers = [];
            CollectPeers(owner, peers, FindSelectedPage());
            return peers;
        }

        private FlipViewPageAutomationPeer? FindSelectedPage()
        {
            ContentPresenter? presenter = owner.PagePresenter;
            if (presenter is null || presenter.Visibility is not Visibility.Visible
                || owner.SelectedIndex < 0 || !ReferenceEquals(presenter.Content, owner.SelectedItem))
            {
                _pagePeer = null;
                return null;
            }

            if (_pagePeer is null || !ReferenceEquals(_pagePeer.Owner, presenter) || !ReferenceEquals(_pagePeer.Item, owner.SelectedItem))
            {
                _pagePeer = new FlipViewPageAutomationPeer(presenter, owner.SelectedItem, this);
            }

            return _pagePeer;
        }

        private static void CollectPeers(DependencyObject visual, List<AutomationPeer> peers, FlipViewPageAutomationPeer? pagePeer)
        {
            for (int index = 0; index < VisualTreeHelper.GetChildrenCount(visual); index++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(visual, index);
                if (child is UIElement element)
                {
                    if (element.Visibility is not Visibility.Visible)
                    {
                        continue;
                    }

                    if (pagePeer is not null && ReferenceEquals(element, pagePeer.Owner))
                    {
                        peers.Add(pagePeer);
                        continue;
                    }

                    if (CreateVisualPeer(element) is AutomationPeer peer)
                    {
                        peers.Add(peer);
                        continue;
                    }
                }

                CollectPeers(child, peers, pagePeer);
            }
        }

        private static AutomationPeer? CreateVisualPeer(UIElement element)
        {
            // WPF returns null for decorative visuals even though the reference method is nonnullable.
            return CreatePeerForElement(element);
        }

        private sealed class FlipViewPageAutomationPeer(ContentPresenter presenter, object? item, FlipViewAutomationPeer parent)
            : FrameworkElementAutomationPeer(presenter), ISelectionItemProvider
        {
            internal object? Item { get; } = item;

            bool ISelectionItemProvider.IsSelected => ReferenceEquals(parent.FindSelectedPage(), this);

            IRawElementProviderSimple ISelectionItemProvider.SelectionContainer => ProviderFromPeer(parent);

            public override object GetPattern(PatternInterface patternInterface)
            {
                return patternInterface is PatternInterface.SelectionItem ? this : base.GetPattern(patternInterface);
            }

            protected override string GetClassNameCore()
            {
                return "FlipViewItem";
            }

            protected override AutomationControlType GetAutomationControlTypeCore()
            {
                return AutomationControlType.ListItem;
            }

            protected override string GetNameCore()
            {
                string name = base.GetNameCore();
                return !string.IsNullOrWhiteSpace(name)
                    ? name
                    : Item is UIElement element
                        ? CreateVisualPeer(element)?.GetName() ?? string.Empty
                        : Convert.ToString(Item, CultureInfo.CurrentCulture) ?? string.Empty;
            }

            void ISelectionItemProvider.AddToSelection()
            {
                EnsureCurrentPage();
            }

            void ISelectionItemProvider.RemoveFromSelection()
            {
                EnsureCurrentPage();
                parent.Owner.SetCurrentValue(Selector.SelectedIndexProperty, -1);
            }

            void ISelectionItemProvider.Select()
            {
                EnsureCurrentPage();
            }

            private void EnsureCurrentPage()
            {
                if (!ReferenceEquals(parent.FindSelectedPage(), this))
                {
                    throw new ElementNotAvailableException();
                }

                if (!IsEnabled())
                {
                    throw new ElementNotEnabledException();
                }
            }
        }
    }
}
