using MicaSetup.Controls.Animations;
using PureSharpCompress.Archives;
using PureSharpCompress.Archives.GZip;
using PureSharpCompress.Archives.Rar;
using PureSharpCompress.Archives.SevenZip;
using PureSharpCompress.Archives.Zip;
using PureSharpCompress.Common;
using PureSharpCompress.Readers;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace MicaSetup.Helper;

public static class ArchiveFileHelper
{
    public static long TotalUncompressSize(string filePath, ReaderOptions? readerOptions = null!)
    {
        using Stream stream = File.OpenRead(filePath);
        return TotalUncompressSize(stream, readerOptions);
    }

    public static long TotalUncompressSize(Stream stream, ReaderOptions? readerOptions = null!)
    {
        using IArchive archive = stream.OpenArchive(readerOptions);
        return archive.TotalUncompressSize;
    }

    public static void ExtractAll(string destinationDirectory, string filePath, ReaderOptions? readerOptions = null!, ExtractionOptions? options = null)
    {
        using Stream stream = File.OpenRead(filePath);
        ExtractAll(destinationDirectory, stream, readerOptions: readerOptions, options: options);
    }

    public static HashSet<string> ExtractAll(string destinationDirectory, Stream stream, Action<double, string> progressCallback = null!, ReaderOptions? readerOptions = null!, ExtractionOptions? options = null)
        => ExtractAll(destinationDirectory, stream, progressCallback, readerOptions, options, null);

    internal static HashSet<string> ExtractAll(string destinationDirectory, Stream stream, Action<double, string>? progressCallback,
        ReaderOptions? readerOptions, ExtractionOptions? options, Action<IReadOnlyDictionary<string, long?>>? prepareDestination)
    {
        using IArchive archive = stream.OpenArchive(readerOptions);
        // A sequential reader can stop early. Take the expected list from the archive directory.
        var entries = archive.Entries.Select(e => (Key: e.Key!, e.Size, e.IsDirectory)).ToArray();
        var targets = GetTargets(destinationDirectory, entries, options?.ExtractFullPath == true);
        int fileCount = entries.Count(e => !e.IsDirectory);
        long totalSize = entries.Sum(e => e.Size);
        Logger.Information($"[Extract] Expected files={fileCount}, bytes={totalSize}");
        prepareDestination?.Invoke(targets);

        HashSet<string> completed = new(StringComparer.OrdinalIgnoreCase);
        int completedFiles = 0;
        long written = 0;
        string? lastEntry = null;
        using IReader reader = archive.ExtractAllEntries();
        while (true)
        {
            try
            {
                if (!reader.MoveToNextEntry())
                {
                    break;
                }
            }
            catch (Exception e)
            {
                throw new IOException($"[Extract] Cannot read the next entry. LastEntry={lastEntry}, completedFiles={completedFiles}", e);
            }

            string key = reader.Entry.Key!;
            long size = reader.Entry.Size;
            double start = totalSize > 0 ? (double)written / totalSize : 0;
            double end = totalSize > 0 ? Math.Min((double)(written + size) / totalSize, 1d) : 1;
            progressCallback?.Invoke(start, key);

            // Never read the mutable reader or update the uninstall list from an animation callback.
            try
            {
                using ProgressAccumulator? animation = size > 1048576 && progressCallback != null
                    ? new ProgressAccumulator(start, end, size / 8912.896, p => progressCallback(p, key), DoubleEasingAnimations.EaseInOutCirc).Start()
                    : null;
                reader.WriteEntryToDirectory(destinationDirectory, options);
            }
            catch (Exception e)
            {
                string path = options?.ExtractFullPath == true ? key : Path.GetFileName(key);
                long actualSize = GetFileSize(destinationDirectory, path, out _);
                throw new InstallFileException(key,
                    $"[Extract] Failed to write '{key}'. ExpectedSize={size}, ActualSize={actualSize}, completedFiles={completedFiles}", e);
            }

            if (!completed.Add(key) && !reader.Entry.IsDirectory)
            {
                throw new IOException($"[Extract] Duplicate file '{key}'");
            }
            Logger.Debug($"[Extract] Wrote '{key}'");
            lastEntry = key;
            if (!reader.Entry.IsDirectory)
            {
                completedFiles++;
            }
            written += size;
            progressCallback?.Invoke(end, key);
        }

        Logger.Information($"[Extract] Completed files={completedFiles}, bytes={written}");
        foreach (var entry in entries)
        {
            if (!completed.Contains(entry.Key))
            {
                throw new InstallFileException(entry.Key, $"[Verify] Entry '{entry.Key}' was not extracted. CompletedFiles={completedFiles}/{fileCount}");
            }
            if (entry.IsDirectory)
            {
                if (options?.ExtractFullPath == true && !Directory.Exists(Path.Combine(destinationDirectory, entry.Key)))
                {
                    throw new InstallFileException(entry.Key, $"[Verify] Missing directory '{entry.Key}'");
                }
                continue;
            }
            string path = options?.ExtractFullPath == true ? entry.Key : Path.GetFileName(entry.Key);
            VerifyFile(destinationDirectory, path, entry.Size);
        }
        if (completedFiles != fileCount)
        {
            throw new InstallFileException("publish.7z", $"[Verify] Expected {fileCount} files, extracted {completedFiles}");
        }
        Logger.Information($"[Verify] Verified files={fileCount}, bytes={totalSize}");
        return completed;
    }

    // A null size represents a directory, including parents omitted from the archive directory.
    private static Dictionary<string, long?> GetTargets(string directory,
        IEnumerable<(string Key, long Size, bool IsDirectory)> entries, bool fullPath)
    {
        string root = Path.GetFullPath(directory).TrimEnd('\\') + '\\';
        Dictionary<string, long?> targets = new(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in entries)
        {
            if (!fullPath && entry.IsDirectory)
            {
                continue;
            }

            string key = fullPath ? entry.Key : Path.GetFileName(entry.Key);
            string path = Path.GetFullPath(Path.Combine(root, key)).TrimEnd('\\');
            if (entry.IsDirectory && string.Equals(path + '\\', root, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            if (!path.StartsWith(root, StringComparison.OrdinalIgnoreCase) || Path.IsPathRooted(key))
            {
                throw new IOException($"[Verify] Invalid package path '{entry.Key}'");
            }
            if (targets.TryGetValue(path, out long? size) && (size.HasValue || !entry.IsDirectory))
            {
                throw new IOException($"[Verify] Duplicate target '{entry.Key}'");
            }
            targets[path] = entry.IsDirectory ? null : entry.Size;

            for (string? parent = Path.GetDirectoryName(path); parent != null && parent.Length >= root.Length; parent = Path.GetDirectoryName(parent))
            {
                if (targets.TryGetValue(parent, out long? parentSize))
                {
                    if (parentSize.HasValue)
                    {
                        throw new IOException($"[Verify] File conflicts with directory '{parent}'");
                    }
                    break;
                }
                targets.Add(parent, null);
            }
        }
        return targets;
    }

    internal static void VerifyFile(string directory, string key, long expectedSize)
    {
        long actualSize = GetFileSize(directory, key, out Exception? error);
        if (actualSize < 0 || actualSize != expectedSize)
        {
            throw new InstallFileException(key, $"[Verify] '{key}' ExpectedSize={expectedSize}, ActualSize={actualSize}", error);
        }
    }

    private static long GetFileSize(string directory, string key, out Exception? error)
    {
        error = null;
        try
        {
            return new FileInfo(Path.Combine(directory, key)).Length;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            // The destination may not exist or be accessible after a failed write.
            error = e;
            return -1;
        }
    }
}

internal sealed class InstallFileException(string fileName, string message, Exception? inner = null) : IOException(message, inner)
{
    public string FileName { get; } = fileName;
}

file enum ArchiveFileType
{
    Unknown,
    SevenZip,
    Zip,
    Rar,
    GZip,
}

file static class ArchiveFileHelperExtension
{
    public static ArchiveFileType GetArchiveType(this Stream stream)
    {
        byte[] header = new byte[3];
        stream.Read(header, 0, header.Length);

        if (header[0] == 0x37 && header[1] == 0x7A)
        {
            return ArchiveFileType.SevenZip;
        }
        else if (header[0] == 0x50 && header[1] == 0x4B)
        {
            return ArchiveFileType.Zip;
        }
        else if (header[0] == 0x52 && header[1] == 0x61 && header[2] == 0x72)
        {
            return ArchiveFileType.Rar;
        }
        else if (header[0] == 0x1F && header[1] == 0x8B)
        {
            return ArchiveFileType.GZip;
        }
        return ArchiveFileType.Unknown;
    }

    public static IArchive OpenArchive(this Stream stream, ReaderOptions? readerOptions = null!)
    {
        ArchiveFileType type = stream.GetArchiveType();
        stream.Position = 0;
        return type switch
        {
            ArchiveFileType.Zip => ZipArchive.Open(stream, readerOptions),
            ArchiveFileType.GZip => GZipArchive.Open(stream, readerOptions),
            ArchiveFileType.Rar => RarArchive.Open(stream, readerOptions),
            ArchiveFileType.SevenZip or _ => SevenZipArchive.Open(stream, readerOptions),
        };
    }
}
