// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading;

namespace AnointedAutomation.PackageScan
{
    /// <summary>
    /// Reads .tgz and .nupkg archives in memory without extracting them to disk.
    /// Absolute paths, ".." segments, and links are rejected, and entry count, bytes per entry,
    /// total expanded bytes, and the time a caller allows are enforced as limits rather than warnings.
    /// </summary>
    internal static class ArchiveReader
    {
        private const string ArchiveEntryPrefix = "The archive entry ";
        private const string EntryCountPrefix = "The archive holds more than the entry count limit of ";
        private const int TarHeaderSize = 512;

        /// <summary>Reads every entry of the archive into memory, within the given limits.</summary>
        /// <param name="archivePath">The .tgz or .nupkg to read.</param>
        /// <param name="limits">The entry count and byte limits to enforce.</param>
        /// <param name="cancellationToken">Stops the read.</param>
        /// <returns>All readable entries, in archive order.</returns>
        /// <exception cref="InvalidDataException">A limit was exceeded, a path was unsafe, or a link was found.</exception>
        public static IReadOnlyList<ArchiveEntry> ReadAll(string archivePath, ArchiveLimits limits, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(limits);
            EnsureReadable(archivePath, limits.MaxEntryBytes, limits.MaxTotalBytes, limits.MaxEntries);
            return Enumerate(archivePath, limits.MaxEntryBytes, limits.MaxTotalBytes, limits.MaxEntries, cancellationToken).ToList();
        }

        /// <summary>Returns the first entry whose path matches, or null when none does.</summary>
        /// <param name="archivePath">The .tgz or .nupkg to read.</param>
        /// <param name="matches">Selects the entry to return by its path.</param>
        /// <param name="limits">The byte limits that apply while reading.</param>
        /// <param name="cancellationToken">Stops the read.</param>
        /// <returns>The first matching entry, or null.</returns>
        public static ArchiveEntry? ReadFirst(string archivePath, Func<string, bool> matches, ArchiveLimits limits, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(limits);
            ArgumentNullException.ThrowIfNull(matches);
            EnsureReadable(archivePath, limits.MaxEntryBytes, limits.MaxTotalBytes, null);
            return Enumerate(archivePath, limits.MaxEntryBytes, limits.MaxTotalBytes, null, cancellationToken)
                .FirstOrDefault(entry => matches(entry.Path));
        }

        private static void AccountForEntry(string entryPath, long entryBytes, int maxEntryBytes, ref long totalBytes, long maxTotalBytes, ref int fileCount, int? maxEntries)
        {
            if (entryBytes > maxEntryBytes)
            {
                throw PerEntryLimit(entryPath, maxEntryBytes);
            }

            if (totalBytes + entryBytes > maxTotalBytes)
            {
                throw TotalLimit(entryPath, maxTotalBytes);
            }

            fileCount++;
            if (maxEntries.HasValue && fileCount > maxEntries.Value)
            {
                throw EntryCountLimit(maxEntries.Value);
            }
        }

        private static string? DecodeName(byte[] data)
        {
            int length = data.Length;
            while (length > 0 && data[length - 1] == 0)
            {
                length--;
            }

            return Encoding.UTF8.GetString(data, 0, length);
        }

        private static void EnsureChecksum(byte[] header)
        {
            int signed = 0;
            int unsigned = 0;
            for (int index = 0; index < TarHeaderSize; index++)
            {
                byte current = index >= 148 && index < 156 ? (byte)' ' : header[index];
                signed += unchecked((sbyte)current);
                unsigned += current;
            }

            int stored = ParseChecksum(header);
            if (stored != unsigned && stored != signed)
            {
                throw new InvalidDataException("A tar entry header fails its checksum.");
            }
        }

        private static void EnsureNotALink(ZipArchiveEntry entry)
        {
            int attributes = entry.ExternalAttributes >> 16;
            int fileType = attributes & 0xF000;
            if (fileType == 0xA000 || (fileType == 0 && (attributes & 0x400) != 0))
            {
                throw new InvalidDataException(ArchiveEntryPrefix + entry.FullName + " is a link, which is rejected.");
            }
        }

        private static void EnsureReadable(string archivePath, int maxEntryBytes, long maxTotalBytes, int? maxEntries)
        {
            if (string.IsNullOrEmpty(archivePath))
            {
                throw new ArgumentException("An archive path is required.", nameof(archivePath));
            }

            if (maxEntryBytes < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxEntryBytes), "The per-entry byte limit must be at least 1.");
            }

            if (maxTotalBytes < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxTotalBytes), "The total byte limit must be at least 1.");
            }

            if (maxEntries.HasValue && maxEntries.Value < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxEntries), "The entry count limit must be at least 1.");
            }

            if (!File.Exists(archivePath))
            {
                throw new FileNotFoundException("No archive at " + archivePath + ".", archivePath);
            }
        }

        private static void EnsureSafeEntryPath(string entryPath)
        {
            if (string.IsNullOrEmpty(entryPath))
            {
                throw new InvalidDataException("An archive entry has an empty path.");
            }

            string normalized = entryPath.Replace('\\', '/');
            if (normalized.StartsWith("/", StringComparison.Ordinal))
            {
                throw new InvalidDataException(ArchiveEntryPrefix + entryPath + " has an absolute path, which is rejected.");
            }

            if (normalized.Length >= 2 && normalized[1] == ':')
            {
                throw new InvalidDataException(ArchiveEntryPrefix + entryPath + " has a drive-letter path, which is rejected.");
            }

            if (normalized.Split('/').Any(segment => string.Equals(segment, "..", StringComparison.Ordinal)))
            {
                throw new InvalidDataException(ArchiveEntryPrefix + entryPath + " escapes the package with a .. segment, which is rejected.");
            }
        }

        private static void EnsureSupportedType(string entryPath, char type)
        {
            if (type == '1' || type == '2')
            {
                throw new InvalidDataException(ArchiveEntryPrefix + entryPath + " is a link, which is rejected.");
            }

            if (type != '0' && type != '\0' && type != '7' && type != '5')
            {
                throw new InvalidDataException(ArchiveEntryPrefix + entryPath + " has the unsupported tar type " + type + ".");
            }
        }

        private static InvalidDataException EntryCountLimit(int maxEntries)
        {
            return new InvalidDataException(EntryCountPrefix + maxEntries + " entries.");
        }

        private static IEnumerable<ArchiveEntry> Enumerate(string archivePath, int maxEntryBytes, long maxTotalBytes, int? maxEntries, CancellationToken cancellationToken)
        {
            string extension = Path.GetExtension(archivePath);
            using FileStream file = new FileStream(archivePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (string.Equals(extension, ".tgz", StringComparison.OrdinalIgnoreCase))
            {
                using GZipStream gzip = new GZipStream(file, CompressionMode.Decompress, leaveOpen: false);
                foreach (ArchiveEntry entry in EnumerateTar(gzip, maxEntryBytes, maxTotalBytes, maxEntries, cancellationToken))
                {
                    yield return entry;
                }
            }
            else if (string.Equals(extension, ".nupkg", StringComparison.OrdinalIgnoreCase))
            {
                using ZipArchive archive = new ZipArchive(file, ZipArchiveMode.Read, leaveOpen: false);
                foreach (ArchiveEntry entry in EnumerateZip(archive, maxEntryBytes, maxTotalBytes, maxEntries, cancellationToken))
                {
                    yield return entry;
                }
            }
            else
            {
                throw new NotSupportedException("Only .tgz and .nupkg archives can be scanned, not " + extension + ".");
            }
        }

        private static IEnumerable<ArchiveEntry> EnumerateTar(Stream stream, int maxEntryBytes, long maxTotalBytes, int? maxEntries, CancellationToken cancellationToken)
        {
            byte[] header = new byte[TarHeaderSize];
            long totalBytes = 0;
            int fileCount = 0;
            string? longName = null;
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!TryReadHeaderBlock(stream, header))
                {
                    yield break;
                }

                if (IsZeroBlock(header))
                {
                    yield break;
                }

                EnsureChecksum(header);
                char type = (char)header[156];
                if (IsMetadataType(type))
                {
                    longName = ReadMetadataBlock(stream, header, type, maxEntryBytes, ref totalBytes, maxTotalBytes);
                    continue;
                }

                string name = TakeName(header, longName);
                longName = null;
                EnsureSafeEntryPath(name);
                EnsureSupportedType(name, type);
                long entrySize = ReadOctal(header, 124, 12, "size");
                AccountForEntry(name, entrySize, maxEntryBytes, ref totalBytes, maxTotalBytes, ref fileCount, maxEntries);
                byte[] data = ReadData(stream, entrySize, maxEntryBytes, ref totalBytes, maxTotalBytes, name);
                SkipPadding(stream, entrySize);
                if (type != '5')
                {
                    yield return new ArchiveEntry(name, data);
                }
            }
        }

        private static IEnumerable<ArchiveEntry> EnumerateZip(ZipArchive archive, int maxEntryBytes, long maxTotalBytes, int? maxEntries, CancellationToken cancellationToken)
        {
            long totalBytes = 0;
            int fileCount = 0;
            foreach (ZipArchiveEntry entry in archive.Entries)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (IsDirectory(entry))
                {
                    continue;
                }

                EnsureSafeEntryPath(entry.FullName);
                EnsureNotALink(entry);
                long declaredLength = entry.Length;
                AccountForEntry(entry.FullName, declaredLength, maxEntryBytes, ref totalBytes, maxTotalBytes, ref fileCount, maxEntries);
                byte[] data = ReadZipEntry(entry, maxEntryBytes);
                totalBytes += declaredLength;
                yield return new ArchiveEntry(entry.FullName, data);
            }
        }

        private static bool IsDirectory(ZipArchiveEntry entry)
        {
            return entry.FullName.EndsWith("/", StringComparison.Ordinal) || entry.Name.Length == 0;
        }

        private static bool IsMetadataType(char type)
        {
            return type == 'L' || type == 'x' || type == 'g';
        }

        private static bool IsZeroBlock(byte[] header)
        {
            for (int index = 0; index < TarHeaderSize; index++)
            {
                if (header[index] != 0)
                {
                    return false;
                }
            }

            return true;
        }

        private static int ParseChecksum(byte[] header)
        {
            return (int)ReadOctal(header, 148, 8, "checksum");
        }

        private static InvalidDataException PerEntryLimit(string entryPath, int maxEntryBytes)
        {
            return new InvalidDataException(ArchiveEntryPrefix + entryPath + " is larger than the per-entry byte limit of " + maxEntryBytes + " bytes.");
        }

        private static byte[] ReadData(Stream stream, long size, int maxEntryBytes, ref long totalBytes, long maxTotalBytes, string entryPath)
        {
            if (size > maxEntryBytes)
            {
                throw PerEntryLimit(entryPath, maxEntryBytes);
            }

            if (totalBytes + size > maxTotalBytes)
            {
                throw TotalLimit(entryPath, maxTotalBytes);
            }

            byte[] data = new byte[size];
            int read = ReadExactly(stream, data, (int)size);
            if (read < size)
            {
                throw new InvalidDataException(ArchiveEntryPrefix + entryPath + " is truncated.");
            }

            totalBytes += size;
            return data;
        }

        private static int ReadExactly(Stream stream, byte[] buffer, int count)
        {
            int total = 0;
            while (total < count)
            {
                int read = stream.Read(buffer, total, count - total);
                if (read <= 0)
                {
                    break;
                }

                total += read;
            }

            return total;
        }

        private static string? ReadMetadataBlock(Stream stream, byte[] header, char type, int maxEntryBytes, ref long totalBytes, long maxTotalBytes)
        {
            long size = ReadOctal(header, 124, 12, "size");
            byte[] data = ReadData(stream, size, maxEntryBytes, ref totalBytes, maxTotalBytes, "<tar header>");
            SkipPadding(stream, size);
            if (type == 'L')
            {
                return DecodeName(data);
            }

            if (type == 'x')
            {
                return ReadPaxPath(data);
            }

            return null;
        }

        private static string ReadName(byte[] header)
        {
            return ReadTarString(header, 0, 100);
        }

        private static long ReadOctal(byte[] header, int offset, int length, string field)
        {
            long value = 0;
            bool any = false;
            for (int index = offset; index < offset + length; index++)
            {
                byte current = header[index];
                if (current == 0 || current == (byte)' ')
                {
                    continue;
                }

                if (current < (byte)'0' || current > (byte)'7')
                {
                    throw new InvalidDataException("A tar header has a non-octal " + field + ".");
                }

                any = true;
                value = (value * 8) + (current - (byte)'0');
            }

            return any ? value : 0;
        }

        private static string? ReadPaxPath(byte[] data)
        {
            int offset = 0;
            string? path = null;
            while (offset < data.Length)
            {
                (int length, string record) = ReadPaxRecord(data, offset);
                int equals = record.IndexOf('=');
                if (equals > 0 && string.Equals(record.Substring(0, equals), "path", StringComparison.Ordinal))
                {
                    path = record.Substring(equals + 1);
                }

                offset += length;
            }

            return path;
        }

        private static (int Length, string Record) ReadPaxRecord(byte[] data, int offset)
        {
            int space = Array.IndexOf(data, (byte)' ', offset);
            if (space < 0)
            {
                throw new InvalidDataException("A pax header record has no length separator.");
            }

            int length = 0;
            for (int index = offset; index < space; index++)
            {
                byte current = data[index];
                if (current < (byte)'0' || current > (byte)'7')
                {
                    throw new InvalidDataException("A pax header record has a non-octal length.");
                }

                length = (length * 8) + (current - (byte)'0');
            }

            int start = space + 1;
            int end = offset + length;
            if (length <= (space - offset) + 1 || end > data.Length)
            {
                throw new InvalidDataException("A pax header record runs past the end of the header.");
            }

            int textEnd = data[end - 1] == (byte)'\n' ? end - 1 : end;
            string record = Encoding.UTF8.GetString(data, start, textEnd - start);
            return (length, record);
        }

        private static string ReadTarString(byte[] header, int offset, int length)
        {
            int end = offset;
            while (end < offset + length && header[end] != 0)
            {
                end++;
            }

            return Encoding.UTF8.GetString(header, offset, end - offset);
        }

        private static byte[] ReadZipEntry(ZipArchiveEntry entry, int maxEntryBytes)
        {
            using Stream source = entry.Open();
            using MemoryStream buffer = new MemoryStream();
            byte[] chunk = new byte[81920];
            long total = 0;
            while (true)
            {
                int read = source.Read(chunk, 0, chunk.Length);
                if (read <= 0)
                {
                    break;
                }

                total += read;
                if (total > maxEntryBytes)
                {
                    throw PerEntryLimit(entry.FullName, maxEntryBytes);
                }

                buffer.Write(chunk, 0, read);
            }

            if (total != entry.Length)
            {
                throw new InvalidDataException(ArchiveEntryPrefix + entry.FullName + " expands past the length it declares.");
            }

            return buffer.ToArray();
        }

        private static void SkipPadding(Stream stream, long size)
        {
            long padding = (TarHeaderSize - (size % TarHeaderSize)) % TarHeaderSize;
            if (padding == 0)
            {
                return;
            }

            byte[] scratch = new byte[padding];
            int read = ReadExactly(stream, scratch, (int)padding);
            if (read < padding)
            {
                throw new InvalidDataException("The tar stream ends inside entry padding.");
            }
        }

        private static string TakeName(byte[] header, string? longName)
        {
            if (longName != null)
            {
                return longName;
            }

            return ReadName(header);
        }

        private static InvalidDataException TotalLimit(string entryPath, long maxTotalBytes)
        {
            return new InvalidDataException(ArchiveEntryPrefix + entryPath + " pushes the total expanded bytes past the limit of " + maxTotalBytes + " bytes.");
        }

        private static bool TryReadHeaderBlock(Stream stream, byte[] header)
        {
            int read = ReadExactly(stream, header, TarHeaderSize);
            if (read == 0)
            {
                return false;
            }

            if (read < TarHeaderSize)
            {
                throw new InvalidDataException("The tar stream ends inside an entry header.");
            }

            return true;
        }
    }
}
