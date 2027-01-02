// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL.Cli
{
    /// <summary>Persists migration jobs in an access-restricted directory.</summary>
    public interface IJobStore
    {
        /// <summary>Clears a cancellation request for the run.</summary>
        /// <param name="runId">The run id.</param>
        void ClearCancel(string runId);

        /// <summary>Returns true when a cancellation was requested for the run.</summary>
        /// <param name="runId">The run id.</param>
        /// <returns>True when cancellation was requested.</returns>
        bool IsCancelRequested(string runId);

        /// <summary>Lists all run ids.</summary>
        /// <returns>The run ids.</returns>
        string[] List();

        /// <summary>Loads a job by run id.</summary>
        /// <param name="runId">The run id.</param>
        /// <returns>The job, or null.</returns>
        MigrationJob? Load(string runId);

        /// <summary>Requests cancellation of a running job from any process.</summary>
        /// <param name="runId">The run id.</param>
        void RequestCancel(string runId);

        /// <summary>Saves a job.</summary>
        /// <param name="job">The job.</param>
        void Save(MigrationJob job);
    }

    /// <summary>File-backed job store.</summary>
    public sealed class FileJobStore : IJobStore
    {

        private const string AaDuplicateLiteral1 = ".cancel";
        private readonly string directory;

        /// <summary>Creates a store.</summary>
        /// <param name="directory">The storage directory.</param>
        public FileJobStore(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory))
            {
                throw new ArgumentException("The storage directory is required.", nameof(directory));
            }

            this.directory = directory;
            Directory.CreateDirectory(this.directory);

            try
            {
                if (!OperatingSystem.IsWindows())
                {
                    File.SetUnixFileMode(this.directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
                }
            }
            catch (IOException ex)
            {
                LogMessage.Warning("FileJobStore: could not set directory mode.", ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                LogMessage.Warning("FileJobStore: could not set directory mode.", ex);
            }
        }

        /// <inheritdoc />
        public void ClearCancel(string runId)
        {
            RunId.Validate(runId);
            runId = Path.GetFileName(runId);
            string path = Path.Combine(this.directory, runId + AaDuplicateLiteral1);
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (IOException ex)
            {
                LogMessage.Warning("FileJobStore: could not clear the cancel request.", ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                LogMessage.Warning("FileJobStore: could not clear the cancel request.", ex);
            }
        }

        /// <inheritdoc />
        public bool IsCancelRequested(string runId)
        {
            RunId.Validate(runId);
            runId = Path.GetFileName(runId);
            string path = Path.Combine(this.directory, runId + AaDuplicateLiteral1);
            return File.Exists(path);
        }

        /// <inheritdoc />
        public string[] List()
        {
            if (!Directory.Exists(this.directory))
            {
                return Array.Empty<string>();
            }

            List<string> ids = new List<string>();
            foreach (string file in Directory.GetFiles(this.directory, "*.json"))
            {
                ids.Add(Path.GetFileNameWithoutExtension(file));
            }

            return ids.ToArray();
        }

        /// <inheritdoc />
        public MigrationJob? Load(string runId)
        {
            RunId.Validate(runId);
            runId = Path.GetFileName(runId);
            string path = Path.Combine(this.directory, runId + ".json");
            if (!File.Exists(path))
            {
                return null;
            }

            string json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<MigrationJob>(json);
        }

        /// <inheritdoc />
        public void RequestCancel(string runId)
        {
            RunId.Validate(runId);
            runId = Path.GetFileName(runId);
            string path = Path.Combine(this.directory, runId + AaDuplicateLiteral1);
            WriteRestricted(path, DateTimeOffset.UtcNow.ToString("O", System.Globalization.CultureInfo.InvariantCulture));
        }

        /// <inheritdoc />
        public void Save(MigrationJob job)
        {
            if (job == null)
            {
                throw new ArgumentNullException(nameof(job));
            }

            RunId.Validate(job.RunId);
            string runId = Path.GetFileName(job.RunId);
            string path = Path.Combine(this.directory, runId + ".json");
            string tempPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            string json = JsonSerializer.Serialize(job, new JsonSerializerOptions { WriteIndented = true });
            WriteRestricted(tempPath, json);
            File.Move(tempPath, path, true);
        }

        private static void RestrictWindowsFile(string path)
        {
            if (!OperatingSystem.IsWindows())
            {
                return;
            }

            try
            {
                File.Encrypt(path);
            }
            catch (IOException ex)
            {
                LogMessage.Warning("FileJobStore: could not encrypt the job file on Windows.", ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                LogMessage.Warning("FileJobStore: could not encrypt the job file on Windows.", ex);
            }
            catch (PlatformNotSupportedException ex)
            {
                LogMessage.Warning("FileJobStore: file encryption is not supported on this Windows volume.", ex);
            }
        }

        private static void WriteRestricted(string path, string content)
        {
            FileStreamOptions options = new FileStreamOptions
            {
                Mode = FileMode.Create,
                Access = FileAccess.Write,
                Share = FileShare.None,
            };

            if (!OperatingSystem.IsWindows())
            {
                options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
            }

            using (FileStream stream = new FileStream(path, options))
            using (StreamWriter writer = new StreamWriter(stream, new UTF8Encoding(false)))
            {
                writer.Write(content);
            }

            if (OperatingSystem.IsWindows())
            {
                RestrictWindowsFile(path);
            }
        }
    }
}
