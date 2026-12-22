// <copyright file="SkiaSharpUtils.cs" company="ne1410s">
// Copyright (c) ne1410s. All rights reserved.
// </copyright>

namespace LeanScreen.Imaging.SkiaSharp;

using System;
using global::SkiaSharp;
using LeanScreen.Common;

/// <summary>
/// SkiaSharp utilities.
/// </summary>
public static class SkiaSharpUtils
{
    /// <summary>
    /// Resizes the image to fit within the target dimensions while preserving its aspect ratio.
    /// </summary>
    /// <param name="bitmap">The image.</param>
    /// <param name="targetSize">The target dimensions.</param>
    /// <returns>The resized image.</returns>
    public static SKBitmap Resize(this SKBitmap bitmap, Size2D targetSize)
    {
        bitmap = bitmap ?? throw new ArgumentNullException(nameof(bitmap));
        var widthScale = targetSize.Width > 0 ? (double)targetSize.Width / bitmap.Width : double.PositiveInfinity;
        var heightScale = targetSize.Height > 0 ? (double)targetSize.Height / bitmap.Height : double.PositiveInfinity;
        var scale = Math.Min(widthScale, heightScale);

        // Stryker disable all
        if (double.IsInfinity(scale) || scale <= 0)
        {
            throw new ArgumentException("Target dimensions invalid.", nameof(targetSize));
        }

        var resizedWidth = Math.Max(1, (int)Math.Round(bitmap.Width * scale));
        var resizedHeight = Math.Max(1, (int)Math.Round(bitmap.Height * scale));

        // Stryker restore all
        // Stryker disable all
        return bitmap.Resize(
            new SKImageInfo(resizedWidth, resizedHeight),
            new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None))
            ?? throw new InvalidOperationException("SkiaSharp could not resize the image.");

        // Stryker restore all
    }
}
