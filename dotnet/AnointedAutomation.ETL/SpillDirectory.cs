// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL
{

    /// <summary>A protected local spill directory owned by one run; deleted on dispose, including after cancellation.</summary>
    internal sealed class SpillDirectory : IDisposable
    {
        private bool disposed;
        private readonly string directoryPath;

        public SpillDirectory(string? rootDirectory)
        {
            string parent = rootDirectory == null ? Path.GetTempPath() : Path.GetFullPath(rootDirectory);
            Directory.CreateDirectory(parent);
            directoryPath = Path.Combine(parent, "anointed-etl-" + Guid.NewGuid().ToString("N"));
            if (OperatingSystem.IsWindows())
            {
                Directory.CreateDirectory(directoryPath);
            }
            else
            {
                Directory.CreateDirectory(directoryPath, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            }
        }

        public string DirectoryPath
        {
            get { return directoryPath; }
        }

        public int FilesCreated { get; private set; }

        public string NewFilePath(string prefix)
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(SpillDirectory));
            }

            FilesCreated++;
            return Path.Combine(directoryPath, prefix + "-" + FilesCreated.ToString(CultureInfo.InvariantCulture) + ".jsonl");
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            try
            {
                if (Directory.Exists(directoryPath))
                {
                    Directory.Delete(directoryPath, true);
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                LogMessage.Warning("Could not clean up the transformation spill directory: " + ex.GetType().Name + ": " + ex.Message, ("spillDirectory", directoryPath));
            }
        }
    }
}
