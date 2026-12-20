// <copyright file="SkiaSharpImagingServiceTests.cs" company="ne1410s">
// Copyright (c) ne1410s. All rights reserved.
// </copyright>

namespace LeanScreen.Imaging.SkiaSharp.Tests;

using global::SkiaSharp;
using LeanScreen.Common;
using LeanScreen.Imaging.SkiaSharp;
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

    [Fact]
    public void Encode_WithNullBytes_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = new SkiaSharpImagingService();

        // Act
        var act = () => sut.Encode(null!, new(1, 1));

        // Assert
        act.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("rgb24Bytes");
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(-1, 1)]
    public void Encode_WithNonPositiveDimensions_ThrowsArgumentException(int width, int height)
    {
        // Arrange
        var sut = new SkiaSharpImagingService();

        // Act
        var act = () => sut.Encode([1, 2, 3], new(width, height));

        // Assert
        var exception = act.ShouldThrow<ArgumentException>();
        exception.ParamName.ShouldBe("size");
        exception.Message.ShouldContain("Image dimensions must be positive.");
    }

    [Fact]
    public void Encode_WithOverflowingRgbLength_ThrowsOverflowException()
    {
        // Arrange
        var sut = new SkiaSharpImagingService();

        // Act
        var act = () => sut.Encode([], new(int.MaxValue, 2));

        // Assert
        act.ShouldThrow<OverflowException>();
    }

    [Fact]
    public void Encode_WithMismatchedRgbLength_ThrowsArgumentException()
    {
        // Arrange
        var sut = new SkiaSharpImagingService();

        // Act
        var act = () => sut.Encode([1, 2, 3], new(2, 1));

        // Assert
        var exception = act.ShouldThrow<ArgumentException>();
        exception.ParamName.ShouldBe("rgb24Bytes");
        exception.Message.ShouldContain("The RGB data must match the specified dimensions.");
    }

    [Fact]
    public async Task ResizeImage_WithNullStream_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = new SkiaSharpImagingService();

        // Act
        var act = () => sut.ResizeImage(null!, new(1, 1));

        // Assert
        (await act.ShouldThrowAsync<ArgumentNullException>()).ParamName.ShouldBe("stream");
    }

    [Fact]
    public void Collate_WithInvalidFrameDimensions_ThrowsArgumentException()
    {
        // Arrange
        var sut = new SkiaSharpImagingService();
        var frame = new RenderedFrame { Rgb24Bytes = new byte[] { 1, 2, 3 }, Dimensions = new(0, 1) };

        // Act
        var act = () => sut.Collate([frame]);

        // Assert
        act.ShouldThrow<ArgumentException>().ParamName.ShouldBe("size");
    }

    [Fact]
    public void Collate_WithBorder_DrawsBlackBorderAroundFrame()
    {
        // Arrange
        var sut = new SkiaSharpImagingService();
        var frame = new RenderedFrame
        {
            Rgb24Bytes = new byte[] { 0, 255, 0, 0, 255, 0, 0, 255, 0 },
            Dimensions = new(3, 1),
        };
        var options = new LeanScreen.Imaging.CollationOptions
        {
            Columns = 1,
            Top = 2,
            Bottom = 2,
            Sides = 2,
            SpaceX = 0,
            SpaceY = 0,
        };

        // Act
        using var result = sut.Collate([frame], options);
        using var image = SKBitmap.Decode(result.ToArray())
            ?? throw new InvalidOperationException("The collage could not be decoded.");

        // Assert
        image.GetPixel(1, 1).Red.ShouldBeLessThan((byte)100);
        image.GetPixel(1, 1).Green.ShouldBeLessThan((byte)100);
        image.GetPixel(1, 1).Blue.ShouldBeLessThan((byte)100);
        image.GetPixel(5, 1).Red.ShouldBeLessThan((byte)100);
        image.GetPixel(1, 3).Red.ShouldBeLessThan((byte)100);
        image.GetPixel(3, 2).Green.ShouldBeGreaterThan((byte)150);
    }

    [Fact]
    public async Task ResizeImage_BmpWithPaddedRows_WritesCorrectHeaderAndPixels()
    {
        // Arrange
        var sut = new SkiaSharpImagingService();
        using var source = CreateBmpStream();

        // Act
        using var result = await sut.ResizeImage(source, new(3, 0));
        var bytes = result.ToArray();
        using var image = SKBitmap.Decode(bytes)
            ?? throw new InvalidOperationException("The resized BMP could not be decoded.");

        // Assert
        bytes.Length.ShouldBe(90);
        BitConverter.ToInt32(bytes, 2).ShouldBe(90);
        BitConverter.ToInt32(bytes, 34).ShouldBe(36);
        image.Width.ShouldBe(3);
        image.Height.ShouldBe(3);
        var pixel = image.GetPixel(0, 0);
        pixel.Red.ShouldBe((byte)237);
        pixel.Green.ShouldBe((byte)28);
        pixel.Blue.ShouldBe((byte)36);
        bytes.Skip(63).Take(3).ShouldBe(new byte[] { 0, 0, 0 });
    }

    [Fact]
    public void Resize_WidthOnly_PreservesAspectRatio()
    {
        // Arrange
        using var bitmap = new SKBitmap(4, 2);

        // Act
        using var resized = bitmap.Resize(new(2, 0));

        // Assert
        resized.Width.ShouldBe(2);
        resized.Height.ShouldBe(1);
    }

    [Fact]
    public void Resize_HeightOnly_PreservesAspectRatio()
    {
        // Arrange
        using var bitmap = new SKBitmap(4, 2);

        // Act
        using var resized = bitmap.Resize(new(0, 1));

        // Assert
        resized.Width.ShouldBe(2);
        resized.Height.ShouldBe(1);
    }

    [Fact]
    public void Resize_WithNoPositiveTargetDimension_ThrowsArgumentException()
    {
        // Arrange
        using var bitmap = new SKBitmap(4, 2);

        // Act
        var act = () => bitmap.Resize(new(0, 0));

        // Assert
        var exception = act.ShouldThrow<ArgumentException>();
        exception.ParamName.ShouldBe("targetSize");
        exception.Message.ShouldContain("Target dimensions invalid.");
    }

    [Fact]
    public void Resize_WithNullBitmap_ThrowsArgumentNullException()
    {
        // Arrange
        var bitmap = (SKBitmap)null!;

        // Act
        var act = () => bitmap.Resize(new(2, 2));

        // Assert
        act.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("bitmap");
    }

    [Fact]
    public async Task GetSize_WithNullStream_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = new SkiaSharpImagingService();

        // Act
        var act = () => sut.GetSize(null!);

        // Assert
        (await act.ShouldThrowAsync<ArgumentNullException>()).ParamName.ShouldBe("stream");
    }

    [Fact]
    public async Task ResizeImage_WithGifData_ThrowsNotSupportedException()
    {
        // Arrange
        var sut = new SkiaSharpImagingService();
        await using var stream = new MemoryStream(Convert.FromBase64String(
            "R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7"));

        // Act
        var exception = await Assert.ThrowsAsync<NotSupportedException>(() =>
            sut.ResizeImage(stream, new(1, 1)));

        // Assert
        exception.Message.ShouldBe("SkiaSharp cannot encode images as Gif.");
    }

    [Fact]
    public async Task ResizeImage_WithInvalidData_ThrowsInvalidDataException()
    {
        // Arrange
        var sut = new SkiaSharpImagingService();
        using var stream = new MemoryStream(new byte[] { 1, 2, 3 });

        // Act
        var exception = await Assert.ThrowsAsync<InvalidDataException>(() =>
            sut.ResizeImage(stream, new(1, 1)));

        // Assert
        exception.Message.ShouldBe("The image data could not be decoded.");
    }

    [Fact]
    public void Encode_WithMultipleColors_PreservesRgbChannelOrder()
    {
        // Arrange
        var sut = new SkiaSharpImagingService();

        // Act
        using var result = sut.Encode(CreateFrame().Rgb24Bytes.ToArray(), new(18, 1));
        using var image = SKBitmap.Decode(result.ToArray())
            ?? throw new InvalidOperationException("The encoded JPEG could not be decoded.");

        // Assert
        AssertPixelNear(image.GetPixel(1, 0), 255, 0, 0);
        AssertPixelNear(image.GetPixel(4, 0), 232, 162, 0);
        AssertPixelNear(image.GetPixel(7, 0), 76, 177, 34);
        AssertPixelNear(image.GetPixel(10, 0), 0, 255, 0);
        AssertPixelNear(image.GetPixel(13, 0), 0, 0, 255);
        AssertPixelNear(image.GetPixel(16, 0), 36, 28, 237);
    }

    private static void AssertPixelNear(SKColor actual, byte red, byte green, byte blue)
    {
        actual.Red.ShouldBeInRange((byte)Math.Max(0, red - 35), (byte)Math.Min(255, red + 35));
        actual.Green.ShouldBeInRange((byte)Math.Max(0, green - 35), (byte)Math.Min(255, green + 35));
        actual.Blue.ShouldBeInRange((byte)Math.Max(0, blue - 35), (byte)Math.Min(255, blue + 35));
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
