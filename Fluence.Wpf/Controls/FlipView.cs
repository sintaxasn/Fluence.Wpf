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
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media.Animation;
using Fluence.Wpf.Automation;
using Fluence.Wpf.Helpers;

namespace Fluence.Wpf.Controls
{
    /// <summary>
    /// Displays a single page from a selectable collection.
    /// </summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0053", Justification = "Consumers can derive custom WPF controls from this control.")]
    [TemplatePart(Name = PART_PreviousButton, Type = typeof(ButtonBase))]
    [TemplatePart(Name = PART_NextButton, Type = typeof(ButtonBase))]
    [TemplatePart(Name = PART_ContentPresenter, Type = typeof(ContentPresenter))]
    public class FlipView : System.Windows.Controls.ListBox
    {
        private const string PART_PreviousButton = "PART_PreviousButton";
        private const string PART_NextButton = "PART_NextButton";
        private const string PART_ContentPresenter = "PART_ContentPresenter";
        private static readonly DependencyPropertyKey CanGoPreviousPropertyKey =
            DependencyProperty.RegisterReadOnly(nameof(CanGoPrevious), typeof(bool), typeof(FlipView), new PropertyMetadata(defaultValue: false));
        private static readonly DependencyPropertyKey CanGoNextPropertyKey =
            DependencyProperty.RegisterReadOnly(nameof(CanGoNext), typeof(bool), typeof(FlipView), new PropertyMetadata(defaultValue: false));

        private ButtonBase? _previousButton;
        private ButtonBase? _nextButton;
        private int _lastSelectedIndex = -1;

        /// <summary>
        /// Identifies the read-only <see cref="CanGoPrevious"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty CanGoPreviousProperty = CanGoPreviousPropertyKey.DependencyProperty;

        /// <summary>
        /// Identifies the read-only <see cref="CanGoNext"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty CanGoNextProperty = CanGoNextPropertyKey.DependencyProperty;

        /// <summary>
        /// Identifies the <see cref="IsTransitionEnabled"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty IsTransitionEnabledProperty =
            DependencyProperty.Register(nameof(IsTransitionEnabled), typeof(bool), typeof(FlipView), new PropertyMetadata(defaultValue: false, OnTransitionEnabledChanged));

        static FlipView()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FlipView), new FrameworkPropertyMetadata(typeof(FlipView)));
            SelectionModeProperty.OverrideMetadata(
                typeof(FlipView),
                new FrameworkPropertyMetadata(SelectionMode.Single, propertyChangedCallback: null, static (_, _) => SelectionMode.Single));
        }

        /// <summary>
        /// Creates a flip view.
        /// </summary>
        public FlipView()
        {
            Unloaded += OnUnloaded;
        }

        /// <summary>
        /// Gets a value indicating whether another item precedes the selected item.
        /// </summary>
        public bool CanGoPrevious => (bool)GetValue(CanGoPreviousProperty);

        /// <summary>
        /// Gets a value indicating whether another item follows the selected item.
        /// </summary>
        public bool CanGoNext => (bool)GetValue(CanGoNextProperty);

        internal ContentPresenter? PagePresenter { get; private set; }

        /// <summary>
        /// Gets or sets whether pages may fade in when system motion is enabled.
        /// </summary>
        public bool IsTransitionEnabled
        {
            get => (bool)GetValue(IsTransitionEnabledProperty);
            set => SetValue(IsTransitionEnabledProperty, value);
        }

        /// <inheritdoc />
        public override void OnApplyTemplate()
        {
            StopTransition();
            _previousButton?.Click -= OnPreviousClick;
            _nextButton?.Click -= OnNextClick;

            base.OnApplyTemplate();
            _previousButton = GetTemplateChild(PART_PreviousButton) as ButtonBase;
            _nextButton = GetTemplateChild(PART_NextButton) as ButtonBase;
            PagePresenter = GetTemplateChild(PART_ContentPresenter) as ContentPresenter;
            _previousButton?.Click += OnPreviousClick;
            _nextButton?.Click += OnNextClick;
            (UIElementAutomationPeer.FromElement(this) as FlipViewAutomationPeer)?.QueueChildrenRefresh();
        }

        /// <inheritdoc />
        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new FlipViewAutomationPeer(this);
        }

        /// <inheritdoc />
        protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
        {
            int previousIndex = _lastSelectedIndex;
            base.OnItemsChanged(e);
            if (Items.Count > 0 && SelectedIndex < 0)
            {
                SetCurrentValue(SelectedIndexProperty, Math.Max(0, Math.Min(previousIndex, Items.Count - 1)));
            }

            UpdateNavigation();
        }

        /// <inheritdoc />
        protected override void OnSelectionChanged(SelectionChangedEventArgs e)
        {
            base.OnSelectionChanged(e);
            if (SelectedIndex >= 0)
            {
                _lastSelectedIndex = SelectedIndex;
            }

            UpdateNavigation();
            StopTransition();
            (UIElementAutomationPeer.FromElement(this) as FlipViewAutomationPeer)?.QueueChildrenRefresh();
            if (PagePresenter is not null && IsLoaded && IsTransitionEnabled && MotionHelper.IsMotionEnabled
                && e.AddedItems.Count > 0 && e.RemovedItems.Count > 0)
            {
                DoubleAnimation fade = new(0.0, 1.0, TimeSpan.FromMilliseconds(167)) { FillBehavior = FillBehavior.Stop };
                PagePresenter.BeginAnimation(OpacityProperty, fade, HandoffBehavior.SnapshotAndReplace);
            }
        }

        /// <inheritdoc />
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (!e.Handled && e.Key is Key.Left or Key.Right
                && (ReferenceEquals(e.OriginalSource, this)
                    || ReferenceEquals(e.OriginalSource, _previousButton)
                    || ReferenceEquals(e.OriginalSource, _nextButton)))
            {
                bool next = (e.Key is Key.Right) != (FlowDirection is FlowDirection.RightToLeft);
                e.Handled = Move(next);
                return;
            }

            base.OnKeyDown(e);
        }

        private static void OnTransitionEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (e.NewValue is false)
            {
                ((FlipView)d).StopTransition();
            }
        }

        private void UpdateNavigation()
        {
            SetValue(CanGoPreviousPropertyKey, SelectedIndex > 0);
            SetValue(CanGoNextPropertyKey, SelectedIndex < Items.Count - 1);
        }

        private bool Move(bool next)
        {
            if (next ? CanGoNext : CanGoPrevious)
            {
                SetCurrentValue(SelectedIndexProperty, SelectedIndex + (next ? 1 : -1));
                return true;
            }

            return false;
        }

        private void OnPreviousClick(object sender, RoutedEventArgs e)
        {
            _ = Move(next: false);
        }

        private void OnNextClick(object sender, RoutedEventArgs e)
        {
            _ = Move(next: true);
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            StopTransition();
        }

        private void StopTransition()
        {
            PagePresenter?.BeginAnimation(OpacityProperty, animation: null);
        }
    }
}
