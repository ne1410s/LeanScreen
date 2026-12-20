// <copyright file="BulkProcessorTests.cs" company="ne1410s">
// Copyright (c) ne1410s. All rights reserved.
// </copyright>

namespace LeanScreen.Tests.BulkProcess;

using LeanScreen.BulkProcess;
using LeanScreen.Common;
using LeanScreen.MediaRepo;
using LeanScreen.Services;
using LeanScreen.Tests.Samples;

/// <summary>
/// Tests for the <see cref="BulkProcessor"/> class.
/// </summary>
public class BulkProcessorTests
{
    [Fact]
    public async Task IngestAsync_WhenCalled_DeletesProcessed()
    {
        // Arrange
        var sut = GetSut(out _);
        var di = TestHelper.CopySamples();
        const string sourceImage = "blue-pixel.png";
        const string derivative = "3122188888*";

        // Act
        _ = await sut.IngestAsync([], di, false, false, false, false);

        // Assert
        di.GetFiles(sourceImage).Length.ShouldBe(0);
        di.GetFiles(derivative).Length.ShouldBe(0);
        di.Delete(true);
    }

    [Fact]
    public async Task IngestAsync_ExistingVid_AddsCaps()
    {
        // Arrange
        var sut = GetSut(out var mocks);
        var di = TestHelper.CopySamples();
        var expected = new BulkResponse(4) { Unmatched = 1, Processed = 3 };
        var progress = new Mock<IProgress<double>>();
        _ = mocks.MockRepo
            .Setup(m => m.FindAsync(It.IsAny<string>()))
            .ReturnsAsync(["101fe0480635e03536b17760cb8526f6b039f28f228140eea5ce4a3d7653a15c.47f14f5297"]);

        // Act
        var result = await sut.IngestAsync([], di, true, false, true, true, progress.Object);

        // Assert
        di.Delete(true);
        result.ShouldBe(expected);
        progress.Verify(m => m.Report(0));
        mocks.MockRepo.Verify(
            m => m.AddCaps(
                It.IsAny<Stream>(),
                "101fe0480635.5650a7421836ebd7b0d5a4de846724e8416cdd1c5368d20fdee612741ba5156e.65ffb9eb00",
                "101fe0480635e03536b17760cb8526f6b039f28f228140eea5ce4a3d7653a15c.47f14f5297"));
    }

    [Fact]
    public async Task IngestAsync_ExistingSecureMedia_SkipsAndDeletesSource()
    {
        // Arrange
        const string fileName = "9d64d558ad105ee6440ea26c1189a3d4dbff85933a34ac1123793e60508d4f2e.4c26c413c2";
        var sourceDir = new DirectoryInfo($"Samples_{Guid.NewGuid()}");
        sourceDir.Create();
        File.Copy(Path.Combine("Samples", "Subfolder", fileName), Path.Combine(sourceDir.FullName, fileName));
        var mocks = new BagOfMocks(new Mock<ISnapService>(), new Mock<IMediaRepo>());
        _ = mocks.MockRepo.Setup(m => m.FindAsync(fileName)).ReturnsAsync([fileName]);
        var sut = new BulkProcessor(mocks.MockSnapper.Object, mocks.MockRepo.Object);

        // Act
        var result = await sut.IngestAsync([], sourceDir, false, false, true, false);

        // Assert
        result.ShouldBe(new BulkResponse(1) { Skipped = 1 });
        new FileInfo(Path.Combine(sourceDir.FullName, fileName)).Exists.ShouldBeFalse();
        sourceDir.Delete(true);
    }

    [Fact]
    public async Task IngestAsync_NonMedia_PurgesUnmatchedFile()
    {
        // Arrange
        var sourceDir = new DirectoryInfo($"Samples_{Guid.NewGuid()}");
        sourceDir.Create();
        File.Copy(Path.Combine("Samples", "Subfolder", "info.txt"), Path.Combine(sourceDir.FullName, "info.txt"));
        var sut = GetSut(out _);

        // Act
        var result = await sut.IngestAsync([], sourceDir, false, false, true, false);

        // Assert
        result.ShouldBe(new BulkResponse(1) { Unmatched = 1 });
        new FileInfo(Path.Combine(sourceDir.FullName, "info.txt")).Exists.ShouldBeFalse();
        sourceDir.Delete(true);
    }

    [Fact]
    public async Task IngestAsync_PlainVideo_AddsMediaAndCapsUsingGeneratedSalt()
    {
        // Arrange
        var sourceDir = new DirectoryInfo($"Samples_{Guid.NewGuid()}");
        sourceDir.Create();
        var videoPath = Path.Combine(sourceDir.FullName, "video.mp4");
        await File.WriteAllTextAsync(videoPath, "video content", TestContext.Current.CancellationToken);
        var mocks = new BagOfMocks(new Mock<ISnapService>(), new Mock<IMediaRepo>());
        var itemId = string.Empty;
        var reports = new List<double>();
        var progress = new Mock<IProgress<double>>();
        _ = progress.Setup(m => m.Report(It.IsAny<double>())).Callback<double>(reports.Add);
        _ = mocks.MockRepo
            .Setup(m => m.FindAsync(It.IsAny<string>()))
            .Callback<string>(id => itemId = id)
            .ReturnsAsync([]);
        Size2D size;
        _ = mocks.MockSnapper
            .Setup(m => m.Collate(
                It.IsAny<Stream>(), It.IsAny<byte[]>(), It.IsAny<byte[]>(), out size, 24, 4, 300, false))
            .Returns(new MemoryStream());
        var sut = new BulkProcessor(mocks.MockSnapper.Object, mocks.MockRepo.Object);

        // Act
        var result = await sut.IngestAsync([9, 0, 2, 1, 0], sourceDir, false, false, false, true, progress.Object);

        // Assert
        result.ShouldBe(new BulkResponse(1) { Processed = 1 });
        reports.ShouldBe([0, 100, 100]);
        itemId.ShouldNotBeNullOrEmpty();
        mocks.MockRepo.Verify(m => m.AddMedia(It.IsAny<Stream>(), itemId));
        mocks.MockRepo.Verify(m => m.AddCaps(It.IsAny<Stream>(), It.IsAny<string>(), itemId));
        mocks.MockSnapper.Verify(m => m.Collate(
            It.IsAny<Stream>(),
            It.Is<byte[]>(salt => salt.Length > 0),
            It.IsAny<byte[]>(),
            out size,
            24,
            4,
            300,
            false));
        sourceDir.Delete(true);
    }

    [Fact]
    public async Task IngestAsync_ExistingPlainVideo_GeneratesCapsWithoutSecureSalt()
    {
        // Arrange
        var sourceDir = new DirectoryInfo($"Samples_{Guid.NewGuid()}");
        sourceDir.Create();
        var videoPath = Path.Combine(sourceDir.FullName, "video.mp4");
        await File.WriteAllTextAsync(videoPath, "video content", TestContext.Current.CancellationToken);
        var mocks = new BagOfMocks(new Mock<ISnapService>(), new Mock<IMediaRepo>());
        var itemId = string.Empty;
        _ = mocks.MockRepo
            .Setup(m => m.FindAsync(It.IsAny<string>()))
            .Callback<string>(id => itemId = id)
            .ReturnsAsync(() => [itemId]);
        Size2D size;
        _ = mocks.MockSnapper
            .Setup(m => m.Collate(
                It.IsAny<Stream>(), It.IsAny<byte[]>(), It.IsAny<byte[]>(), out size, 24, 4, 300, false))
            .Returns(new MemoryStream());
        var sut = new BulkProcessor(mocks.MockSnapper.Object, mocks.MockRepo.Object);

        // Act
        var result = await sut.IngestAsync([9, 0, 2, 1, 0], sourceDir, false, false, false, true);

        // Assert
        result.ShouldBe(new BulkResponse(1) { Processed = 1 });
        itemId.ShouldNotBeNullOrEmpty();
        mocks.MockRepo.Verify(m => m.AddMedia(It.IsAny<Stream>(), It.IsAny<string>()), Times.Never);
        mocks.MockSnapper.Verify(m => m.Collate(
            It.IsAny<Stream>(),
            It.Is<byte[]>(salt => salt.Length == 0),
            It.IsAny<byte[]>(),
            out size,
            24,
            4,
            300,
            false));
        sourceDir.Delete(true);
    }

    [Fact]
    public async Task EnsureCapped_AddsCapsForUncappedMedia()
    {
        // Arrange
        const string parentId1 = "c12a3419943d6ceb89c41ce7cd4fe1ff75b991cc3cb01a31a13b08693c5dc63d.e4e4742e63";
        const string parentId2 = "5e84bf533440c477c441fc829d173c0286ccf8c155b6a9aff325de4564f63c26.b97a77d7e2";
        var mocks = new BagOfMocks(new Mock<ISnapService>(), new Mock<IMediaRepo>());
        var capIds = new List<string>();
        _ = mocks.MockRepo.Setup(m => m.NextUncapped(2)).ReturnsAsync([parentId1, parentId2]);
        _ = mocks.MockRepo.Setup(m => m.OpenAsync(It.IsAny<string>())).ReturnsAsync(() => new MemoryStream());
        _ = mocks.MockRepo
            .Setup(m => m.AddCaps(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>()))
            .Callback<Stream, string, string>((_, capId, _) => capIds.Add(capId))
            .Returns(Task.CompletedTask);
        _ = mocks.MockSnapper
            .Setup(m => m.Collate(
                It.IsAny<Stream>(),
                It.IsAny<byte[]>(),
                It.IsAny<byte[]>(),
                out It.Ref<Size2D>.IsAny,
                24,
                4,
                300,
                false))
            .Returns(() => new MemoryStream());
        var reports = new List<double>();
        var progress = new Mock<IProgress<double>>();
        _ = progress.Setup(m => m.Report(It.IsAny<double>())).Callback<double>(reports.Add);
        var sut = new BulkProcessor(mocks.MockSnapper.Object, mocks.MockRepo.Object);

        // Act
        var actual = await sut.EnsureCapped([], 2, progress.Object);

        // Assert
        actual.ShouldBe(2);
        mocks.MockRepo.Verify(
            m => m.AddCaps(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>()),
            Times.Exactly(2));
        capIds.Count.ShouldBe(2);
        var expectedPrefix1 = parentId1[..12] + ".";
        var expectedPrefix2 = parentId2[..12] + ".";
        capIds.ShouldAllBe(id =>
            id.StartsWith(expectedPrefix1, StringComparison.Ordinal)
            || id.StartsWith(expectedPrefix2, StringComparison.Ordinal));
        reports.ShouldBe([0, 50, 100, 100]);
    }

    private static BulkProcessor GetSut(out BagOfMocks mocks)
    {
        Size2D size;
        mocks = new(new Mock<ISnapService>(), new Mock<IMediaRepo>());
        _ = mocks.MockSnapper
            .Setup(m => m.Collate(
                It.IsAny<Stream>(), It.IsAny<byte[]>(), It.IsAny<byte[]>(), out size, 24, 4, 300, It.IsAny<bool>()))
            .Returns(new MemoryStream());
        _ = mocks.MockRepo
            .Setup(m => m.FindAsync(It.IsAny<string>()))
            .ReturnsAsync([]);
        return new(
            mocks.MockSnapper.Object,
            mocks.MockRepo.Object);
    }

    private sealed record BagOfMocks(
        Mock<ISnapService> MockSnapper,
        Mock<IMediaRepo> MockRepo);
}
