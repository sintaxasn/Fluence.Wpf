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

using System.Windows;

namespace Fluence.Wpf.Controls
{
    /// <summary>
    /// Publishes an attached breakpoint state based on the size of a loaded element.
    /// </summary>
    /// <remarks>
    /// Minima are inclusive and maxima are exclusive. Dimensions are device-independent pixels.
    /// Bind another element to the result when changing styles to avoid resizing the observed element in response to itself.
    /// </remarks>
    public static class ControlSizeTrigger
    {
        private static readonly DependencyPropertyKey IsActivePropertyKey = DependencyProperty.RegisterAttachedReadOnly(
            "IsActive", typeof(bool), typeof(ControlSizeTrigger), new FrameworkPropertyMetadata(defaultValue: false));

        /// <summary>
        /// Identifies the read-only breakpoint state.
        /// </summary>
        public static readonly DependencyProperty IsActiveProperty = IsActivePropertyKey.DependencyProperty;

        /// <summary>
        /// Identifies the opt-in attached property.
        /// </summary>
        public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
            "IsEnabled", typeof(bool), typeof(ControlSizeTrigger), new FrameworkPropertyMetadata(defaultValue: false, OnIsEnabledChanged));

        /// <summary>
        /// Identifies the inclusive minimum width.
        /// </summary>
        public static readonly DependencyProperty MinWidthProperty = DependencyProperty.RegisterAttached(
            "MinWidth", typeof(double), typeof(ControlSizeTrigger), new FrameworkPropertyMetadata(0.0, OnThresholdChanged), ValidateMinimum);

        /// <summary>
        /// Identifies the exclusive maximum width.
        /// </summary>
        public static readonly DependencyProperty MaxWidthProperty = DependencyProperty.RegisterAttached(
            "MaxWidth", typeof(double), typeof(ControlSizeTrigger), new FrameworkPropertyMetadata(double.PositiveInfinity, OnThresholdChanged), ValidateMaximum);

        /// <summary>
        /// Identifies the inclusive minimum height.
        /// </summary>
        public static readonly DependencyProperty MinHeightProperty = DependencyProperty.RegisterAttached(
            "MinHeight", typeof(double), typeof(ControlSizeTrigger), new FrameworkPropertyMetadata(0.0, OnThresholdChanged), ValidateMinimum);

        /// <summary>
        /// Identifies the exclusive maximum height.
        /// </summary>
        public static readonly DependencyProperty MaxHeightProperty = DependencyProperty.RegisterAttached(
            "MaxHeight", typeof(double), typeof(ControlSizeTrigger), new FrameworkPropertyMetadata(double.PositiveInfinity, OnThresholdChanged), ValidateMaximum);

        /// <summary>
        /// Gets whether the observed element is loaded and its size matches every bound.
        /// </summary>
        /// <param name="element">The element whose layout size is being observed.</param>
        /// <returns>The active breakpoint state.</returns>
        public static bool GetIsActive(FrameworkElement element)
        {
            return (bool)element.GetValue(IsActiveProperty);
        }

        /// <summary>
        /// Gets whether the element reports its breakpoint state.
        /// </summary>
        /// <param name="element">The element being observed.</param>
        /// <returns>Whether the trigger is enabled.</returns>
        public static bool GetIsEnabled(FrameworkElement element)
        {
            return (bool)element.GetValue(IsEnabledProperty);
        }

        /// <summary>
        /// Enables or disables breakpoint observation on the element.
        /// </summary>
        /// <param name="element">The element to observe.</param>
        /// <param name="value">Whether to enable the trigger.</param>
        public static void SetIsEnabled(FrameworkElement element, bool value)
        {
            element.SetValue(IsEnabledProperty, value);
        }

        /// <summary>
        /// Gets the inclusive minimum width.
        /// </summary>
        /// <param name="element">The element being observed.</param>
        /// <returns>The minimum width in device-independent pixels.</returns>
        public static double GetMinWidth(FrameworkElement element)
        {
            return (double)element.GetValue(MinWidthProperty);
        }

        /// <summary>
        /// Sets the inclusive minimum width.
        /// </summary>
        /// <param name="element">The element to observe.</param>
        /// <param name="value">The minimum width in device-independent pixels.</param>
        public static void SetMinWidth(FrameworkElement element, double value)
        {
            element.SetValue(MinWidthProperty, value);
        }

        /// <summary>
        /// Gets the exclusive maximum width.
        /// </summary>
        /// <param name="element">The element being observed.</param>
        /// <returns>The maximum width in device-independent pixels.</returns>
        public static double GetMaxWidth(FrameworkElement element)
        {
            return (double)element.GetValue(MaxWidthProperty);
        }

        /// <summary>
        /// Sets the exclusive maximum width. Positive infinity leaves the upper bound open.
        /// </summary>
        /// <param name="element">The element to observe.</param>
        /// <param name="value">The maximum width in device-independent pixels.</param>
        public static void SetMaxWidth(FrameworkElement element, double value)
        {
            element.SetValue(MaxWidthProperty, value);
        }

        /// <summary>
        /// Gets the inclusive minimum height.
        /// </summary>
        /// <param name="element">The element being observed.</param>
        /// <returns>The minimum height in device-independent pixels.</returns>
        public static double GetMinHeight(FrameworkElement element)
        {
            return (double)element.GetValue(MinHeightProperty);
        }

        /// <summary>
        /// Sets the inclusive minimum height.
        /// </summary>
        /// <param name="element">The element to observe.</param>
        /// <param name="value">The minimum height in device-independent pixels.</param>
        public static void SetMinHeight(FrameworkElement element, double value)
        {
            element.SetValue(MinHeightProperty, value);
        }

        /// <summary>
        /// Gets the exclusive maximum height.
        /// </summary>
        /// <param name="element">The element being observed.</param>
        /// <returns>The maximum height in device-independent pixels.</returns>
        public static double GetMaxHeight(FrameworkElement element)
        {
            return (double)element.GetValue(MaxHeightProperty);
        }

        /// <summary>
        /// Sets the exclusive maximum height. Positive infinity leaves the upper bound open.
        /// </summary>
        /// <param name="element">The element to observe.</param>
        /// <param name="value">The maximum height in device-independent pixels.</param>
        public static void SetMaxHeight(FrameworkElement element, double value)
        {
            element.SetValue(MaxHeightProperty, value);
        }

        private static bool ValidateMinimum(object value)
        {
            return (double)value >= 0.0 && !double.IsInfinity((double)value);
        }

        private static bool ValidateMaximum(object value)
        {
            return (double)value >= 0.0;
        }

        private static void OnIsEnabledChanged(DependencyObject owner, DependencyPropertyChangedEventArgs e)
        {
            if (owner is not FrameworkElement element)
            {
                return;
            }

            if (e.NewValue is true)
            {
                element.Loaded += OnLoaded;
                element.Unloaded += OnUnloaded;
                if (element.IsLoaded)
                {
                    StartObserving(element);
                }
            }
            else
            {
                element.Loaded -= OnLoaded;
                element.Unloaded -= OnUnloaded;
                StopObserving(element);
            }
        }

        private static void OnThresholdChanged(DependencyObject owner, DependencyPropertyChangedEventArgs e)
        {
            if (owner is FrameworkElement { IsLoaded: true } element && GetIsEnabled(element))
            {
                UpdateState(element);
            }
        }

        private static void OnLoaded(object sender, RoutedEventArgs e)
        {
            StartObserving((FrameworkElement)sender);
        }

        private static void OnUnloaded(object sender, RoutedEventArgs e)
        {
            StopObserving((FrameworkElement)sender);
        }

        private static void StartObserving(FrameworkElement element)
        {
            element.SizeChanged -= OnSizeChanged;
            element.SizeChanged += OnSizeChanged;
            UpdateState(element);
        }

        private static void StopObserving(FrameworkElement element)
        {
            element.SizeChanged -= OnSizeChanged;
            SetIsActive(element, active: false);
        }

        private static void OnSizeChanged(object sender, SizeChangedEventArgs e)
        {
            UpdateState((FrameworkElement)sender);
        }

        private static void UpdateState(FrameworkElement element)
        {
            SetIsActive(element, element.ActualWidth >= GetMinWidth(element) && element.ActualWidth < GetMaxWidth(element)
                && element.ActualHeight >= GetMinHeight(element) && element.ActualHeight < GetMaxHeight(element));
        }

        private static void SetIsActive(FrameworkElement element, bool active)
        {
            if (GetIsActive(element) != active)
            {
                element.SetValue(IsActivePropertyKey, active);
            }
        }
    }
}
