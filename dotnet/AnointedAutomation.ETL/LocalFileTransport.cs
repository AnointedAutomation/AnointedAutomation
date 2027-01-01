// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL
{
    /// <summary>Local file transport for controlled drops and local delivery, with traversal and symlink defenses.</summary>
    public sealed class LocalFileTransport : IFileTransport
    {
        private const int CopyBufferSize = 81920;
        private readonly string _root;

        /// <summary>Creates a transport for one local root.</summary>
        /// <param name="root">The local root path.</param>
        public LocalFileTransport(string root)
        {
            if (string.IsNullOrWhiteSpace(root))
            {
                throw new ArgumentException("The local root must not be empty.", nameof(root));
            }

            _root = Path.GetFullPath(root);
        }

        /// <summary>Gets the transport kind.</summary>
        public FileExchangeKind Kind => FileExchangeKind.LocalDrop;

        /// <summary>Lists files below the root, applying globs and rejecting symlinks and traversal.</summary>
        /// <param name="root">The root; must equal the transport root.</param>
        /// <param name="includePatterns">The include globs.</param>
        /// <param name="excludePatterns">The exclude globs.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The matching files in deterministic order.</returns>
        public async Task<IReadOnlyList<FileEntry>> ListAsync(
            string root,
            IReadOnlyList<string> includePatterns,
            IReadOnlyList<string> excludePatterns,
            CancellationToken cancellationToken)
        {
            if (!string.Equals(root, _root, StringComparison.Ordinal))
            {
                throw new FileExchangeException(FileExchangeErrors.InvalidConfiguration, "The transport root does not match the requested root.");
            }

            if (!Directory.Exists(_root))
            {
                throw new FileExchangeException(FileExchangeErrors.InvalidConfiguration, "The local root does not exist: " + _root);
            }

            return await Task.Run(() => ListCore(includePatterns, excludePatterns, cancellationToken), cancellationToken);
        }

        /// <summary>Gets one file entry, or null when it does not exist. Symbolic links are rejected.</summary>
        /// <param name="path">The full local path.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The entry, or null.</returns>
        public async Task<FileEntry?> StatAsync(string path, CancellationToken cancellationToken)
        {
            return await Task.Run(() => StatCore(path), cancellationToken);
        }

        /// <summary>Opens a read stream inside the root, rejecting symlinks and bounding the read.</summary>
        /// <param name="path">The full local path.</param>
        /// <param name="maxBytes">The maximum bytes to read.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The read stream.</returns>
        public async Task<Stream> OpenReadAsync(string path, long maxBytes, CancellationToken cancellationToken)
        {
            return await Task.Run(() => OpenReadCore(path, maxBytes), cancellationToken);
        }

        /// <summary>Copies a staged local file to a same-volume destination temporary and renames it atomically, then verifies it.</summary>
        /// <param name="localPath">The staged local file.</param>
        /// <param name="destinationPath">The full destination path.</param>
        /// <param name="expectedSize">The expected source size.</param>
        /// <param name="expectedChecksum">The expected source checksum.</param>
        /// <param name="checksumAlgorithm">The checksum algorithm name.</param>
        /// <param name="overwrite">Whether an existing destination may be replaced.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The upload result.</returns>
        public async Task<FileUploadResult> UploadAsync(
            string localPath,
            string destinationPath,
            long expectedSize,
            string expectedChecksum,
            string checksumAlgorithm,
            bool overwrite,
            CancellationToken cancellationToken)
        {
            return await Task.Run(() => UploadCore(localPath, destinationPath, expectedSize, expectedChecksum, checksumAlgorithm, overwrite, cancellationToken), cancellationToken);
        }

        /// <summary>Writes bytes to a same-volume temporary and renames it atomically.</summary>
        /// <param name="destinationPath">The full destination path.</param>
        /// <param name="data">The bytes to write.</param>
        /// <param name="overwrite">Whether an existing destination may be replaced.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        public async Task WriteBytesAsync(string destinationPath, byte[] data, bool overwrite, CancellationToken cancellationToken)
        {
            await Task.Run(() => WriteBytesCore(destinationPath, data, overwrite, cancellationToken), cancellationToken);
        }

        /// <summary>Renames a path inside the root, optionally overwriting.</summary>
        /// <param name="fromPath">The source path.</param>
        /// <param name="toPath">The destination path.</param>
        /// <param name="overwrite">Whether an existing destination may be replaced.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        public async Task RenameAsync(string fromPath, string toPath, bool overwrite, CancellationToken cancellationToken)
        {
            await Task.Run(() => RenameCore(fromPath, toPath, overwrite, cancellationToken), cancellationToken);
        }

        /// <summary>Deletes a file; missing files are ignored.</summary>
        /// <param name="path">The full local path.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        public async Task DeleteAsync(string path, CancellationToken cancellationToken)
        {
            await Task.Run(() => DeleteCore(path), cancellationToken);
        }

        /// <summary>Creates a directory and any missing parents.</summary>
        /// <param name="path">The full local path.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        public async Task CreateDirectoryAsync(string path, CancellationToken cancellationToken)
        {
            await Task.Run(() => Directory.CreateDirectory(path), cancellationToken);
        }

        /// <summary>Gets whether a local file exists.</summary>
        /// <param name="path">The full local path.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>True when the file exists.</returns>
        public async Task<bool> ExistsAsync(string path, CancellationToken cancellationToken)
        {
            return await Task.Run(() => File.Exists(path), cancellationToken);
        }

        /// <summary>Disposes the transport; local resources are held by operations.</summary>
        public void Dispose()
        {
        }

        private List<FileEntry> ListCore(
            IReadOnlyList<string> includePatterns,
            IReadOnlyList<string> excludePatterns,
            CancellationToken cancellationToken)
        {
            List<FileEntry> entries = new List<FileEntry>();
            Stack<string> directories = new Stack<string>();
            directories.Push(_root);
            while (directories.Count > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                string current = directories.Pop();
                string[] infos;
                try
                {
                    infos = Directory.GetFileSystemEntries(current);
                }
                catch (UnauthorizedAccessException)
                {
                    continue;
                }

                foreach (string full in infos)
                {
                    if (IsReparsePoint(full))
                    {
                        continue;
                    }

                    if (Directory.Exists(full))
                    {
                        directories.Push(full);
                        continue;
                    }

                    string relative = ToRelative(full);
                    if (!FilePatternMatcher.IsMatch(relative, includePatterns))
                    {
                        continue;
                    }

                    if (FilePatternMatcher.IsMatch(relative, excludePatterns))
                    {
                        continue;
                    }

                    FileInfo info = new FileInfo(full);
                    entries.Add(new FileEntry(full, relative, info.Length, info.LastWriteTimeUtc, false));
                }
            }

            return entries.OrderBy(e => e.RelativePath, StringComparer.Ordinal).ToList();
        }

        private FileEntry? StatCore(string path)
        {
            string full = ResolveFull(path);
            if (!File.Exists(full))
            {
                return null;
            }

            if (IsReparsePoint(full))
            {
                return null;
            }

            FileInfo info = new FileInfo(full);
            return new FileEntry(full, ToRelative(full), info.Length, info.LastWriteTimeUtc, false);
        }

        private Stream OpenReadCore(string path, long maxBytes)
        {
            EnsureSafeFile(path);
            if (!File.Exists(path))
            {
                throw new FileExchangeException(FileExchangeErrors.SourceNotFound, "The source file was not found: " + path);
            }

            return new LimitedReadStream(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, CopyBufferSize, FileOptions.SequentialScan), maxBytes, path);
        }

        private FileUploadResult UploadCore(
            string localPath,
            string destinationPath,
            long expectedSize,
            string expectedChecksum,
            string checksumAlgorithm,
            bool overwrite,
            CancellationToken cancellationToken)
        {
            EnsureSafeFile(localPath);
            EnsureSafeDestination(destinationPath);
            if (!File.Exists(localPath))
            {
                throw new FileExchangeException(FileExchangeErrors.SourceNotFound, "The staged file was not found: " + localPath);
            }

            FileInfo source = new FileInfo(localPath);
            if (source.Length != expectedSize)
            {
                throw new FileExchangeException(FileExchangeErrors.IoError, "The staged file size does not match the expected size: " + localPath);
            }

            if (File.Exists(destinationPath) && !overwrite)
            {
                throw new FileExchangeException(FileExchangeErrors.DestinationExists, "The destination already exists and overwrite is not allowed: " + destinationPath);
            }

            string directory = Path.GetDirectoryName(destinationPath)!;
            Directory.CreateDirectory(directory);
            string temporary = destinationPath + "." + Guid.NewGuid().ToString("N") + ".part";
            try
            {
                using (Stream sourceStream = new FileStream(localPath, FileMode.Open, FileAccess.Read, FileShare.Read, CopyBufferSize, FileOptions.SequentialScan))
                using (FileStream destination = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None, CopyBufferSize, FileOptions.SequentialScan))
                {
                    CopyStream(sourceStream, destination, cancellationToken);
                    destination.Flush();
                }

                File.Move(temporary, destinationPath, overwrite: true);
                string checksum = ChecksumAlgorithmName.ComputeFile(destinationPath, checksumAlgorithm, CancellationToken.None);
                if (!string.Equals(checksum, expectedChecksum, StringComparison.Ordinal))
                {
                    TryDeleteFile(destinationPath);
                    throw new FileExchangeException(FileExchangeErrors.ChecksumMismatch, "The uploaded file checksum does not match: " + destinationPath);
                }

                return new FileUploadResult(checksum, source.Length, Atomicity.RenameAtomic);
            }
            catch
            {
                TryDeleteFile(temporary);
                throw;
            }
        }

        private void WriteBytesCore(string destinationPath, byte[] data, bool overwrite, CancellationToken cancellationToken)
        {
            EnsureSafeDestination(destinationPath);
            if (File.Exists(destinationPath) && !overwrite)
            {
                throw new FileExchangeException(FileExchangeErrors.DestinationExists, "The destination already exists and overwrite is not allowed: " + destinationPath);
            }

            string directory = Path.GetDirectoryName(destinationPath)!;
            Directory.CreateDirectory(directory);
            string temporary = destinationPath + "." + Guid.NewGuid().ToString("N") + ".part";
            try
            {
                File.WriteAllBytes(temporary, data);
                File.Move(temporary, destinationPath, overwrite: true);
            }
            catch
            {
                TryDeleteFile(temporary);
                throw;
            }
        }

        private void RenameCore(string fromPath, string toPath, bool overwrite, CancellationToken cancellationToken)
        {
            EnsureSafeFile(fromPath);
            EnsureSafeDestination(toPath);
            if (!File.Exists(fromPath))
            {
                throw new FileExchangeException(FileExchangeErrors.SourceNotFound, "The source file was not found: " + fromPath);
            }

            if (File.Exists(toPath) && !overwrite)
            {
                throw new FileExchangeException(FileExchangeErrors.DestinationExists, "The destination already exists and overwrite is not allowed: " + toPath);
            }

            string directory = Path.GetDirectoryName(toPath)!;
            Directory.CreateDirectory(directory);
            File.Move(fromPath, toPath, overwrite: true);
        }

        private void DeleteCore(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (IOException)
            {
                return;
            }
            catch (UnauthorizedAccessException)
            {
                return;
            }
        }

        private string ResolveFull(string path)
        {
            if (Path.IsPathRooted(path))
            {
                return Path.GetFullPath(path);
            }

            return Path.GetFullPath(Path.Combine(_root, path));
        }

        private string ToRelative(string full)
        {
            if (!full.StartsWith(_root, StringComparison.Ordinal))
            {
                throw new FileExchangeException(FileExchangeErrors.InvalidConfiguration, "The path is outside the transport root: " + full);
            }

            string relative = full[_root.Length..];
            if (relative.StartsWith(Path.DirectorySeparatorChar) || relative.StartsWith(Path.AltDirectorySeparatorChar))
            {
                relative = relative[1..];
            }

            return relative.Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar);
        }

        private void EnsureSafeFile(string full)
        {
            string path = ResolveFull(full);
            if (!FileExchangePathSecurity.IsInside(path, _root))
            {
                throw new FileExchangeException(FileExchangeErrors.PathTraversal, "The path escapes the transport root: " + full);
            }

            if (!FileExchangePathSecurity.EnsureLocalInsideRoot(_root, path))
            {
                throw new FileExchangeException(FileExchangeErrors.SymbolicLink, "Symbolic links and reparse points are rejected: " + full);
            }
        }

        private void EnsureSafeDestination(string full)
        {
            string path = ResolveFull(full);
            if (!FileExchangePathSecurity.IsInside(path, _root))
            {
                throw new FileExchangeException(FileExchangeErrors.PathTraversal, "The destination escapes the transport root: " + full);
            }

            if (!FileExchangePathSecurity.EnsureLocalInsideRoot(_root, path))
            {
                throw new FileExchangeException(FileExchangeErrors.SymbolicLink, "A directory ancestor is a symbolic link: " + path);
            }
        }

        private static bool IsReparsePoint(string full)
        {
            try
            {
                return (File.GetAttributes(full) & FileAttributes.ReparsePoint) != 0;
            }
            catch (IOException)
            {
                return true;
            }
            catch (UnauthorizedAccessException)
            {
                return true;
            }
            catch (NotSupportedException)
            {
                return false;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        private static void CopyStream(Stream source, Stream destination, CancellationToken cancellationToken)
        {
            byte[] buffer = new byte[CopyBufferSize];
            int read;
            while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                destination.Write(buffer, 0, read);
            }
        }

        private static void TryDeleteFile(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (IOException)
            {
                return;
            }
            catch (UnauthorizedAccessException)
            {
                return;
            }
        }
    }
}
