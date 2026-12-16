// <copyright file="FileExtensionsTests.cs" company="ne1410s">
// Copyright (c) ne1410s. All rights reserved.
// </copyright>

namespace LeanScreen.Extensions.Tests;

using global::SkiaSharp;
using LeanScreen.Common;
using LeanScreen.Rendering;

/// <summary>
/// Tests for the <see cref="LeanScreen.Extensions.FileExtensions"/> class.
/// </summary>
public class FileExtensionsTests
{
    [Fact]
    public void GetMediaInfo_NullInfo_ThrowsExpected()
    {
        // Arrange
        var fi = (FileInfo)null!;

        // Act
        var act = () => fi.GetMediaInfo([]);

        // Assert
        _ = act.ShouldThrow<ArgumentNullException>();
    }

    [Theory]
    [InlineData("sample.flv")]
    [InlineData("c12a3419943d6ceb89c41ce7cd4fe1ff75b991cc3cb01a31a13b08693c5dc63d.e4e4742e63")]
    public void GetMediaInfo_WhenCalled_ReturnsExpected(string sourceName)
    {
        // Arrange
        var expected = new MediaInfo(TimeSpan.FromSeconds(13.346), new(640, 360), 400, 29.9697);
        var fi = new FileInfo(Path.Combine("Samples", sourceName));

        // Act
        var info = fi.GetMediaInfo([9, 0, 2, 1, 0]);

        // Assert
        info.ShouldBeEquivalentTo(expected);
    }

    [Theory]
    [InlineData("5e84bf533440.fb62352ee50d77e90b9d4c59f92263b576756148e1cee33b8ad338741b2af7b4.63e74026ac", 1650, 1980)]
    [InlineData("blue-pixel.png", 1, 1)]
    public async Task GetSize_WithImage_ReturnsExpected(string path, int expectedWidth, int expectedHeight)
    {
        // Arrange
        var fi = new FileInfo($"Samples/{path}");
        var expectedSize = new Size2D(expectedWidth, expectedHeight);

        // Act
        var actualSize = await fi.GetImageSize([9, 0, 2, 1, 0]);

        // Assert
        actualSize.ShouldBe(expectedSize);
    }

    [Fact]
    public async Task ResizeImage_NotImage_ThrowsException()
    {
        // Arrange
        var fakeVid = new FileInfo("hi.wmv");

        // Act
        var act = () => fakeVid.ResizeImage([]);

        // Assert
        (await act.ShouldThrowAsync<ArgumentException>())
            .Message.ShouldMatch("Media type must be: Image.*");
    }

    [Theory]
    [InlineData("blue-pixel.png", 300, 300)]
    [InlineData(
        "5e84bf533440.fb62352ee50d77e90b9d4c59f92263b576756148e1cee33b8ad338741b2af7b4.63e74026ac",
        250,
        300)]
    public async Task ResizeImage_IsImage_ProducesExpectedDimensions(string name, int expectedWidth, int expectedHeight)
    {
        // Arrange
        var imageSource = new FileInfo($"Samples/{name}");

        // Act
        await using var stream = await imageSource.ResizeImage([9, 0, 2, 1, 0]);
        var resultingPosition = stream.Position;
        using var image = SKBitmap.Decode(stream.ToArray())
            ?? throw new InvalidOperationException("The resized image could not be decoded.");

        // Assert
        resultingPosition.ShouldBe(0);
        image.Width.ShouldBe(expectedWidth);
        image.Height.ShouldBe(expectedHeight);
    }

    [Theory]
    [InlineData("sample.flv")]
    public void SnapHere_WhenCalled_ProducesExpectedImage(string sourceName)
    {
        // Arrange
        var source = new FileInfo(Path.Combine("Samples", sourceName));
        var fi = new FileInfo($"{source.DirectoryName}/{Guid.NewGuid()}{source.Extension}");
        _ = source.CopyTo(fi.FullName);

        // Act
        var path = fi.SnapHere([9, 0, 2, 1, 0], out var size);
        using var image = DecodeImage(new FileInfo(path));

        // Assert
        image.Width.ShouldBe(size.Width);
        image.Height.ShouldBe(size.Height);
    }

    [Theory]
    [InlineData("sample.flv", "sample.flv_snap_p055_h0024.jpg")]
    [InlineData(
        "c12a3419943d6ceb89c41ce7cd4fe1ff75b991cc3cb01a31a13b08693c5dc63d.e4e4742e63",
        null)]
    public void SnapHere_WhenCalled_ReturnsExpectedPath(string sourceName, string? expectedName)
    {
        // Arrange
        var fi = new FileInfo(Path.Combine("Samples", sourceName));

        // Act
        var actualName = new FileInfo(fi.SnapHere([9, 0, 2, 1, 0], out _, .55, 24)).Name;

        // Assert
        if (expectedName == null)
        {
            actualName.ShouldStartWith(fi.Name[..12] + ".");
            actualName.ShouldEndWith(".e4e4783272");
        }
        else
        {
            actualName.ShouldBe(expectedName);
        }
    }

    [Theory]
    [InlineData("sample.flv")]
    public void CollateHere_WhenCalled_ProducesExpectedImage(string sourceName)
    {
        // Arrange
        var source = new FileInfo(Path.Combine("Samples", sourceName));
        var fi = new FileInfo($"{source.DirectoryName}/{Guid.NewGuid()}{source.Extension}");
        _ = source.CopyTo(fi.FullName);

        // Act
        var path = fi.CollateHere([9, 0, 2, 1, 0], out var size);
        using var image = DecodeImage(new FileInfo(path));

        // Assert
        image.Width.ShouldBe((2 * 10) + (4 * size.Width) + (3 * 10));
        image.Height.ShouldBe(120 + (6 * size.Height) + (5 * 10) + 10);
    }

    [Theory]
    [InlineData("sample.flv", "sample.flv_collate_t006_c02_h0200.jpg")]
    [InlineData("1.mkv", "1.mkv_collate_t006_c02_h0200.jpg")]
    [InlineData(
        "c12a3419943d6ceb89c41ce7cd4fe1ff75b991cc3cb01a31a13b08693c5dc63d.e4e4742e63",
        null)]
    public void CollateHere_WhenCalled_ReturnsExpectedPath(string sourceName, string? expectedName)
    {
        // Arrange
        var fi = new FileInfo(Path.Combine("Samples", sourceName));

        // Act
        var actualName = new FileInfo(fi.CollateHere([9, 0, 2, 1, 0], out _, 6, 2, 200)).Name;

        // Assert
        if (expectedName == null)
        {
            actualName.ShouldStartWith(fi.Name[..12] + ".");
            actualName.ShouldEndWith(".e4e4783272");
        }
        else
        {
            actualName.ShouldBe(expectedName);
        }
    }

    private static SKBitmap DecodeImage(FileInfo file)
    {
        using var stream = file.OpenRead();
        return SKBitmap.Decode(stream)
            ?? throw new InvalidOperationException("The output image could not be decoded.");
    }
}