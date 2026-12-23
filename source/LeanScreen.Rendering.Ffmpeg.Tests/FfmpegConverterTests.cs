// <copyright file="FfmpegConverterTests.cs" company="ne1410s">
// Copyright (c) ne1410s. All rights reserved.
// </copyright>

namespace LeanScreen.Rendering.Ffmpeg.Tests;

using System.Reflection;
using CryptoStream.Streams;
using LeanScreen.Common;
using LeanScreen.Rendering.Ffmpeg.Decoding;

/// <summary>
/// Tests for the <see cref="FfmpegConverter"/>.
/// </summary>
public class FfmpegConverterTests
{
    [Theory]
    [InlineData(0, 1)]
    [InlineData(-1, 1)]
    [InlineData(1, 0)]
    [InlineData(1, -1)]
    public void Ctor_BadSourceSize_ThrowsArgumentException(int width, int height)
    {
        // Arrange
        var sourceSize = new Size2D { Width = width, Height = height };
        var validDestSize = new Size2D { Width = 1, Height = 1 };

        // Act
        var act = () => new FfmpegConverter(sourceSize, default, validDestSize);

        // Assert
        act.ShouldThrow<ArgumentException>()
            .Message.ShouldBe("The size is invalid. (Parameter 'sourceSize')");
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-1, 1)]
    [InlineData(1, 0)]
    [InlineData(1, -1)]
    public void Ctor_BadDestinationSize_ThrowsArgumentException(int width, int height)
    {
        // Arrange
        var validSourceSize = new Size2D { Width = 1, Height = 1 };
        var destSize = new Size2D { Width = width, Height = height };

        // Act
        var act = () => new FfmpegConverter(validSourceSize, default, destSize);

        // Assert
        act.ShouldThrow<ArgumentException>()
            .Message.ShouldBe("The size is invalid. (Parameter 'destinationSize')");
    }

    [Fact]
    public void Dispose_WhenCalled_DoesNotError()
    {
        // Arrange
        var size = new Size2D(1, 1);
        var sut = new FfmpegConverter(size, default, size);

        // Act
        sut.Dispose();

        // Assert
        1.ShouldBe(1);
    }

    [Fact]
    public void Dispose_WhenCalled_CanNoLongerRender()
    {
        // Arrange
        var size = new Size2D { Width = 1, Height = 1 };
        var sut = new FfmpegConverter(size, default, size);
        var dispInfo = sut.GetType().GetField(
            "convertedFrameBufferPtr", BindingFlags.Instance | BindingFlags.NonPublic);

        // Act
        sut.Dispose();
        var result = (nint)dispInfo!.GetValue(sut)!;

        // Assert
        result.ShouldBe(nint.Zero);
    }

    [Fact]
    public unsafe void RenderRawFrame_WhenCalled_ReturnsRgbBytesAndPresentationTime()
    {
        // Arrange
        var file = new FileInfo(Path.Combine("Samples", "sample.mp4"));
        using var stream = file.OpenBlockRead();
        using var decoder = new StreamFfmpegDecoding(stream);
        var frame = decoder.Seek(TimeSpan.Zero);
        using var sut = new FfmpegConverter(decoder.Dimensions, decoder.PixelFormat, decoder.Dimensions);

        // Act
        var result = sut.RenderRawFrame(frame);

        // Assert
        result.Rgb24Bytes.Length.ShouldBe(decoder.Dimensions.Width * decoder.Dimensions.Height * 3);
        result.PresentationTime.ShouldBe(frame.best_effort_timestamp);
    }
}
