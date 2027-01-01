// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL
{
    /// <summary>The error codes used by file exchanges.</summary>
    public static class FileExchangeErrors
    {
        /// <summary>The configuration is missing or invalid.</summary>
        public const string InvalidConfiguration = "invalid-configuration";

        /// <summary>The source root or a path escapes it.</summary>
        public const string PathTraversal = "path-traversal";

        /// <summary>A symbolic link was encountered.</summary>
        public const string SymbolicLink = "symbolic-link";

        /// <summary>The source file was not found.</summary>
        public const string SourceNotFound = "source-not-found";

        /// <summary>The destination file already exists and overwrite is not allowed.</summary>
        public const string DestinationExists = "destination-exists";

        /// <summary>A source file exceeded the configured size limit.</summary>
        public const string FileTooLarge = "file-too-large";

        /// <summary>A batch exceeded the configured total size limit.</summary>
        public const string BatchTooLarge = "batch-too-large";

        /// <summary>A source file did not become stable before the timeout.</summary>
        public const string FileNotStable = "file-not-stable";

        /// <summary>A source file changed while it was being staged.</summary>
        public const string SourceChangedDuringTransfer = "source-changed-during-transfer";

        /// <summary>The staged or published checksum did not match.</summary>
        public const string ChecksumMismatch = "checksum-mismatch";

        /// <summary>A duplicate source name had different content.</summary>
        public const string DuplicateName = "duplicate-name";

        /// <summary>A duplicate source content was skipped by policy.</summary>
        public const string DuplicateContent = "duplicate-content";

        /// <summary>An I/O or permission error occurred.</summary>
        public const string IoError = "io-error";

        /// <summary>An SFTP or host-key error occurred.</summary>
        public const string TransportError = "transport-error";

        /// <summary>The SSH host key did not match the pin or known-hosts entry.</summary>
        public const string HostKeyMismatch = "host-key-mismatch";

        /// <summary>The remote SFTP operation failed.</summary>
        public const string SftpError = "sftp-error";

        /// <summary>The operation was cancelled.</summary>
        public const string Canceled = "canceled";

        /// <summary>The manifest or ready marker was inconsistent.</summary>
        public const string ManifestInvalid = "manifest-invalid";

        /// <summary>The ready marker was missing or incomplete.</summary>
        public const string ReadyMarkerMissing = "ready-marker-missing";

        /// <summary>The batch ended with per-file failures.</summary>
        public const string CompletedWithErrors = "completed-with-errors";
    }

    /// <summary>The exception type for expected file-exchange failures.</summary>
    public sealed class FileExchangeException : Exception
    {
        /// <summary>Creates an exception.</summary>
        /// <param name="code">The stable error code.</param>
        /// <param name="message">The redacted message; must not be empty.</param>
        /// <param name="innerException">The inner exception, or null.</param>
        public FileExchangeException(string code, string message, Exception? innerException = null)
            : base(message, innerException)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                throw new ArgumentException("The error code must not be empty.", nameof(code));
            }

            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException("The message must not be empty.", nameof(message));
            }

            Code = code;
        }

        /// <summary>Gets the stable error code.</summary>
        public string Code { get; }
    }

    /// <summary>The result of uploading a staged local file to a destination.</summary>
    public sealed class FileUploadResult
    {
        /// <summary>Creates a result.</summary>
        /// <param name="checksum">The verified destination checksum.</param>
        /// <param name="sizeBytes">The destination size in bytes.</param>
        /// <param name="atomicity">The provider's atomicity guarantee.</param>
        public FileUploadResult(string checksum, long sizeBytes, Atomicity atomicity)
        {
            if (string.IsNullOrWhiteSpace(checksum))
            {
                throw new ArgumentException("The checksum must not be empty.", nameof(checksum));
            }

            if (sizeBytes < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(sizeBytes), "The size cannot be negative.");
            }

            Checksum = checksum;
            SizeBytes = sizeBytes;
            Atomicity = atomicity;
        }

        /// <summary>Gets the verified destination checksum.</summary>
        public string Checksum { get; }

        /// <summary>Gets the destination size in bytes.</summary>
        public long SizeBytes { get; }

        /// <summary>Gets the provider atomicity guarantee.</summary>
        public Atomicity Atomicity { get; }
    }

    /// <summary>Reads and writes files through a transport without exposing provider credentials.</summary>
    public interface IFileTransport : IDisposable
    {
        /// <summary>Gets the transport kind.</summary>
        FileExchangeKind Kind { get; }

        /// <summary>Lists files below a root, applying include and exclude globs and rejecting symlinks or traversal.</summary>
        /// <param name="root">The transport root.</param>
        /// <param name="includePatterns">The include globs; empty means all files.</param>
        /// <param name="excludePatterns">The exclude globs.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The matching files in deterministic order.</returns>
        Task<IReadOnlyList<FileEntry>> ListAsync(string root, IReadOnlyList<string> includePatterns, IReadOnlyList<string> excludePatterns, CancellationToken cancellationToken);

        /// <summary>Gets one file entry, or null when it does not exist. Rejects symlinks unless the transport policy allows them.</summary>
        /// <param name="path">The full local or remote path.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The entry, or null.</returns>
        Task<FileEntry?> StatAsync(string path, CancellationToken cancellationToken);

        /// <summary>Opens a read stream bounded by the maximum byte count.</summary>
        /// <param name="path">The full local or remote path.</param>
        /// <param name="maxBytes">The maximum number of bytes to read.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The read stream; the caller disposes it.</returns>
        Task<Stream> OpenReadAsync(string path, long maxBytes, CancellationToken cancellationToken);

        /// <summary>Uploads a staged local file to the destination with an atomic or ready-marker publish, then verifies the destination.</summary>
        /// <param name="localPath">The staged local file.</param>
        /// <param name="destinationPath">The full destination path.</param>
        /// <param name="expectedSize">The expected source size.</param>
        /// <param name="expectedChecksum">The expected source checksum.</param>
        /// <param name="checksumAlgorithm">The checksum algorithm name.</param>
        /// <param name="overwrite">Whether an existing destination may be replaced.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The upload result with the verified destination checksum.</returns>
        Task<FileUploadResult> UploadAsync(string localPath, string destinationPath, long expectedSize, string expectedChecksum, string checksumAlgorithm, bool overwrite, CancellationToken cancellationToken);

        /// <summary>Writes bytes to the destination atomically, or rejects an existing file when overwrite is false.</summary>
        /// <param name="destinationPath">The full destination path.</param>
        /// <param name="data">The bytes to write.</param>
        /// <param name="overwrite">Whether an existing file may be replaced.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        Task WriteBytesAsync(string destinationPath, byte[] data, bool overwrite, CancellationToken cancellationToken);

        /// <summary>Renames a path, optionally overwriting an existing destination.</summary>
        /// <param name="fromPath">The source path.</param>
        /// <param name="toPath">The destination path.</param>
        /// <param name="overwrite">Whether an existing destination may be replaced.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        Task RenameAsync(string fromPath, string toPath, bool overwrite, CancellationToken cancellationToken);

        /// <summary>Deletes a file.</summary>
        /// <param name="path">The full path.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        Task DeleteAsync(string path, CancellationToken cancellationToken);

        /// <summary>Creates a directory and any missing parents.</summary>
        /// <param name="path">The full path.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        Task CreateDirectoryAsync(string path, CancellationToken cancellationToken);

        /// <summary>Gets whether a path exists.</summary>
        /// <param name="path">The full path.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>True when the path exists.</returns>
        Task<bool> ExistsAsync(string path, CancellationToken cancellationToken);
    }

    /// <summary>The public file exchange contract.</summary>
    public interface IFileExchange
    {
        /// <summary>Gets the exchange profile.</summary>
        FileExchangeProfile Profile { get; }

        /// <summary>Discovers source files without writing anything.</summary>
        /// <param name="request">The optional request overrides; null uses the profile options.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The discovery result.</returns>
        Task<FileExchangeDiscovery> DiscoverAsync(FileExchangeRequest? request, CancellationToken cancellationToken);

        /// <summary>Transfers files, publishes a manifest and ready marker, and returns exact accounting.</summary>
        /// <param name="request">The optional request overrides; null uses the profile options.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The exchange result.</returns>
        Task<FileExchangeResult> TransferAsync(FileExchangeRequest? request, CancellationToken cancellationToken);

        /// <summary>Reconciles the source with the current delivery without writing.</summary>
        /// <param name="request">The optional request overrides; null uses the profile options.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The reconciliation result.</returns>
        Task<FileExchangeReconciliation> ReconcileAsync(FileExchangeRequest? request, CancellationToken cancellationToken);

        /// <summary>Verifies the current manifest, ready marker and delivered files without writing.</summary>
        /// <param name="request">The optional request overrides; null uses the profile options.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The verification result.</returns>
        Task<FileExchangeVerification> VerifyAsync(FileExchangeRequest? request, CancellationToken cancellationToken);
    }

    /// <summary>A single exchange run request.</summary>
    public sealed class FileExchangeRequest
    {
        /// <summary>Gets or sets the batch identifier; a random identifier is generated when empty.</summary>
        public string? BatchId { get; set; }

        /// <summary>Gets or sets include pattern overrides; null uses the profile options.</summary>
        public IReadOnlyList<string>? IncludePatterns { get; set; }

        /// <summary>Gets or sets exclude pattern overrides; null uses the profile options.</summary>
        public IReadOnlyList<string>? ExcludePatterns { get; set; }

        /// <summary>Gets or sets whether to run without writing or publishing. Default false.</summary>
        public bool DryRun { get; set; }

        /// <summary>Gets or sets whether to ignore the state and reprocess every source file. Default false.</summary>
        public bool ReprocessAll { get; set; }
    }
}