// <copyright file="FormatExtensions.cs" company="ne1410s">
// Copyright (c) ne1410s. All rights reserved.
// </copyright>

namespace LeanScreen;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using CryptoStream.IO;
using CryptoStream.Transform;
using LeanScreen.Common;

/// <summary>
/// Extensions for formatting.
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Major Code Smell",
    "S3358:Ternary operators should not be nested",
    Justification = "Sorry, Mom")]
public static class FormatExtensions
{
    private const double Kilobyte = 1024;
    private const double Megabyte = 1048576;
    private const double Gigabyte = 1073741824;
    private const double Terabyte = 1099511627776;

    private static readonly string[] ArchiveExtensions = [".7z", ".gz", ".jar", ".rar", ".tar", ".zip"];
    private static readonly string[] ImageExtensions = [
        ".bmp", ".gif", ".jpe", ".jpeg", ".jpg", ".png", ".tif", ".tiff", ".webp",
    ];

    private static readonly string[] AudioExtensions = [".aac", ".m4a", ".mp3", ".oga", ".wav", ".weba"];
    private static readonly string[] VideoExtensions = [
        ".3g2", ".3gp", ".avi", ".flv", ".m2v", ".m4v", ".mkv", ".mov", ".mp4", ".mpeg",
        ".mpg", ".mts", ".swf", ".ts", ".ogg", ".ogv", ".vob", ".webm", ".wmv",
    ];

    /// <summary>
    /// Formats a byte count as size on disk.
    /// </summary>
    /// <param name="bytes">The byte count.</param>
    /// <returns>Size on disk.</returns>
    public static string FormatSize(this long bytes) => bytes < Kilobyte
        ? $"{bytes}b"
        : bytes < Megabyte
            ? $"{bytes / Kilobyte:N0}kb"
            : bytes < Gigabyte
                ? $"{bytes / Megabyte:N0}mb"
                : bytes < Terabyte
                    ? $"{bytes / Gigabyte:N0}gb"
                    : $"{bytes / Terabyte:N0}tb";

    /// <summary>
    /// Gets an upper-bound format; which can be used to format shorter numbers
    /// so that they are left-padded with the appropriate number of zeros.
    /// </summary>
    /// <typeparam name="T">The upper bounded type.</typeparam>
    /// <param name="upperBound">The upper bound.</param>
    /// <returns>A format string.</returns>
    public static string GetUpperBoundFormat<T>(this T upperBound)
        where T : struct
            => "D" + $"{upperBound}".Length;

    /// <summary>
    /// Formats the value, left-padding with zeros to the length of the upper bound.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="upperBound">The upper bound.</param>
    /// <returns>The formatted value.</returns>
    public static string FormatToUpperBound(this long value, long upperBound)
        => value.ToString(upperBound.GetUpperBoundFormat(), CultureInfo.InvariantCulture);

    /// <summary>
    /// Provides a format string sufficient to house the largest unit of
    /// either hours, minutes or seconds in the supplied time span.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The concise format.</returns>
    public static string GetConciseFormat(this TimeSpan value)
        => value.TotalDays >= 1
            ? @"d\.hh\:mm\:ss"
            : value.TotalHours >= 1
                ? @"h\:mm\:ss"
                : value.TotalMinutes >= 1
                    ? @"m\:ss"
                    : @"s\.f\s";

    /// <summary>
    /// Concisely formats a timespan.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The concise text.</returns>
    public static string FormatConcise(this TimeSpan value)
        => value.ToString(value.GetConciseFormat(), CultureInfo.InvariantCulture);

    /// <summary>
    /// Gets apparent media type information based on a file extension.
    /// </summary>
    /// <param name="fi">The file info.</param>
    /// <param name="decryptor">Optional decryptor.</param>
    /// <returns>Media type information.</returns>
    public static MediaTypeInfo GetMediaTypeInfo(this FileInfo fi, IGcmDecryptor? decryptor = null)
    {
        decryptor ??= new AesGcmDecryptor();
        var extension = fi.NotNull().IsSecure()
            ? fi.ToPlainExtension(decryptor)
            : '.' + fi.Extension.ToLowerInvariant().TrimStart('.');

        return extension switch
        {
            ".7z" => new MediaTypeInfo(MediaTypes.Archive, "application/x-7z-compressed"),
            ".gz" => new MediaTypeInfo(MediaTypes.Archive, "application/gzip"),
            ".jar" => new MediaTypeInfo(MediaTypes.Archive, "application/java-archive"),
            ".rar" => new MediaTypeInfo(MediaTypes.Archive, "application/vnd.rar"),
            ".tar" => new MediaTypeInfo(MediaTypes.Archive, "application/x-tar"),
            ".zip" => new MediaTypeInfo(MediaTypes.Archive, "application/zip"),
            ".bmp" => new MediaTypeInfo(MediaTypes.Image, "image/bmp"),
            ".gif" => new MediaTypeInfo(MediaTypes.Image, "image/gif"),
            ".jpe" or ".jpeg" or ".jpg" => new MediaTypeInfo(MediaTypes.Image, "image/jpeg"),
            ".png" => new MediaTypeInfo(MediaTypes.Image, "image/png"),
            ".tif" or ".tiff" => new MediaTypeInfo(MediaTypes.Image, "image/tiff"),
            ".webp" => new MediaTypeInfo(MediaTypes.Image, "image/webp"),
            ".aac" => new MediaTypeInfo(MediaTypes.Audio, "audio/aac"),
            ".m4a" => new MediaTypeInfo(MediaTypes.Audio, "audio/m4a"),
            ".mp3" => new MediaTypeInfo(MediaTypes.Audio, "audio/mpeg"),
            ".oga" => new MediaTypeInfo(MediaTypes.Audio, "audio/ogg"),
            ".wav" => new MediaTypeInfo(MediaTypes.Audio, "audio/wav"),
            ".weba" => new MediaTypeInfo(MediaTypes.Audio, "audio/webm"),
            ".3g2" => new MediaTypeInfo(MediaTypes.Video, "video/3gpp2"),
            ".3gp" => new MediaTypeInfo(MediaTypes.Video, "video/3gpp"),
            ".avi" => new MediaTypeInfo(MediaTypes.Video, "video/x-msvideo"),
            ".flv" => new MediaTypeInfo(MediaTypes.Video, "video/x-flv"),
            ".m2v" or ".mpeg" or ".mpg" => new MediaTypeInfo(MediaTypes.Video, "video/mpeg"),
            ".m4v" => new MediaTypeInfo(MediaTypes.Video, "video/x-m4v"),
            ".mkv" => new MediaTypeInfo(MediaTypes.Video, "video/x-matroska"),
            ".mov" => new MediaTypeInfo(MediaTypes.Video, "video/quicktime"),
            ".mp4" => new MediaTypeInfo(MediaTypes.Video, "video/mp4"),
            ".mts" or ".ts" => new MediaTypeInfo(MediaTypes.Video, "video/mp2t"),
            ".swf" => new MediaTypeInfo(MediaTypes.Video, "application/x-shockwave-flash"),
            ".ogg" or ".ogv" => new MediaTypeInfo(MediaTypes.Video, "video/ogg"),
            ".vob" => new MediaTypeInfo(MediaTypes.Video, "video/x-ms-vob"),
            ".webm" => new MediaTypeInfo(MediaTypes.Video, "video/webm"),
            ".wmv" => new MediaTypeInfo(MediaTypes.Video, "video/x-ms-wmv"),
            _ => new MediaTypeInfo(MediaTypes.NonMedia, null!),
        };
    }

    /// <summary>
    /// Gets a set of supported extensions for a given media type.
    /// </summary>
    /// <param name="mediaType">The media type.</param>
    /// <returns>A set of file extensions.</returns>
    public static HashSet<string> GetExtensions(this MediaTypes mediaType)
    {
        var extensions = new List<string>();
        if (mediaType.HasFlag(MediaTypes.Archive))
        {
            extensions.AddRange(ArchiveExtensions);
        }

        if (mediaType.HasFlag(MediaTypes.Image))
        {
            extensions.AddRange(ImageExtensions);
        }

        if (mediaType.HasFlag(MediaTypes.Audio))
        {
            extensions.AddRange(AudioExtensions);
        }

        if (mediaType.HasFlag(MediaTypes.Video))
        {
            extensions.AddRange(VideoExtensions);
        }

        return new HashSet<string>(extensions, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Gets an evenly-distributed sequence of times.
    /// </summary>
    /// <param name="duration">The total duration.</param>
    /// <param name="count">The number of items to distribute.</param>
    /// <returns>A sequence of evenly-distributed times.</returns>
    public static TimeSpan[] DistributeEvenly(this TimeSpan duration, int count)
    {
        var deltaMs = duration.TotalMilliseconds / (Math.Max(2, count) - 1);
        return Enumerable.Range(0, count)
            .Select(n => TimeSpan.FromMilliseconds(deltaMs * n))
            .ToArray();
    }
}
