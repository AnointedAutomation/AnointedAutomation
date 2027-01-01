// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL
{
    /// <summary>A file or directory entry returned by an SFTP connection.</summary>
    public sealed class SftpEntryInfo
    {
        /// <summary>Creates an entry.</summary>
        /// <param name="fullPath">The full remote path.</param>
        /// <param name="name">The entry name.</param>
        /// <param name="sizeBytes">The size in bytes; zero for directories.</param>
        /// <param name="lastWriteTimeUtc">The last write time in UTC.</param>
        /// <param name="isDirectory">Whether the entry is a directory.</param>
        /// <param name="isSymbolicLink">Whether the entry is a symbolic link.</param>
        public SftpEntryInfo(string fullPath, string name, long sizeBytes, DateTimeOffset lastWriteTimeUtc, bool isDirectory, bool isSymbolicLink)
        {
            FullPath = fullPath ?? throw new ArgumentNullException(nameof(fullPath));
            Name = name ?? throw new ArgumentNullException(nameof(name));
            SizeBytes = sizeBytes;
            LastWriteTimeUtc = lastWriteTimeUtc;
            IsDirectory = isDirectory;
            IsSymbolicLink = isSymbolicLink;
        }

        /// <summary>Gets the full remote path.</summary>
        public string FullPath { get; }

        /// <summary>Gets the entry name.</summary>
        public string Name { get; }

        /// <summary>Gets the size in bytes; zero for directories.</summary>
        public long SizeBytes { get; }

        /// <summary>Gets the last write time in UTC.</summary>
        public DateTimeOffset LastWriteTimeUtc { get; }

        /// <summary>Gets whether the entry is a directory.</summary>
        public bool IsDirectory { get; }

        /// <summary>Gets whether the entry is a symbolic link.</summary>
        public bool IsSymbolicLink { get; }
    }

    /// <summary>An SFTP session used by the transport. Implementations must not expose credentials.</summary>
    public interface ISftpConnection : IDisposable
    {
        /// <summary>Lists a directory, including symbolic links but without following them.</summary>
        /// <param name="path">The remote directory path.</param>
        /// <returns>The entries in provider order.</returns>
        IReadOnlyList<SftpEntryInfo> ListDirectory(string path);

        /// <summary>Gets one entry without following a symbolic link, or null when it does not exist.</summary>
        /// <param name="path">The remote file path.</param>
        /// <returns>The entry, or null.</returns>
        SftpEntryInfo? GetInfo(string path);

        /// <summary>Opens a read stream. The caller disposes it.</summary>
        /// <param name="path">The remote file path.</param>
        /// <returns>The read stream.</returns>
        Stream OpenRead(string path);

        /// <summary>Uploads a local file to a remote path.</summary>
        /// <param name="localPath">The local file.</param>
        /// <param name="remotePath">The remote path.</param>
        void UploadFile(string localPath, string remotePath);

        /// <summary>Renames a path, optionally overwriting.</summary>
        /// <param name="fromPath">The source path.</param>
        /// <param name="toPath">The destination path.</param>
        /// <param name="overwrite">Whether an existing destination may be replaced.</param>
        void Rename(string fromPath, string toPath, bool overwrite);

        /// <summary>Deletes a file.</summary>
        /// <param name="path">The remote file path.</param>
        void Delete(string path);

        /// <summary>Creates a directory and any missing parents.</summary>
        /// <param name="path">The remote directory path.</param>
        void CreateDirectory(string path);

        /// <summary>Gets whether a path exists.</summary>
        /// <param name="path">The remote path.</param>
        /// <returns>True when the path exists.</returns>
        bool Exists(string path);
    }

    /// <summary>Creates connected SFTP sessions. The production implementation uses SSH.NET; tests may inject a fake.</summary>
    public interface ISftpConnectionFactory
    {
        /// <summary>Creates and connects a session for an endpoint.</summary>
        /// <param name="endpoint">The SFTP endpoint.</param>
        /// <param name="options">The exchange options that bound the connection and operations.</param>
        /// <param name="credentials">The credential provider for the endpoint.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The connected session.</returns>
        Task<ISftpConnection> Create(FileExchangeEndpoint endpoint, FileExchangeOptions options, ICredentialProvider credentials, CancellationToken cancellationToken);
    }
}