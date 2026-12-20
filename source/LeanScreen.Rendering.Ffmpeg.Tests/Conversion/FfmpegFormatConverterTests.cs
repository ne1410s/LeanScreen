// <copyright file="FfmpegFormatConverterTests.cs" company="ne1410s">
// Copyright (c) ne1410s. All rights reserved.
// </copyright>

namespace LeanScreen.Rendering.Ffmpeg.Tests.Conversion;

using CryptoStream;
using CryptoStream.Encoding;
using CryptoStream.Hashing;
using CryptoStream.IO;
using FFmpeg.AutoGen;
using LeanScreen.Rendering.Ffmpeg;
using LeanScreen.Rendering.Ffmpeg.Conversion;

/// <summary>
/// Tests for the <see cref="FfmpegFormatConverter"/> class.
/// </summary>
public class FfmpegFormatConverterTests
{
    [Fact]
    public void Remux_NullSource_ThrowsException()
    {
        // Arrange
        var source = (FileInfo)null!;
        var sut = new FfmpegFormatConverter();

        // Act
        var act = () => sut.Remux(source, ".avi", []);

        // Assert
        act.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe(nameof(source));
    }

    [Fact]
    public void Remux_DirectModeOnSecure_ThrowsException()
    {
        // Arrange
        const string secureName = "2d711642b726b04401627ca9fbac32f5c8530fb1903cc4db02258717921a4881";
        const string secureExt = ".0123456789";
        var secureFi = new FileInfo(secureName + secureExt);
        var sut = new FfmpegFormatConverter();

        // Act
        var act = () => sut.Remux(secureFi, ".avi", [], directFile: true);

        // Assert
        act.ShouldThrow<ArgumentException>().ShouldSatisfyAllConditions(
            ex => ex.Message.ShouldMatch("Direct file mode not supported for secure sources.*"),
            ex => ex.ParamName.ShouldBe("directFile"));
    }

    [Fact]
    public void Remux_MultipleSecure_ReplacesExisting()
    {
        // Arrange
        var testKey = new byte[] { 9, 0, 2, 1, 0 };
        var sut = new FfmpegFormatConverter();
        var fi = new FileInfo(Path.Combine("Samples", "no-audio.mp4"));
        var copyFi = fi.CopyTo(Path.Combine("Samples", "no-audio-copy.mp4"), true);
        _ = copyFi.EncryptInSitu(testKey);

        // Act
        var act = () =>
        {
            _ = sut.Remux(copyFi, ".mov", [9, 0, 2, 1, 0]);
            _ = sut.Remux(copyFi, ".mov", [9, 0, 2, 1, 0]);
        };

        // Assert
        act.ShouldNotThrow();
    }

    [Theory]
    [InlineData("sample.avi")]
    [InlineData("sample.flv")]
    [InlineData("sample.mkv")]
    [InlineData("sample.mp4")]
    public void Remux_PlainFile_PreservesStreams(string fileName)
    {
        // Arrange
        var source = new FileInfo(Path.Combine("Samples", fileName));
        var expectedStreamTypes = GetStreamTypes(source);
        var sut = new FfmpegFormatConverter();

        // Act
        var target = sut.Remux(source, ".mov", []);

        // Assert
        target.Name.ShouldBe($"{fileName}__B2B.mov");
        AssertReadableMedia(target);
        GetStreamTypes(target).ShouldBe(expectedStreamTypes);
    }

    [Fact]
    public void Remux_NoAudio_ProducesReadableOutput()
    {
        // Arrange
        var source = new FileInfo(Path.Combine("Samples", "no-audio.mp4"));
        var sut = new FfmpegFormatConverter();

        // Act
        var target = sut.Remux(source, ".mov", []);

        // Assert
        target.Name.ShouldBe("no-audio.mp4__B2B.mov");
        AssertReadableMedia(target);
    }

    [Fact]
    public void Remux_BadTargetExt_ThrowsExpected()
    {
        // Arrange
        var source = new FileInfo(Path.Combine("Samples", "sample.mkv"));
        var sut = new FfmpegFormatConverter();

        // Act
        var act = () => sut.Remux(source, ".ogg", []);

        // Assert
        _ = act.ShouldThrow<InvalidOperationException>();
    }

    [Theory]
    [InlineData("sample.avi", TargetExts.Mov)]
    [InlineData("sample.avi", TargetExts.Mp4)]
    [InlineData("sample.flv", TargetExts.Asf)]
    [InlineData("sample.flv", TargetExts.Mov)]
    [InlineData("sample.mkv", TargetExts.Asf)]
    [InlineData("sample.mkv", TargetExts.Flv)]
    [InlineData("sample.mkv", TargetExts.Mov)]
    [InlineData("sample.mkv", TargetExts.Mp4)]
    [InlineData("sample.mkv", TargetExts.Ts)]
    [InlineData("sample.mp4", TargetExts.Asf)]
    [InlineData("sample.mp4", TargetExts.Flv)]
    [InlineData("sample.mp4", TargetExts.Mov)]
    [InlineData("sample.mp4", TargetExts.Ts)]
    public void RemuxCryptoE2E_VaryingFile_MatchesDirect(string fileName, string ext)
    {
        // Obtain a control conversion by remuxing plain source via "direct mode"
        var sut = new FfmpegFormatConverter();
        var di = Directory.CreateDirectory($"{new FileInfo(fileName).Extension}2{ext}--{Guid.NewGuid()}");
        var srcFi = new FileInfo(Path.Combine(di.FullName, fileName));
        File.Copy(Path.Combine("Samples", fileName), srcFi.FullName);
        var controlFi = sut.Remux(srcFi, ext, [], true);

        // Churn the plain source before obtaining a gcm conversion
        var key = new byte[] { 9, 0, 2, 1, 0 };
        _ = srcFi.EncryptInSitu(key);
        var cryptFi = sut.Remux(srcFi, ext, key);
        var testingFi = cryptFi.DecryptHere(key);
        testingFi.MoveTo(Path.Combine(di.FullName, $"{fileName}__B2B-rt{ext}"));
        srcFi.Delete();
        cryptFi.Delete();

        // Assert
        var controlHash = controlFi.Hash(HashType.Md5).Encode(Codec.ByteHex);
        var testingHash = testingFi.Hash(HashType.Md5).Encode(Codec.ByteHex);
        controlFi.Name.ShouldContain("__F2F.");
        testingHash.ShouldBe(controlHash);
        di.Delete(true);

        ////using var controlFs = controlFi.OpenRead();
        ////using var testingFs = testingFi.OpenRead();

        ////var matchingBlocks = 0;
        ////var buffer = new byte[32768];
        ////var testBlocks = (int)Math.Ceiling((double)testingFi.Length / buffer.Length);
        ////var badBoys = new List<int>();
        ////var b1ControlBytes = "";
        ////var b1TestingBytes = "";

        ////for (var blockNo = 1; blockNo <= testBlocks; blockNo++)
        ////{
        ////    Array.Clear(buffer);
        ////    var read = controlFs.Read(buffer, 0, buffer.Length);
        ////    var ctrl1 = buffer.AsSpan(0, read).ToArray().Hash(HashType.Md5).Encode(Codec.ByteHex);
        ////    if (blockNo == 1) b1ControlBytes = string.Join("\r\n", buffer);

        ////    Array.Clear(buffer);
        ////    read = testingFs.Read(buffer, 0, buffer.Length);
        ////    var test = buffer.AsSpan(0, read).ToArray().Hash(HashType.Md5).Encode(Codec.ByteHex);
        ////    if (blockNo == 1) b1TestingBytes = string.Join("\r\n", buffer);

        ////    if (ctrl1 == test)
        ////    {
        ////        matchingBlocks++;
        ////    }
        ////    else
        ////    {
        ////        badBoys.Add(blockNo);
        ////    }
        ////}

        ////matchingBlocks.ShouldBe(testBlocks);
    }

    [Theory]
    [InlineData("sample.flv", TargetExts.Vob)]
    public void Remux_BadMediaFile_DeletesTarget(string fileName, string ext)
    {
        // Arrange
        var sut = new FfmpegFormatConverter();
        var di = Directory.CreateDirectory($"{new FileInfo(fileName).Extension}2{ext}--{Guid.NewGuid()}");
        var source = new FileInfo(Path.Combine(di.FullName, fileName));
        File.Copy(Path.Combine("Samples", fileName), source.FullName);
        var expTarget = new FileInfo(Path.Combine(di.FullName, fileName + "__B2B.vob"));

        // Act
        var act = () => sut.Remux(source, ext, []);

        // Assert
        act.ShouldThrow<InvalidOperationException>()
            .Message.ShouldBe("Remux result did not produce readable media.");
        expTarget.Refresh();
        expTarget.Exists.ShouldBeFalse();
    }

    [Theory]
    [InlineData("sample.mkv", TargetExts.Flv)]
    public void Remux_SuccessAndSourceDelete_DeletesSource(string fileName, string ext)
    {
        // Arrange
        var sut = new FfmpegFormatConverter();
        var di = Directory.CreateDirectory($"{new FileInfo(fileName).Extension}2{ext}--{Guid.NewGuid()}");
        var source = new FileInfo(Path.Combine(di.FullName, fileName));
        File.Copy(Path.Combine("Samples", fileName), source.FullName);

        // Act
        _ = sut.Remux(source, ext, [], deleteSource: true);

        // Assert
        source.Exists.ShouldBeFalse();
    }

    private static void AssertReadableMedia(FileInfo file)
    {
        file.Refresh();
        file.Length.ShouldBeGreaterThan(0);
        using var stream = file.OpenRead();
        using var renderer = new FfmpegRenderer(stream, [], [], null);
        renderer.Media.Duration.ShouldBeGreaterThan(TimeSpan.Zero);
        renderer.Media.TotalFrames.ShouldBeGreaterThan(0);
        renderer.Media.Dimensions.Width.ShouldBeGreaterThan(0);
        renderer.Media.Dimensions.Height.ShouldBeGreaterThan(0);
    }

    private static unsafe HashSet<AVMediaType> GetStreamTypes(FileInfo file)
    {
        ffmpeg.RootPath = Environment.GetEnvironmentVariable("FFMPEG_BINARIES_PATH") ?? "ffmpeg";
        AVFormatContext* formatContext = null;
        try
        {
            var status = ffmpeg.avformat_open_input(&formatContext, file.FullName, null, null);
            _ = status.avThrowIfError();
            _ = ffmpeg.avformat_find_stream_info(formatContext, null).avThrowIfError();

            var streamTypes = new HashSet<AVMediaType>();
            for (var index = 0; index < formatContext->nb_streams; index++)
            {
                streamTypes.Add(formatContext->streams[index]->codecpar->codec_type);
            }

            return streamTypes;
        }
        finally
        {
            ffmpeg.avformat_close_input(&formatContext);
        }
    }
}

[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "StyleCop.CSharp.MaintainabilityRules",
    "SA1402:File may only contain a single type",
    Justification = "Readability in test file.")]
internal static class TargetExts
{
    public const string Asf = ".asf";

    public const string Flv = ".flv";

    public const string Mkv = ".mkv";

    public const string Mov = ".mov";

    public const string Mp4 = ".mp4";

    public const string Ts = ".ts";

    public const string Vob = ".vob";
}
