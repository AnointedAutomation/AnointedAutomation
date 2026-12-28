// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL.Cli
{
    /// <summary>Persists migration jobs in an access-restricted directory.</summary>
    public interface IJobStore
    {
        /// <summary>Lists all run ids.</summary>
        /// <returns>The run ids.</returns>
        string[] List();

        /// <summary>Loads a job by run id.</summary>
        /// <param name="runId">The run id.</param>
        /// <returns>The job, or null.</returns>
        MigrationJob? Load(string runId);

        /// <summary>Saves a job.</summary>
        /// <param name="job">The job.</param>
        void Save(MigrationJob job);
    }

    /// <summary>File-backed job store.</summary>
    public sealed class FileJobStore : IJobStore
    {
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
                if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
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
            MigrationEngine.ValidateRunId(runId);
            string path = Path.Combine(this.directory, runId + ".json");
            if (!File.Exists(path))
            {
                return null;
            }

            string json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<MigrationJob>(json);
        }

        /// <inheritdoc />
        public void Save(MigrationJob job)
        {
            if (job == null)
            {
                throw new ArgumentNullException(nameof(job));
            }

            MigrationEngine.ValidateRunId(job.RunId);
            string path = Path.Combine(this.directory, job.RunId + ".json");
            string tempPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            string json = JsonSerializer.Serialize(job, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(tempPath, json);

            try
            {
                if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
                {
                    File.SetUnixFileMode(tempPath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
                }
            }
            catch (IOException ex)
            {
                LogMessage.Warning("FileJobStore: could not set file mode.", ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                LogMessage.Warning("FileJobStore: could not set file mode.", ex);
            }

            File.Move(tempPath, path, true);
        }

        private static void ValidateRunId(string runId, string paramName)
        {
            if (string.IsNullOrWhiteSpace(runId))
            {
                throw new ArgumentException("The run id is required.", paramName);
            }
