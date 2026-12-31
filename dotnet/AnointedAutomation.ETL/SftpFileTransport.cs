// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL
{
    /// <summary>SFTP transport with host-key policy, traversal/symlink defenses, atomic temp-then-rename uploads and post-publish verification.</summary>
    public sealed class SftpFileTransport : IFileTransport
    {
        private const int CopyBufferSize = 81920;
        private readonly FileExchangeEndpoint _endpoint;
        private readonly ICredentialProvider _credentials;
        private readonly ISftpConnectionFactory _factory;
        private readonly FileExchangeOptions _options;

        /// <summary>Creates an SFTP transport.</summary>
        /// <param name="endpoint">The SFTP endpoint.</param>
        /// <param name="credentials">The credential provider.</param>
        /// <param name="factory">The session factory; defaults to the SSH.NET implementation.</param>
        /// <param name="options">The exchange options.</param>
        public SftpFileTransport(
            FileExchangeEndpoint endpoint,
            ICredentialProvider credentials,
            ISftpConnectionFactory factory,
            FileExchangeOptions options)
        {
            if (endpoint == null)
            {
                throw new ArgumentNullException(nameof(endpoint));
            }

            if (endpoint.EffectiveKind != FileExchangeKind.Sftp)
            {
                throw new FileExchangeException(FileExchangeErrors.InvalidConfiguration, "An SFTP transport requires an SFTP endpoint.");
            }

            if (credentials == null)
            {
                throw new ArgumentNullException(nameof(credentials));
            }

            if (factory == null)
            {
                throw new ArgumentNullException(nameof(factory));
            }

            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            _endpoint = endpoint;
            _credentials = credentials;
            _factory = factory;
            _options = options;
        }

        /// <summary>Gets the transport kind.</summary>
        public FileExchangeKind Kind
        {
            get { return FileExchangeKind.Sftp; }
        }

        /// <summary>Lists files below the remote root, rejecting symlinks and traversal and applying globs.</summary>
        /// <param name="root">The remote root.</param>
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
            string normalizedRoot = NormalizeRoot(root);
            using ISftpConnection connection = await CreateConnection(cancellationToken).ConfigureAwait(false);
            if (connection.GetInfo(normalizedRoot) is { IsSymbolicLink: true })
            {
                throw new FileExchangeException(FileExchangeErrors.SymbolicLink, "The remote root is a symbolic link: " + normalizedRoot);
            }

            List<FileEntry> entries = new List<FileEntry>();
            Stack<string> directories = new Stack<string>();
            directories.Push(normalizedRoot);
            while (directories.Count > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                string directory = directories.Pop();
                IReadOnlyList<SftpEntryInfo> children;
                try
                {
                    children = connection.ListDirectory(directory);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    throw Wrap(ex, "list", normalizedRoot, cancellationToken);
                }

                foreach (SftpEntryInfo entry in children)
                {
                    if (entry.IsSymbolicLink)
                    {
                        throw new FileExchangeException(
                            FileExchangeErrors.SymbolicLink,
                            "A symbolic link was found and is not followed: " + entry.FullPath);
                    }

                    if (entry.IsDirectory)
                    {
                        directories.Push(entry.FullPath);
                        continue;
                    }

                    string relative = ToRelative(normalizedRoot, entry.FullPath);
                    if (!FilePatternMatcher.IsMatch(relative, includePatterns))
                    {
                        continue;
                    }

                    if (FilePatternMatcher.IsMatch(relative, excludePatterns))
                    {
                        continue;
                    }

                    entries.Add(new FileEntry(entry.FullPath, relative, entry.SizeBytes, entry.LastWriteTimeUtc, false));
                }
            }

            entries.Sort(static (left, right) => string.CompareOrdinal(left.RelativePath, right.RelativePath));
            return entries;
        }

        /// <summary>Gets one remote entry, or null when it does not exist. Symbolic links are rejected.</summary>
        /// <param name="path">The full remote path.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The entry, or null.</returns>
        public async Task<FileEntry?> StatAsync(string path, CancellationToken cancellationToken)
        {
            string normalizedRoot = NormalizeRoot(_endpoint.Root);
            string full = NormalizeFull(normalizedRoot, path);
            using ISftpConnection connection = await CreateConnection(cancellationToken).ConfigureAwait(false);
            SftpEntryInfo? entry = connection.GetInfo(full);
            if (entry == null)
            {
                return null;
            }

            if (entry.IsSymbolicLink)
            {
                throw new FileExchangeException(FileExchangeErrors.SymbolicLink, "A symbolic link was found: " + full);
            }

            return new FileEntry(entry.FullPath, ToRelative(normalizedRoot, entry.FullPath), entry.SizeBytes, entry.LastWriteTimeUtc, false);
        }

        /// <summary>Opens a read stream bounded by the maximum byte count.</summary>
        /// <param name="path">The full remote path.</param>
        /// <param name="maxBytes">The maximum bytes to read.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The read stream, which owns the session.</returns>
        public async Task<Stream> OpenReadAsync(string path, long maxBytes, CancellationToken cancellationToken)
        {
            string normalizedRoot = NormalizeRoot(_endpoint.Root);
            string full = NormalizeFull(normalizedRoot, path);
            ISftpConnection connection = await CreateConnection(cancellationToken).ConfigureAwait(false);
            try
            {
                SftpEntryInfo? entry = connection.GetInfo(full);
                if (entry == null)
                {
                    connection.Dispose();
                    throw new FileExchangeException(FileExchangeErrors.SourceNotFound, "The source file was not found: " + full);
                }

                if (entry.IsSymbolicLink)
                {
                    connection.Dispose();
                    throw new FileExchangeException(FileExchangeErrors.SymbolicLink, "A symbolic link was found: " + full);
                }

                return new OwnedReadStream(new LimitedReadStream(connection.OpenRead(full), maxBytes, full), connection);
            }
            catch
            {
                connection.Dispose();
                throw;
            }
        }

        /// <summary>Uploads a staged local file to a temporary remote name, verifies it, renames it and re-verifies the destination.</summary>
        /// <param name="localPath">The staged local file.</param>
        /// <param name="destinationPath">The full remote destination path.</param>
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
            string normalizedRoot = NormalizeRoot(_endpoint.Root);
            string full = NormalizeFull(normalizedRoot, destinationPath);
            using ISftpConnection connection = await CreateConnection(cancellationToken).ConfigureAwait(false);
            if (connection.Exists(full) && !overwrite)
            {
                throw new FileExchangeException(
                    FileExchangeErrors.DestinationExists,
                    "The destination already exists and the overwrite policy does not allow replacement: " + full);
            }

            EnsureParentDirectories(connection, GetParent(full));
            string temporary = full + ".part-" + Guid.NewGuid().ToString("N");
            try
            {
                connection.UploadFile(localPath, temporary);
                SftpEntryInfo? temporaryInfo = connection.GetInfo(temporary);
                if (temporaryInfo == null || temporaryInfo.SizeBytes != expectedSize)
                {
                    throw new FileExchangeException(
                        FileExchangeErrors.ChecksumMismatch,
                        "The uploaded temporary size does not match the source size for " + full + ".");
                }

                string temporaryChecksum = await HashRemoteAsync(connection, temporary, expectedSize, checksumAlgorithm, cancellationToken).ConfigureAwait(false);
                if (!string.Equals(temporaryChecksum, expectedChecksum, StringComparison.Ordinal))
                {
                    throw new FileExchangeException(
                        FileExchangeErrors.ChecksumMismatch,
                        "The uploaded temporary checksum does not match the source checksum for " + full + ".");
                }

                connection.Rename(temporary, full, true);
                string published = await HashRemoteAsync(connection, full, expectedSize, checksumAlgorithm, cancellationToken).ConfigureAwait(false);
                if (!string.Equals(published, expectedChecksum, StringComparison.Ordinal))
                {
                    throw new FileExchangeException(
                        FileExchangeErrors.ChecksumMismatch,
                        "The published checksum does not match the source checksum for " + full + ".");
                }

                return new FileUploadResult(published, expectedSize, Atomicity.UploadThenRename);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                TryDelete(connection, temporary);
                if (ex is FileExchangeException exchangeException)
                {
                    throw exchangeException;
                }

                throw Wrap(ex, "upload", full, cancellationToken);
            }
        }

        /// <summary>Writes bytes to a temporary remote name and renames it atomically.</summary>
        /// <param name="destinationPath">The full remote destination path.</param>
        /// <param name="data">The bytes to write.</param>
        /// <param name="overwrite">Whether an existing destination may be replaced.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        public async Task WriteBytesAsync(string destinationPath, byte[] data, bool overwrite, CancellationToken cancellationToken)
        {
            if (data == null)
            {
                throw new FileExchangeException(FileExchangeErrors.InvalidConfiguration, "The bytes to write must not be null.");
            }

            string normalizedRoot = NormalizeRoot(_endpoint.Root);
            string full = NormalizeFull(normalizedRoot, destinationPath);
            using ISftpConnection connection = await CreateConnection(cancellationToken).ConfigureAwait(false);
            if (connection.Exists(full) && !overwrite)
            {
                throw new FileExchangeException(
                    FileExchangeErrors.DestinationExists,
                    "The destination already exists and overwrite is not allowed: " + full);
            }

            EnsureParentDirectories(connection, GetParent(full));
            string temporary = full + ".part-" + Guid.NewGuid().ToString("N");
            string local = Path.Combine(Path.GetTempPath(), "anointed-etl-write-" + Guid.NewGuid().ToString("N"));
            try
            {
                File.WriteAllBytes(local, data);
                connection.UploadFile(local, temporary);
                connection.Rename(temporary, full, true);
                string actual = await HashRemoteAsync(connection, full, data.Length, ChecksumAlgorithmName.FromEnum(ChecksumAlgorithm.Sha256), cancellationToken).ConfigureAwait(false);
                string expected = ChecksumAlgorithmName.Compute(data, ChecksumAlgorithmName.FromEnum(ChecksumAlgorithm.Sha256));
                if (!string.Equals(actual, expected, StringComparison.Ordinal))
                {
                    throw new FileExchangeException(FileExchangeErrors.ChecksumMismatch, "The written manifest checksum does not match: " + full);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                TryDelete(connection, temporary);
                TryDeleteFile(local);
                throw Wrap(ex, "write", full, cancellationToken);
            }
            finally
            {
                TryDeleteFile(local);
            }
        }

        /// <summary>Renames a remote path, optionally overwriting.</summary>
        /// <param name="fromPath">The source path.</param>
        /// <param name="toPath">The destination path.</param>
        /// <param name="overwrite">Whether an existing destination may be replaced.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        public async Task RenameAsync(string fromPath, string toPath, bool overwrite, CancellationToken cancellationToken)
        {
            string normalizedRoot = NormalizeRoot(_endpoint.Root);
            string from = NormalizeFull(normalizedRoot, fromPath);
            string to = NormalizeFull(normalizedRoot, toPath);
            using ISftpConnection connection = await CreateConnection(cancellationToken).ConfigureAwait(false);
            if (!overwrite && connection.Exists(to))
            {
                throw new FileExchangeException(
                    FileExchangeErrors.DestinationExists,
                    "The destination already exists and overwrite is not allowed: " + to);
            }

            try
            {
                connection.Rename(from, to, overwrite);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                throw Wrap(ex, "rename", to, cancellationToken);
            }
        }

        /// <summary>Deletes a remote file; missing files are ignored.</summary>
        /// <param name="path">The full remote path.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        public async Task DeleteAsync(string path, CancellationToken cancellationToken)
        {
            string normalizedRoot = NormalizeRoot(_endpoint.Root);
            string full = NormalizeFull(normalizedRoot, path);
            using ISftpConnection connection = await CreateConnection(cancellationToken).ConfigureAwait(false);
            if (!connection.Exists(full))
            {
                return;
            }

            try
            {
                connection.Delete(full);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                throw Wrap(ex, "delete", full, cancellationToken);
            }
        }

        /// <summary>Creates a remote directory and any missing parents below the root.</summary>
        /// <param name="path">The full remote path.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        public async Task CreateDirectoryAsync(string path, CancellationToken cancellationToken)
        {
            string normalizedRoot = NormalizeRoot(_endpoint.Root);
            string full = NormalizeFull(normalizedRoot, path);
            using ISftpConnection connection = await CreateConnection(cancellationToken).ConfigureAwait(false);
            string current = normalizedRoot;
            string relative = full.Length > normalizedRoot.Length ? full.Substring(normalizedRoot.Length).TrimStart('/') : string.Empty;
            foreach (string part in relative.Split('/'))
            {
                if (part.Length == 0)
                {
                    continue;
                }

                current = current + "/" + part;
                if (!connection.Exists(current))
                {
                    try
                    {
                        connection.CreateDirectory(current);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        throw Wrap(ex, "create-directory", current, cancellationToken);
                    }
                }
            }
        }

        /// <summary>Gets whether a remote path exists.</summary>
        /// <param name="path">The full remote path.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>True when the path exists.</returns>
        public async Task<bool> ExistsAsync(string path, CancellationToken cancellationToken)
        {
            string normalizedRoot = NormalizeRoot(_endpoint.Root);
            string full = NormalizeFull(normalizedRoot, path);
            using ISftpConnection connection = await CreateConnection(cancellationToken).ConfigureAwait(false);
            try
            {
                return connection.Exists(full);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                throw Wrap(ex, "exists", full, cancellationToken);
            }
        }

        private async Task<ISftpConnection> CreateConnection(CancellationToken cancellationToken)
        {
            try
            {
                return await _factory.Create(_endpoint, _options, _credentials, cancellationToken).ConfigureAwait(false);
            }
            catch (FileExchangeException)
            {
                throw;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                throw Wrap(ex, "connect", _endpoint.Host ?? string.Empty, cancellationToken);
            }
        }

        private async Task<string> HashRemoteAsync(
            ISftpConnection connection,
            string path,
            long expectedSize,
            string algorithm,
            CancellationToken cancellationToken)
        {
            SftpEntryInfo? entry = connection.GetInfo(path);
            if (entry == null)
            {
                throw new FileExchangeException(FileExchangeErrors.SourceNotFound, "The remote file was not found: " + path);
            }

            if (entry.SizeBytes != expectedSize)
            {
                throw new FileExchangeException(
                    FileExchangeErrors.ChecksumMismatch,
                    "The remote size does not match the expected size for " + path + ".");
            }

            using Stream stream = new LimitedReadStream(connection.OpenRead(path), expectedSize, path);
            return await Task.Run(() => ChecksumAlgorithmName.Compute(stream, algorithm, cancellationToken), cancellationToken).ConfigureAwait(false);
        }

        private void EnsureParentDirectories(ISftpConnection connection, string directory)
        {
            string current = NormalizeRoot(_endpoint.Root);
            string relative = directory.Length > current.Length ? directory.Substring(current.Length).TrimStart('/') : string.Empty;
            foreach (string part in relative.Split('/'))
            {
                if (part.Length == 0)
                {
                    continue;
                }

                current = current + "/" + part;
                if (!connection.Exists(current))
                {
                    connection.CreateDirectory(current);
                }
            }
        }

        private static string NormalizeRoot(string root)
        {
            if (string.IsNullOrWhiteSpace(root))
            {
                throw new FileExchangeException(FileExchangeErrors.InvalidConfiguration, "The remote root must not be empty.");
            }

            string normalized = root.Replace('\\', '/');
            if (!normalized.StartsWith("/", StringComparison.Ordinal))
            {
                throw new FileExchangeException(FileExchangeErrors.InvalidConfiguration, "The remote root must be absolute: " + root);
            }

            return normalized.TrimEnd('/');
        }

        private string NormalizeFull(string root, string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new FileExchangeException(FileExchangeErrors.InvalidConfiguration, "The remote path must not be empty.");
            }

            string normalized = path.Replace('\\', '/');
            if (!normalized.StartsWith("/", StringComparison.Ordinal))
            {
                normalized = root.TrimEnd('/') + "/" + normalized;
            }

            if (!FileExchangePathSecurity.IsRemoteInside(root, normalized))
            {
                throw new FileExchangeException(FileExchangeErrors.PathTraversal, "The remote path is outside the configured root: " + normalized);
            }

            return normalized;
        }

        private static string ToRelative(string root, string fullPath)
        {
            if (string.Equals(fullPath, root, StringComparison.Ordinal))
            {
                return string.Empty;
            }

            return fullPath.Substring(root.Length).TrimStart('/');
        }

        private static string GetParent(string path)
        {
            string trimmed = path.TrimEnd('/');
            int slash = trimmed.LastIndexOf('/');
            return slash <= 0 ? "/" : trimmed.Substring(0, slash);
        }

        private static void TryDelete(ISftpConnection connection, string path)
        {
            try
            {
                if (connection.Exists(path))
                {
                    connection.Delete(path);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                LogMessage.Warning("SFTP temporary file could not be deleted: " + path);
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
                LogMessage.Warning("Temporary local file could not be deleted: " + path);
            }
            catch (UnauthorizedAccessException)
            {
                LogMessage.Warning("Temporary local file could not be deleted: " + path);
            }
        }

        private FileExchangeException Wrap(Exception exception, string operation, string path, CancellationToken cancellationToken)
        {
            if (exception is OperationCanceledException)
            {
                throw new FileExchangeException(FileExchangeErrors.Canceled, "The SFTP " + operation + " was canceled: " + path, exception);
            }

            string message = Redact(exception.Message);
            return new FileExchangeException(FileExchangeErrors.TransportError, "SFTP " + operation + " failed for " + path + ": " + message, exception);
        }

        private static readonly System.Text.RegularExpressions.Regex SecretPattern = new System.Text.RegularExpressions.Regex(
            "(?i)\\b(password|pwd|secret|token|api[_-]?key)\\b\\s*[=:]\\s*([^\\s,;\"']+)",
            System.Text.RegularExpressions.RegexOptions.Compiled);

        private static string Redact(string message)
        {
            return MessageRedactor.Redact(message);
        }

        private sealed class OwnedReadStream : Stream
        {
            private readonly Stream _inner;
            private readonly ISftpConnection _connection;

            /// <summary>Creates the wrapper.</summary>
            /// <param name="inner">The limited read stream.</param>
            /// <param name="connection">The session to dispose with the stream.</param>
            public OwnedReadStream(Stream inner, ISftpConnection connection)
            {
                _inner = inner ?? throw new ArgumentNullException(nameof(inner));
                _connection = connection ?? throw new ArgumentNullException(nameof(connection));
            }

            /// <summary>Gets whether the underlying stream can read.</summary>
            public override bool CanRead
            {
                get { return _inner.CanRead; }
            }

            /// <summary>Gets whether the underlying stream can seek.</summary>
            public override bool CanSeek
            {
                get { return _inner.CanSeek; }
            }

            /// <summary>Gets whether the underlying stream can write.</summary>
            public override bool CanWrite
            {
                get { return _inner.CanWrite; }
            }

            /// <summary>Gets the underlying length.</summary>
            public override long Length
            {
                get { return _inner.Length; }
            }

            /// <summary>Gets the underlying position.</summary>
            public override long Position
            {
                get { return _inner.Position; }
                set { _inner.Position = value; }
            }

            /// <summary>Reads from the underlying stream.</summary>
            /// <param name="buffer">The buffer.</param>
            /// <param name="offset">The offset.</param>
            /// <param name="count">The count.</param>
            /// <returns>The number of bytes read.</returns>
            public override int Read(byte[] buffer, int offset, int count)
            {
                return _inner.Read(buffer, offset, count);
            }

            /// <summary>Reads asynchronously from the underlying stream.</summary>
            /// <param name="buffer">The buffer.</param>
            /// <param name="offset">The offset.</param>
            /// <param name="count">The count.</param>
            /// <param name="cancellationToken">The cancellation token.</param>
            /// <returns>The number of bytes read.</returns>
            public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
            {
                return await _inner.ReadAsync(buffer, offset, count, cancellationToken).ConfigureAwait(false);
            }

            /// <summary>Reads a single byte.</summary>
            /// <returns>The byte, or -1.</returns>
            public override int ReadByte()
            {
                return _inner.ReadByte();
            }

            /// <summary>Seeks in the underlying stream.</summary>
            /// <param name="offset">The offset.</param>
            /// <param name="origin">The origin.</param>
            /// <returns>The new position.</returns>
            public override long Seek(long offset, SeekOrigin origin)
            {
                return _inner.Seek(offset, origin);
            }

            /// <summary>Forwards set length.</summary>
            /// <param name="value">The length.</param>
            public override void SetLength(long value)
            {
                _inner.SetLength(value);
            }

            /// <summary>Forwards writes.</summary>
            /// <param name="buffer">The buffer.</param>
            /// <param name="offset">The offset.</param>
            /// <param name="count">The count.</param>
            public override void Write(byte[] buffer, int offset, int count)
            {
                _inner.Write(buffer, offset, count);
            }

            /// <summary>Forwards asynchronous writes.</summary>
            /// <param name="buffer">The buffer.</param>
            /// <param name="offset">The offset.</param>
            /// <param name="count">The count.</param>
            /// <param name="cancellationToken">The cancellation token.</param>
            /// <returns>The task.</returns>
            public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
            {
                return _inner.WriteAsync(buffer, offset, count, cancellationToken);
            }

            /// <summary>Flushes the underlying stream.</summary>
            public override void Flush()
            {
                _inner.Flush();
            }

            /// <summary>Flushes asynchronously.</summary>
            /// <param name="cancellationToken">The cancellation token.</param>
            /// <returns>The task.</returns>
            public override Task FlushAsync(CancellationToken cancellationToken)
            {
                return _inner.FlushAsync(cancellationToken);
            }

            /// <summary>Disposes the stream and the SFTP session.</summary>
            /// <param name="disposing">Whether disposing managed resources.</param>
            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    _inner.Dispose();
                    _connection.Dispose();
                }

                base.Dispose(disposing);
            }
        }

        /// <summary>Disposes the transport; SFTP sessions are created per operation.</summary>
        public void Dispose()
        {
        }
    }
}