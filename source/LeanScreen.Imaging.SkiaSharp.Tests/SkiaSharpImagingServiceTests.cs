// <copyright file="SkiaSharpImagingServiceTests.cs" company="ne1410s">
// Copyright (c) ne1410s. All rights reserved.
// </copyright>

namespace LeanScreen.Imaging.SkiaSharp.Tests;

using global::SkiaSharp;
using LeanScreen.Common;
using LeanScreen.Rendering;

/// <summary>
/// Tests for the <see cref="SkiaSharpImagingService"/>.
/// </summary>
public class SkiaSharpImagingServiceTests
{
    [Fact]
    public void Encode_WithValidData_ProducesJpegWithExpectedDimensions()
    {
        // Arrange
        var sut = new SkiaSharpImagingService();
        var rgb24 = new byte[]
        {
            117, 114, 113, 125, 120, 119, 140, 142, 141, 173, 160, 165, 144, 128,
            131, 112, 113, 121, 189, 180, 181, 132, 126, 125, 121, 123, 126,
        };

        // Act
        using var result = sut.Encode(rgb24, new Size2D { Width = 3, Height = 3 });
        var encoded = result.ToArray();

        // Assert
        encoded.Take(2).ShouldBe(new byte[] { 255, 216 });
        using var image = SKBitmap.Decode(encoded)
            ?? throw new InvalidOperationException("The encoded JPEG could not be decoded.");
        image.Width.ShouldBe(3);
        image.Height.ShouldBe(3);
        var firstPixel = image.GetPixel(0, 0);
        firstPixel.Red.ShouldBeInRange((byte)105, (byte)130);
        firstPixel.Green.ShouldBeInRange((byte)102, (byte)127);
        firstPixel.Blue.ShouldBeInRange((byte)101, (byte)126);
    }

    [Fact]
    public async Task GetSize_WithValidData_ReturnsDimensions()
    {
        // Arrange
        var sut = new SkiaSharpImagingService();
        using var stream = CreateBmpStream();

        // Act
        var size = await sut.GetSize(stream);

        // Assert
        size.Width.ShouldBe(1);
        size.Height.ShouldBe(1);
        stream.CanRead.ShouldBeTrue();
    }

    [Fact]
    public async Task ResizeImage_WithBmpData_PreservesFormatAndDimensions()
    {
        // Arrange
        var sut = new SkiaSharpImagingService();
        using var stream = CreateBmpStream();

        // Act
        using var result = await sut.ResizeImage(stream, new Size2D { Width = 2 });
        var bytes = result.ToArray();

        // Assert
        bytes.Take(2).ShouldBe(new byte[] { 66, 77 });
        using var image = SKBitmap.Decode(bytes)
            ?? throw new InvalidOperationException("The resized BMP could not be decoded.");
        image.Width.ShouldBe(2);
        image.Height.ShouldBe(2);
    }

    [Fact]
    public void Collate_WithEmptyFrames_ThrowsException()
    {
        // Arrange
        var sut = new SkiaSharpImagingService();

        // Act
        var act = () => sut.Collate([]);

        // Assert
        act.ShouldThrow<ArgumentException>().ShouldSatisfyAllConditions(
            ex => ex.Message.ShouldMatch("No frames found.*"),
            ex => ex.ParamName.ShouldBe("frames"));
    }

    [Fact]
    public void Collate_WithNullFrame_ThrowsException()
    {
        // Arrange
        var sut = new SkiaSharpImagingService();

        // Act
        var act = () => sut.Collate(null!);

        // Assert
        act.ShouldThrow<ArgumentException>().ShouldSatisfyAllConditions(
            ex => ex.Message.ShouldMatch("No frames found.*"),
            ex => ex.ParamName.ShouldBe("frames"));
    }

    [Fact]
    public void Collate_WithMultipleRows_ProducesExpectedDimensions()
    {
        // Arrange
        var frame = CreateFrame();
        var frameBytes = frame.Rgb24Bytes.ToArray();
        var bigFrame = new RenderedFrame
        {
            Rgb24Bytes = Enumerable.Repeat(frameBytes, 3).SelectMany(bytes => bytes).ToArray(),
            Dimensions = new(9, 6),
        };
        var sut = new SkiaSharpImagingService();

        // Act
        using var result = sut.Collate(Enumerable.Repeat(frame, 9).Append(bigFrame));
        using var image = SKBitmap.Decode(result.ToArray())
            ?? throw new InvalidOperationException("The collage could not be decoded.");

        // Assert
        image.Width.ShouldBe(122);
        image.Height.ShouldBe(153);
    }

    [Fact]
    public void Collate_WithCollateSize_ProducesExpectedDimensions()
    {
        // Arrange
        var frame = CreateFrame();
        var sut = new SkiaSharpImagingService();

        // Act
        using var result = sut.Collate([frame], new() { ItemSize = new(12, 0) });
        using var image = SKBitmap.Decode(result.ToArray())
            ?? throw new InvalidOperationException("The collage could not be decoded.");

        // Assert
        image.Width.ShouldBe(98);
        image.Height.ShouldBe(131);
    }

    [Fact]
    public void Collate_WithoutBorder_ProducesExpectedDimensions()
    {
        // Arrange
        var frame = CreateFrame();
        var sut = new SkiaSharpImagingService();

        // Act
        using var result = sut.Collate([frame], new() { UseItemBorder = false });
        using var image = SKBitmap.Decode(result.ToArray())
            ?? throw new InvalidOperationException("The collage could not be decoded.");

        // Assert
        image.Width.ShouldBe(122);
        image.Height.ShouldBe(131);
    }

    private static RenderedFrame CreateFrame()
    {
        var rgb24Bytes = new byte[]
        {
            255, 0, 0, 255, 0, 0, 255, 0, 0,
            232, 162, 0, 232, 162, 0, 232, 162, 0,
            76, 177, 34, 76, 177, 34, 76, 177, 34,
            0, 255, 0, 0, 255, 0, 0, 255, 0,
            0, 0, 255, 0, 0, 255, 0, 0, 255,
            36, 28, 237, 36, 28, 237, 36, 28, 237,
        };
        return new RenderedFrame { Rgb24Bytes = rgb24Bytes, Dimensions = new(18, 1) };
    }

    private static MemoryStream CreateBmpStream() => new(
    [
        66, 77, 58, 0, 0, 0, 0, 0, 0, 0, 54, 0, 0, 0, 40, 0, 0, 0, 1,
        0, 0, 0, 1, 0, 0, 0, 1, 0, 24, 0, 0, 0, 0, 0, 4, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 36, 28, 237, 0,
    ]);
}
