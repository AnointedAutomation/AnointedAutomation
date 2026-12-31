// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using Renci.SshNet;
using Renci.SshNet.Sftp;

namespace AnointedAutomation.ETL
{
    /// <summary>An SFTP session backed by SSH.NET. It exposes only file operations, never a shell.</summary>
    public sealed class SftpConnection : ISftpConnection
    {
        private readonly SftpClient _client;

        /// <summary>Creates a session from an already connected SSH.NET client.</summary>
        /// <param name="client">The connected client.</param>
        public SftpConnection(SftpClient client)
        {
            _client = client ?? throw new ArgumentNullException(nameof(client));
        }

        /// <summary>Lists a directory, including symbolic links but without following them.</summary>
        /// <param name="path">The remote directory path.</param>
        /// <returns>The entries.</returns>
        public IReadOnlyList<SftpEntryInfo> ListDirectory(string path)
        {
            List<SftpEntryInfo> entries = new List<SftpEntryInfo>();
            foreach (SftpFile file in _client.ListDirectory(path))
            {
                entries.Add(new SftpEntryInfo(
                    Combine(path, file.Name),
                    file.Name,
                    file.Attributes.IsDirectory ? 0 : file.Length,
                    file.LastWriteTimeUtc,
                    file.Attributes.IsDirectory,
                    file.Attributes.IsSymbolicLink));
            }

            return entries;
        }

        /// <summary>Gets one entry without following a symbolic link by listing its parent.</summary>
        /// <param name="path">The remote file path.</param>
        /// <returns>The entry, or null when the parent or entry does not exist.</returns>
        public SftpEntryInfo? GetInfo(string path)
        {
            string parent = GetParent(path);
            string name = GetName(path);
            foreach (SftpEntryInfo entry in ListDirectory(parent))
            {
                if (string.Equals(entry.Name, name, StringComparison.Ordinal))
                {
                    return entry;
                }
            }

            return null;
        }

        /// <summary>Opens a read stream. The caller disposes it.</summary>
        /// <param name="path">The remote file path.</param>
        /// <returns>The read stream.</returns>
        public Stream OpenRead(string path)
        {
            return _client.OpenRead(path);
        }

        /// <summary>Uploads a local file to a remote path.</summary>
        /// <param name="localPath">The local file.</param>
        /// <param name="remotePath">The remote path.</param>
        public void UploadFile(string localPath, string remotePath)
        {
            using (FileStream source = new FileStream(localPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, FileOptions.SequentialScan))
            {
                _client.UploadFile(source, remotePath);
            }
        }

        /// <summary>Renames a path, optionally overwriting.</summary>
        /// <param name="fromPath">The source path.</param>
        /// <param name="toPath">The destination path.</param>
        /// <param name="overwrite">Whether an existing destination may be replaced.</param>
        public void Rename(string fromPath, string toPath, bool overwrite)
        {
            _client.RenameFile(fromPath, toPath, overwrite);
        }

        /// <summary>Deletes a file.</summary>
        /// <param name="path">The remote file path.</param>
        public void Delete(string path)
        {
            _client.DeleteFile(path);
        }

        /// <summary>Creates a directory.</summary>
        /// <param name="path">The remote directory path.</param>
        public void CreateDirectory(string path)
        {
            _client.CreateDirectory(path);
        }

        /// <summary>Gets whether a path exists.</summary>
        /// <param name="path">The remote path.</param>
        /// <returns>True when the path exists.</returns>
        public bool Exists(string path)
        {
            return _client.Exists(path);
        }

        /// <summary>Disconnects and disposes the client.</summary>
        public void Dispose()
        {
            _client.Disconnect();
            _client.Dispose();
        }

        private static string Combine(string directory, string name)
        {
            if (directory.EndsWith("/", StringComparison.Ordinal))
            {
                return directory + name;
            }

            return directory + "/" + name;
        }

        private static string GetParent(string path)
        {
            string trimmed = path.TrimEnd('/');
            int slash = trimmed.LastIndexOf('/');
            return slash <= 0 ? "/" : trimmed.Substring(0, slash);
        }

        private static string GetName(string path)
        {
            return path.TrimEnd('/').Substring(path.TrimEnd('/').LastIndexOf('/') + 1);
        }
    }
}