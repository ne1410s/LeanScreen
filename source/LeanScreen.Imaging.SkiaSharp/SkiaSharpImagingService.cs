// <copyright file="SkiaSharpImagingService.cs" company="ne1410s">
// Copyright (c) ne1410s. All rights reserved.
// </copyright>

namespace LeanScreen.Imaging.SkiaSharp;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using global::SkiaSharp;
using LeanScreen.Common;
using LeanScreen.Imaging;
using LeanScreen.Rendering;

/// <inheritdoc cref="IImagingService"/>
public class SkiaSharpImagingService : IImagingService
{
    private const int CollationBorderSize = 1;
    private const int JpegQuality = 75;

    /// <inheritdoc/>
    public async Task<Size2D> GetSize(Stream stream)
    {
        stream = stream ?? throw new ArgumentNullException(nameof(stream));
        using var encoded = await ReadImageData(stream);
        using var codec = SKCodec.Create(encoded);
        return new(codec.Info.Width, codec.Info.Height);
    }

    /// <inheritdoc/>
    public MemoryStream Encode(byte[] rgb24Bytes, Size2D size)
    {
        if (rgb24Bytes == null)
        {
            throw new ArgumentNullException(nameof(rgb24Bytes));
        }

        using var bitmap = DecodeRgb24(rgb24Bytes, size);
        var retVal = new MemoryStream();
        SaveBitmap(bitmap, SKEncodedImageFormat.Jpeg, retVal);
        retVal.Position = 0;
        return retVal;
    }

    /// <inheritdoc/>
    public async Task<MemoryStream> ResizeImage(Stream stream, Size2D targetSize)
    {
        stream = stream ?? throw new ArgumentNullException(nameof(stream));
        using var encoded = await ReadImageData(stream);
        using var codec = SKCodec.Create(encoded);
        using var bitmap = SKBitmap.Decode(encoded)
            ?? throw new InvalidDataException("The image data could not be decoded.");
        using var resized = bitmap.Resize(targetSize);

        var retVal = new MemoryStream();
        SaveBitmap(resized, codec.EncodedFormat, retVal);
        retVal.Position = 0;
        return retVal;
    }

    /// <inheritdoc/>
    public MemoryStream Collate(IEnumerable<RenderedFrame> frames, CollationOptions? opts = null)
    {
        opts ??= new CollationOptions();
        var frameList = frames?.ToList() ?? [];
        if (frameList.Count == 0)
        {
            throw new ArgumentException("No frames found.", nameof(frames));
        }

        var firstItemSize = frameList[0].Dimensions;
        var itemSize = opts.ItemSize == null ? firstItemSize : firstItemSize.ResizeTo(opts.ItemSize.Value);
        var map = opts.GetMap(itemSize, frameList.Count);
        using var canvasBitmap = new SKBitmap(new SKImageInfo(map.CanvasSize.Width, map.CanvasSize.Height));
        using var canvas = new SKCanvas(canvasBitmap);
        canvas.Clear(SKColors.White);

        // Stryker disable all
        using var borderPaint = new SKPaint
        {
            Color = SKColors.Black,
            Style = SKPaintStyle.Fill,
        };

        // Stryker restore all
        for (var index = 0; index < frameList.Count; index++)
        {
            var frame = frameList[index];
            using var item = DecodeRgb24(frame.Rgb24Bytes.Span, frame.Dimensions);
            using var resized = item.Resize(map.ItemSize);
            var coords = map.Coordinates[index];
            if (opts.UseItemBorder)
            {
                canvas.DrawRect(
                    SKRect.Create(
                        coords.X - CollationBorderSize,
                        coords.Y - CollationBorderSize,
                        map.ItemSize.Width + (CollationBorderSize * 2),
                        map.ItemSize.Height + (CollationBorderSize * 2)),
                    borderPaint);
            }

            canvas.DrawBitmap(resized, coords.X, coords.Y, SKSamplingOptions.Default);
        }

        var retVal = new MemoryStream();
        SaveBitmap(canvasBitmap, SKEncodedImageFormat.Jpeg, retVal);
        retVal.Position = 0;
        return retVal;
    }

    private static SKBitmap DecodeRgb24(ReadOnlySpan<byte> rgb24Bytes, Size2D size)
    {
        if (size.Width <= 0 || size.Height <= 0)
        {
            throw new ArgumentException("Image dimensions must be positive.", nameof(size));
        }

        var expectedLength = checked(size.Width * size.Height * 3);
        if (rgb24Bytes.Length != expectedLength)
        {
            throw new ArgumentException("The RGB data must match the specified dimensions.", nameof(rgb24Bytes));
        }

        var bitmap = new SKBitmap(new SKImageInfo(size.Width, size.Height, SKColorType.Rgba8888, SKAlphaType.Opaque));
        var pixels = bitmap.GetPixelSpan();
        var sourceIndex = 0;
        for (var y = 0; y < size.Height; y++)
        {
            var destinationIndex = y * bitmap.RowBytes;
            for (var x = 0; x < size.Width; x++)
            {
                pixels[destinationIndex++] = rgb24Bytes[sourceIndex++];
                pixels[destinationIndex++] = rgb24Bytes[sourceIndex++];
                pixels[destinationIndex++] = rgb24Bytes[sourceIndex++];
                pixels[destinationIndex++] = byte.MaxValue;
            }
        }

        // Stryker disable all
        bitmap.NotifyPixelsChanged();

        // Stryker restore all
        return bitmap;
    }

    private static async Task<SKData> ReadImageData(Stream stream)
    {
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer);
        return SKData.CreateCopy(buffer.ToArray());
    }

    private static void SaveBitmap(SKBitmap bitmap, SKEncodedImageFormat format, Stream output)
    {
        if (format == SKEncodedImageFormat.Bmp)
        {
            SaveBitmapAsBmp(bitmap, output);
            return;
        }

        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(format, JpegQuality)
            ?? throw new NotSupportedException($"SkiaSharp cannot encode images as {format}.");
        data.SaveTo(output);
    }

    // Stryker disable all
    private static void SaveBitmapAsBmp(SKBitmap bitmap, Stream output)
    {
        var rowBytes = checked(bitmap.Width * 3);
        var padding = (4 - (rowBytes % 4)) % 4;
        var imageSize = checked((rowBytes + padding) * bitmap.Height);

        using var writer = new BinaryWriter(output, System.Text.Encoding.UTF8, leaveOpen: true);
        writer.Write((ushort)0x4D42);
        writer.Write(checked(54 + imageSize));
        writer.Write(0u);
        writer.Write(54u);
        writer.Write(40);
        writer.Write(bitmap.Width);
        writer.Write(bitmap.Height);
        writer.Write((ushort)1);
        writer.Write((ushort)24);
        writer.Write(0u);
        writer.Write(imageSize);
        writer.Write(0);
        writer.Write(0);
        writer.Write(0u);
        writer.Write(0u);

        for (var y = bitmap.Height - 1; y >= 0; y--)
        {
            for (var x = 0; x < bitmap.Width; x++)
            {
                var color = bitmap.GetPixel(x, y);
                writer.Write(color.Blue);
                writer.Write(color.Green);
                writer.Write(color.Red);
            }

            for (var count = 0; count < padding; count++)
            {
                writer.Write((byte)0);
            }
        }
    }

    // Stryker restore all
}
