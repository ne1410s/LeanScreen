// <copyright file="FileStoreTests.cs" company="ne1410s">
// Copyright (c) ne1410s. All rights reserved.
// </copyright>

namespace LeanScreen.MediaRepo.FileSystem.Tests;

using CryptoStream.IO;
using LeanScreen.MediaRepo.FileSystem;

/// <summary>
/// Tests for the <see cref="FileStore"/> class.
/// </summary>
public class FileStoreTests
{
    [Fact]
    public async Task AddMedia_SecureItem_CanBeOpenedAndDuplicateIsIgnored()
    {
        // Arrange
        var dir = CreateTempDirectory();
        var itemId = new string('0', 64) + ".4c26c413c2";
        var content = new byte[] { 1, 2, 3, 4 };
        var sut = new FileStore(dir.FullName);

        try
        {
            // Act
            using var source = new MemoryStream(content);
            await sut.AddMedia(source, itemId);
            using var duplicate = new MemoryStream([9, 8, 7]);
            await sut.AddMedia(duplicate, itemId);

            // Assert
            (await sut.FindAsync(itemId)).ShouldBe([itemId]);
            using var opened = await sut.OpenAsync(itemId);
            using var actual = new MemoryStream();
            await opened.CopyToAsync(actual, TestContext.Current.CancellationToken);
            actual.ToArray().ShouldBe(content);
        }
        finally
        {
            dir.Delete(true);
        }
    }

    [Fact]
    public async Task AddMedia_NotSecure_ThrowsException()
    {
        // Arrange
        var sut = new FileStore("dir");

        // Act
        var act = () => sut.AddMedia(new MemoryStream(), "123");

        // Assert
        (await act.ShouldThrowAsync<InvalidOperationException>())
            .Message.ShouldBe("Source is not secure.");
    }

    [Fact]
    public async Task AddCaps_SourceMatch_StoresItem()
    {
        // Arrange
        var dir = CreateTempDirectory();
        var itemId = "123456789012" + new string('a', 52) + ".4c26c413c2";
        var content = new byte[] { 5, 6, 7 };
        var sut = new FileStore(dir.FullName);

        try
        {
            // Act
            using var source = new MemoryStream(content);
            await sut.AddCaps(source, itemId, "123456789012");

            // Assert
            using var opened = await sut.OpenAsync(itemId);
            using var actual = new MemoryStream();
            await opened.CopyToAsync(actual, TestContext.Current.CancellationToken);
            actual.ToArray().ShouldBe(content);
        }
        finally
        {
            dir.Delete(true);
        }
    }

    [Fact]
    public async Task AddCaps_SourceMismatch_ThrowsException()
    {
        // Arrange
        var sut = new FileStore("dir");

        // Act
        var act = () => sut.AddCaps(new MemoryStream(), "123", "123456789012");

        // Assert
        (await act.ShouldThrowAsync<InvalidOperationException>())
            .Message.ShouldBe("Source name is not consistent with parent.");
    }

    [Fact]
    public async Task NextUncapped_UncappedSecureVideos_RespectsMaximum()
    {
        // Arrange
        var dir = CreateTempDirectory();
        var mediaDir = dir.CreateSubdirectory("nested");
        var sut = new FileStore(dir.FullName);

        try
        {
            for (var index = 0; index < 3; index++)
            {
                var file = new FileInfo(Path.Combine(mediaDir.FullName, $"{index:D2}{Guid.NewGuid():N}.avi"));
                await File.WriteAllTextAsync(file.FullName, $"video-{index}", TestContext.Current.CancellationToken);
                _ = file.EncryptInSitu([9, 0, 2, 1, 0]);
            }

            // Act
            var all = await sut.NextUncapped();
            var limited = await sut.NextUncapped(2);

            // Assert
            all.Count.ShouldBe(3);
            limited.Count.ShouldBe(2);
        }
        finally
        {
            dir.Delete(true);
        }
    }

    [Fact]
    public async Task NextUncapped_HasCounterpart_NotIncluded()
    {
        // Arrange
        var dir = CreateTempDirectory();
        var fi = new FileInfo(Path.Combine(dir.FullName, $"{Guid.NewGuid():N}.avi"));
        var sut = new FileStore(dir.FullName);

        try
        {
            await File.WriteAllTextAsync(fi.FullName, "hello", TestContext.Current.CancellationToken);
            _ = fi.EncryptInSitu([9, 0, 2, 1, 0]);
            var capExt = fi.ToSecureExtension(".avi");
            var capName = Path.Combine(dir.FullName, $"{fi.Name[..12]}.0123{capExt}");
            await File.WriteAllTextAsync(capName, "world", TestContext.Current.CancellationToken);

            // Act
            var todos = await sut.NextUncapped();

            // Assert
            todos.ShouldBeEmpty();
        }
        finally
        {
            dir.Delete(true);
        }
    }

    private static DirectoryInfo CreateTempDirectory() =>
        Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"LeanScreen-{Guid.NewGuid():N}"));
}
