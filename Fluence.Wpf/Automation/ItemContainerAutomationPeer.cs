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
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Fluence.Wpf.Controls;

namespace Fluence.Wpf.Automation
{
    internal sealed class ItemContainerAutomationPeer(ItemContainer owner) : FrameworkElementAutomationPeer(owner), IInvokeProvider, ISelectionItemProvider
    {
        private ItemContainer Container => (ItemContainer)Owner;

        protected override string GetClassNameCore()
        {
            return nameof(ItemContainer);
        }

        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.ListItem;
        }

        public override object GetPattern(PatternInterface patternInterface)
        {
            return patternInterface is PatternInterface.Invoke || (patternInterface is PatternInterface.SelectionItem && SelectionOwnerPeer() is not null)
                ? this
                : base.GetPattern(patternInterface);
        }

        void IInvokeProvider.Invoke()
        {
            EnsureEnabled();
            Container.Invoke();
        }

        bool ISelectionItemProvider.IsSelected => Container.IsSelected;

        IRawElementProviderSimple? ISelectionItemProvider.SelectionContainer
        {
            get
            {
                AutomationPeer? peer = SelectionOwnerPeer();
                return peer is null ? null : ProviderFromPeer(peer);
            }
        }

        void ISelectionItemProvider.AddToSelection()
        {
            EnsureEnabled();
            if (SelectionOwnerPeer()?.GetPattern(PatternInterface.Selection) is not ISelectionProvider provider
                || (!provider.CanSelectMultiple && SelectionOwner() is { SelectedIndex: >= 0 } && !Container.IsSelected))
            {
                throw new InvalidOperationException("The item cannot be added to this selection.");
            }

            Container.SetCurrentValue(ItemContainer.IsSelectedProperty, value: true);
        }

        void ISelectionItemProvider.RemoveFromSelection()
        {
            EnsureEnabled();
            if (SelectionOwnerPeer() is null)
            {
                throw new InvalidOperationException("The item has no selection owner.");
            }

            Container.SetCurrentValue(ItemContainer.IsSelectedProperty, value: false);
        }

        void ISelectionItemProvider.Select()
        {
            EnsureEnabled();
            Selector? selector = SelectionOwner();
            int index = selector?.ItemContainerGenerator.IndexFromContainer(Container) ?? -1;
            if (selector is null || index < 0 || SelectionOwnerPeer() is null)
            {
                throw new InvalidOperationException("The item has no selection owner.");
            }

            selector.SetCurrentValue(Selector.SelectedIndexProperty, index);
        }

        private Selector? SelectionOwner()
        {
            return ItemsControl.ItemsControlFromItemContainer(Container) as Selector;
        }

        private AutomationPeer? SelectionOwnerPeer()
        {
            Selector? selector = SelectionOwner();
            AutomationPeer? peer = selector is null ? null : CreatePeerForElement(selector);
            return peer?.GetPattern(PatternInterface.Selection) is ISelectionProvider ? peer : null;
        }

        private void EnsureEnabled()
        {
            if (!Container.IsEnabled)
            {
                throw new ElementNotEnabledException();
            }
        }
    }
}
