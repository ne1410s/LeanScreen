// <copyright file="SnapServiceTests.cs" company="ne1410s">
// Copyright (c) ne1410s. All rights reserved.
// </copyright>

namespace LeanScreen.Tests.Snaps;

using LeanScreen.Imaging;
using LeanScreen.Rendering;
using LeanScreen.Snaps;

/// <summary>
/// Tests for the <see cref="SnapService"/> class.
/// </summary>
public class SnapServiceTests
{
    [Fact]
    public void GetInfo_ReturnsRendererMedia()
    {
        // Arrange
        var expected = new MediaInfo(TimeSpan.FromSeconds(10), new(640, 360), 100, 30);
        var mockRenderer = new Mock<IRenderingSession>();
        _ = mockRenderer.Setup(m => m.Media).Returns(expected);
        var mockFactory = new Mock<IRenderingSessionFactory>();
        _ = mockFactory
            .Setup(m => m.Create(It.IsAny<Stream>(), It.IsAny<byte[]>(), It.IsAny<byte[]>(), null))
            .Returns(mockRenderer.Object);
        var sut = new SnapService(mockFactory.Object, Mock.Of<IImagingService>());

        // Act
        var actual = sut.GetInfo(new MemoryStream(), [], []);

        // Assert
        actual.ShouldBe(expected);
        mockRenderer.Verify(m => m.Dispose());
    }

    [Fact]
    public void Snap_UsesRelativePositionAndEncodesFrame()
    {
        // Arrange
        var expectedSize = new Common.Size2D(640, 360);
        var expectedFrame = new RenderedFrame { Rgb24Bytes = new byte[] { 1, 2, 3 }, Dimensions = expectedSize };
        var expectedStream = new MemoryStream();
        var mockRenderer = new Mock<IRenderingSession>();
        _ = mockRenderer.Setup(m => m.Media).Returns(new MediaInfo(TimeSpan.FromSeconds(10), default, 0, 0));
        _ = mockRenderer.Setup(m => m.ThumbSize).Returns(expectedSize);
        _ = mockRenderer.Setup(m => m.RenderAt(TimeSpan.FromSeconds(4))).Returns(expectedFrame);
        var mockFactory = new Mock<IRenderingSessionFactory>();
        _ = mockFactory
            .Setup(m => m.Create(It.IsAny<Stream>(), It.IsAny<byte[]>(), It.IsAny<byte[]>(), 300))
            .Returns(mockRenderer.Object);
        var mockImager = new Mock<IImagingService>();
        _ = mockImager.Setup(m => m.Encode(expectedFrame.Rgb24Bytes.ToArray(), expectedSize)).Returns(expectedStream);
        var sut = new SnapService(mockFactory.Object, mockImager.Object);

        // Act
        var actual = sut.Snap(new MemoryStream(), [], [], out var actualSize);

        // Assert
        actual.ShouldBeSameAs(expectedStream);
        actualSize.ShouldBe(expectedSize);
        mockRenderer.Verify(m => m.Dispose());
    }

    [Fact]
    public void Collate_IsCompact_SendsExpectedConfig()
    {
        // Arrange
        var sut = GetSut(out var mockImager);
        var expectedOpts = new CollationOptions
        {
            Top = 0,
            Sides = 0,
            Bottom = 0,
            SpaceX = 0,
            SpaceY = 0,
            ItemSize = default(Common.Size2D),
            UseItemBorder = false,
        };

        // Act
        _ = sut.Collate(new MemoryStream(), [], [], out _, compact: true);

        // Assert
        mockImager.Verify(m => m.Collate(
            It.IsAny<IEnumerable<RenderedFrame>>(),
            It.Is<CollationOptions>(o => o == expectedOpts)));
    }

    private static SnapService GetSut(out Mock<IImagingService> mockImager)
    {
        var mockRenderer = new Mock<IRenderingSession>();
        _ = mockRenderer.Setup(m => m.Media).Returns(new MediaInfo(default, default, default, default));

        var mockRendererFactory = new Mock<IRenderingSessionFactory>();
        _ = mockRendererFactory
            .Setup(m => m.Create(It.IsAny<Stream>(), It.IsAny<byte[]>(), It.IsAny<byte[]>(), It.IsAny<int?>()))
            .Returns(mockRenderer.Object);

        mockImager = new Mock<IImagingService>();
        return new SnapService(mockRendererFactory.Object, mockImager.Object);
    }
}
