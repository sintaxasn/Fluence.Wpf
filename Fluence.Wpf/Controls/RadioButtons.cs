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
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Fluence.Wpf.Automation;

namespace Fluence.Wpf.Controls
{
    /// <summary>
    /// Displays a selector with radio indicators and one selected option per group.
    /// </summary>
    /// <remarks>
    /// Authored radio options use this control's selection while they belong to it. Their
    /// <see cref="System.Windows.Controls.RadioButton.GroupName"/> becomes effective again after removal.
    /// </remarks>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0053", Justification = "Consumers can derive custom WPF controls from this control.")]
    public class RadioButtons : ListBox
    {
        private static readonly StringAnimationUsingKeyFrames IgnoreAuthoredGroupName = CreateGroupNameOverride();
        private readonly Dictionary<object, (System.Windows.Controls.RadioButton Radio, AnimationClock Clock)> _groupNameOverrides = [];
        private readonly Dictionary<ListBoxItem, WrappedOptionContentObserver> _wrappedOptionObservers = [];

        /// <summary>
        /// Identifies the <see cref="Header"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty HeaderProperty =
            DependencyProperty.Register(nameof(Header), typeof(object), typeof(RadioButtons));

        /// <summary>
        /// Identifies the <see cref="HeaderTemplate"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty HeaderTemplateProperty =
            DependencyProperty.Register(nameof(HeaderTemplate), typeof(DataTemplate), typeof(RadioButtons));

        /// <summary>
        /// Identifies the <see cref="Orientation"/> dependency property.
        /// </summary>
        public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(
            nameof(Orientation),
            typeof(Orientation),
            typeof(RadioButtons),
            new FrameworkPropertyMetadata(Orientation.Vertical),
            static value => value is Orientation.Vertical or Orientation.Horizontal);

        static RadioButtons()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(RadioButtons), new FrameworkPropertyMetadata(typeof(RadioButtons)));
            SelectionModeProperty.OverrideMetadata(
                typeof(RadioButtons),
                new FrameworkPropertyMetadata(SelectionMode.Single, propertyChangedCallback: null, static (_, _) => SelectionMode.Single));
            EventManager.RegisterClassHandler(typeof(RadioButtons), SelectionChangedEvent, new SelectionChangedEventHandler(OnGroupSelectionChanged));
            EventManager.RegisterClassHandler(typeof(RadioButtons), System.Windows.Controls.Primitives.ToggleButton.CheckedEvent, new RoutedEventHandler(OnAuthoredOptionToggled), handledEventsToo: true);
            EventManager.RegisterClassHandler(typeof(RadioButtons), System.Windows.Controls.Primitives.ToggleButton.UncheckedEvent, new RoutedEventHandler(OnAuthoredOptionToggled), handledEventsToo: true);
            EventManager.RegisterClassHandler(typeof(RadioButtons), System.Windows.Controls.Primitives.ToggleButton.IndeterminateEvent, new RoutedEventHandler(OnAuthoredOptionToggled), handledEventsToo: true);
            EventManager.RegisterClassHandler(typeof(RadioButtons), ButtonBase.ClickEvent, new RoutedEventHandler(OnOptionClicked), handledEventsToo: true);
        }

        /// <summary>
        /// Initializes an independent group of radio options.
        /// </summary>
        public RadioButtons()
        {
            ((INotifyCollectionChanged)Items).CollectionChanged += OnOptionsChanged;
        }

        /// <summary>
        /// Gets or sets the accessible and visible label for the group.
        /// </summary>
        public object? Header
        {
            get => GetValue(HeaderProperty);
            set => SetValue(HeaderProperty, value);
        }

        /// <summary>
        /// Gets or sets the template for the group label.
        /// </summary>
        public DataTemplate? HeaderTemplate
        {
            get => (DataTemplate?)GetValue(HeaderTemplateProperty);
            set => SetValue(HeaderTemplateProperty, value);
        }

        /// <summary>
        /// Gets or sets the primary layout direction for the options.
        /// </summary>
        public Orientation Orientation
        {
            get => (Orientation)GetValue(OrientationProperty);
            set => SetValue(OrientationProperty, value);
        }

        /// <inheritdoc />
        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new RadioButtonsAutomationPeer(this);
        }

        private static void OnGroupSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            RadioButtons group = (RadioButtons)sender;
            if (!ReferenceEquals(e.OriginalSource, group))
            {
                return;
            }

            foreach (object item in e.RemovedItems)
            {
                UpdateAuthoredOption(group, item);
            }

            foreach (object item in e.AddedItems)
            {
                UpdateAuthoredOption(group, item);
            }
        }

        private static void UpdateAuthoredOption(RadioButtons group, object item)
        {
            if (GetAuthoredOption(item) is System.Windows.Controls.RadioButton radio)
            {
                if (group.Items.Contains(item))
                {
                    group.IgnoreGroupName(item, radio);
                }

                radio.SetCurrentValue(System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty, ReferenceEquals(group.SelectedItem, item));
            }
        }

        private static void OnAuthoredOptionToggled(object sender, RoutedEventArgs e)
        {
            RadioButtons group = (RadioButtons)sender;
            if (e.OriginalSource is System.Windows.Controls.RadioButton radio
                && ContainerFromElement(itemsControl: null, radio) is ListBoxItem container
                && ReferenceEquals(ItemsControlFromItemContainer(container), group)
                && ReferenceEquals(GetAuthoredOption(group.ItemContainerGenerator.ItemFromContainer(container)), radio))
            {
                container.SetCurrentValue(IsSelectedProperty, radio.IsChecked is true);
            }
        }

        private static void OnOptionClicked(object sender, RoutedEventArgs e)
        {
            RadioButtons group = (RadioButtons)sender;
            if (e.OriginalSource is System.Windows.Controls.RadioButton radio
                && ContainerFromElement(itemsControl: null, radio) is ListBoxItem container
                && ReferenceEquals(ItemsControlFromItemContainer(container), group)
                && (radio is RadioButtonsOption
                    || ReferenceEquals(GetAuthoredOption(group.ItemContainerGenerator.ItemFromContainer(container)), radio)))
            {
                _ = container.Focus();
            }
        }

        private void OnOptionsChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.Action is NotifyCollectionChangedAction.Reset)
            {
                foreach (object item in _groupNameOverrides.Keys.Concat(_wrappedOptionObservers.Keys).Distinct().ToArray())
                {
                    if (!Items.Contains(item))
                    {
                        ForgetAuthoredOption(item);
                    }
                }
            }
            else if ((e.Action is NotifyCollectionChangedAction.Remove or NotifyCollectionChangedAction.Replace) && e.OldItems is not null)
            {
                foreach (object item in e.OldItems)
                {
                    ForgetAuthoredOption(item);
                }
            }

            IList? candidates = e.Action is NotifyCollectionChangedAction.Reset ? Items : e.NewItems;
            if (candidates is null)
            {
                return;
            }

            foreach (object item in candidates)
            {
                if (item is ListBoxItem wrapper)
                {
                    if (!_wrappedOptionObservers.ContainsKey(wrapper))
                    {
                        WrappedOptionContentObserver observer = new(this, wrapper);
                        _wrappedOptionObservers.Add(wrapper, observer);
                        observer.Start();
                    }
                }
                else if (item is System.Windows.Controls.RadioButton radio)
                {
                    SynchronizeAuthoredContent(item, radio);
                }
            }
        }

        private void ForgetAuthoredOption(object item)
        {
            if (item is ListBoxItem wrapper && _wrappedOptionObservers.TryGetValue(wrapper, out WrappedOptionContentObserver? observer))
            {
                _ = _wrappedOptionObservers.Remove(wrapper);
                observer.Stop();
            }

            RestoreGroupName(item);
        }

        private void SynchronizeAuthoredContent(object item, System.Windows.Controls.RadioButton? radio)
        {
            if (radio is null)
            {
                RestoreGroupName(item);
                return;
            }

            IgnoreGroupName(item, radio);
            if (radio.IsChecked is true)
            {
                SetCurrentValue(SelectedItemProperty, item);
            }
            else if (ReferenceEquals(SelectedItem, item))
            {
                radio.SetCurrentValue(System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty, value: true);
            }
        }

        private void IgnoreGroupName(object item, System.Windows.Controls.RadioButton radio)
        {
            if (_groupNameOverrides.TryGetValue(item, out (System.Windows.Controls.RadioButton Radio, AnimationClock Clock) existing))
            {
                if (ReferenceEquals(existing.Radio, radio))
                {
                    return;
                }

                RestoreGroupName(item);
            }

            // WPF applies native grouping before it raises Checked. Hold an empty effective
            // name above the authored value so the selector owns group membership, even
            // when the underlying GroupName is a two-way binding or dynamic resource.
            AnimationClock clock = (AnimationClock)IgnoreAuthoredGroupName.CreateClock(hasControllableRoot: true);
            _groupNameOverrides.Add(item, (radio, clock));
            radio.ApplyAnimationClock(System.Windows.Controls.RadioButton.GroupNameProperty, clock, HandoffBehavior.Compose);
            clock.Controller.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
            clock.Controller.Pause();
        }

        private void RestoreGroupName(object item)
        {
            if (_groupNameOverrides.TryGetValue(item, out (System.Windows.Controls.RadioButton Radio, AnimationClock Clock) entry))
            {
                _ = _groupNameOverrides.Remove(item);
                // Stop contributing immediately, then remove only our clock at the next tick.
                entry.Clock.Controller.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.Duration);
                entry.Clock.Controller.Remove();

                if (ReferenceEquals(item, entry.Radio)
                    && VisualTreeHelper.GetParent(entry.Radio) is RadioButtonsOptionPresenter presenter
                    && (ReferenceEquals(presenter.Content, entry.Radio) || ReferenceEquals(presenter.Content, BindingOperations.DisconnectedSource))
                    && presenter.TemplatedParent is ListBoxItem container
                    && (ItemsControlFromItemContainer(container) is not ItemsControl currentOwner || ReferenceEquals(currentOwner, this)))
                {
                    // WPF can keep UIElement content in a disconnected generated container.
                    // Release the visual so a removed, authored radio can be added elsewhere.
                    presenter.SetCurrentValue(ContentPresenter.ContentProperty, value: null);
                }
            }
        }

        private static StringAnimationUsingKeyFrames CreateGroupNameOverride()
        {
            // The clock stays paused while the option belongs to the group. A finite
            // duration makes it possible to seek directly to the stopped state on removal.
            StringAnimationUsingKeyFrames animation = new()
            {
                Duration = TimeSpan.FromDays(1),
                FillBehavior = FillBehavior.Stop,
            };
            _ = animation.KeyFrames.Add(new DiscreteStringKeyFrame(string.Empty, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            animation.Freeze();
            return animation;
        }

        private static System.Windows.Controls.RadioButton? GetAuthoredOption(object? item)
        {
            return item as System.Windows.Controls.RadioButton ?? (item as ListBoxItem)?.Content as System.Windows.Controls.RadioButton;
        }

        // Content can change without an Items or selection change, including before the template is applied.
        private sealed class WrappedOptionContentObserver(RadioButtons group, ListBoxItem wrapper) : DependencyObject
        {
            private static readonly DependencyProperty ObservedContentProperty = DependencyProperty.Register(
                "ObservedContent", typeof(object), typeof(WrappedOptionContentObserver),
                new PropertyMetadata(defaultValue: null, static (observer, args) => ((WrappedOptionContentObserver)observer).OnContentChanged(args.NewValue)));

            internal void Start()
            {
                _ = BindingOperations.SetBinding(this, ObservedContentProperty, new Binding
                {
                    Mode = BindingMode.OneWay,
                    Path = new PropertyPath(ContentControl.ContentProperty),
                    Source = wrapper,
                });
            }

            internal void Stop()
            {
                BindingOperations.ClearBinding(this, ObservedContentProperty);
            }

            private void OnContentChanged(object? content)
            {
                if (group._wrappedOptionObservers.TryGetValue(wrapper, out WrappedOptionContentObserver? current) && ReferenceEquals(current, this))
                {
                    group.SynchronizeAuthoredContent(wrapper, content as System.Windows.Controls.RadioButton);
                }
            }
        }
    }
}
