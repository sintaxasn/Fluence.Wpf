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
using System.Windows;
using Fluence.Wpf.Helpers;

namespace Fluence.Wpf.Demo.Helpers
{
    // Assigns the shared acrylic renderer to the brush property that paints a Gallery surface.
    internal sealed class GalleryAcrylicSurface
    {
        private static readonly DependencyProperty AttachmentProperty = DependencyProperty.RegisterAttached(
            "Attachment", typeof(GalleryAcrylicSurface), typeof(GalleryAcrylicSurface));
        private static readonly DependencyProperty RecipeProperty = DependencyProperty.RegisterAttached(
            "Recipe", typeof(AcrylicMaterialRecipe), typeof(GalleryAcrylicSurface),
            new PropertyMetadata(defaultValue: null, OnRecipeChanged));

        private GalleryAcrylicSurface(DependencyProperty brushProperty, FrameworkElement source,
            string recipeKey, AcrylicMaterialController controller)
        {
            BrushProperty = brushProperty;
            Source = source;
            RecipeKey = recipeKey;
            Controller = controller;
        }

        private DependencyProperty BrushProperty { get; }
        private FrameworkElement Source { get; }
        private string RecipeKey { get; }
        private AcrylicMaterialController Controller { get; }

        internal static AcrylicMaterialController? GetController(FrameworkElement owner)
        {
            return (owner.GetValue(AttachmentProperty) as GalleryAcrylicSurface)?.Controller;
        }

        internal static AcrylicMaterialRecipe? GetRecipe(FrameworkElement owner)
        {
            return owner.GetValue(RecipeProperty) as AcrylicMaterialRecipe;
        }

        internal static AcrylicMaterialController Set(FrameworkElement owner, DependencyProperty brushProperty,
            FrameworkElement source, string recipeKey)
        {
            if (owner.GetValue(AttachmentProperty) is GalleryAcrylicSurface current
                && !current.Controller.IsDisposed
                && current.BrushProperty == brushProperty
                && ReferenceEquals(current.Source, source)
                && string.Equals(current.RecipeKey, recipeKey, StringComparison.Ordinal))
            {
                return current.Controller;
            }

            Clear(owner);
            AcrylicMaterialController controller = new(owner, () => source,
                owner.TryFindResource(recipeKey) as AcrylicMaterialRecipe);
            owner.SetValue(AttachmentProperty, new GalleryAcrylicSurface(brushProperty, source, recipeKey, controller));
            owner.SetResourceReference(RecipeProperty, recipeKey);
            controller.AttachDirectProperty(brushProperty);
            owner.SetValue(brushProperty, controller.Output);
            return controller;
        }

        internal static void Clear(FrameworkElement owner)
        {
            if (owner.GetValue(AttachmentProperty) is not GalleryAcrylicSurface current)
            {
                return;
            }

            owner.ClearValue(AttachmentProperty);
            owner.ClearValue(RecipeProperty);
            current.Controller.Release();
            if (ReferenceEquals(owner.GetValue(current.BrushProperty), current.Controller.Output))
            {
                owner.ClearValue(current.BrushProperty);
            }
        }

        private static void OnRecipeChanged(DependencyObject owner, DependencyPropertyChangedEventArgs e)
        {
            GetController((FrameworkElement)owner)?.SetRecipe((AcrylicMaterialRecipe?)e.NewValue);
        }
    }
}
