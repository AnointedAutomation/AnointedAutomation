// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace AnointedAutomation.ETL.Cli
{
    /// <summary>Persists migration schedules in an access-restricted directory.</summary>
    public interface IScheduleStore
    {
        /// <summary>Deletes a schedule.</summary>
        /// <param name="scheduleId">The schedule id.</param>
        void Delete(string scheduleId);

        /// <summary>Lists all schedule ids.</summary>
        /// <returns>The schedule ids.</returns>
        string[] List();

        /// <summary>Loads a schedule by id.</summary>
        /// <param name="scheduleId">The schedule id.</param>
        /// <returns>The schedule, or null.</returns>
        MigrationSchedule? Load(string scheduleId);

        /// <summary>Saves a schedule.</summary>
        /// <param name="schedule">The schedule.</param>
        void Save(MigrationSchedule schedule);
    }

    /// <summary>File-backed schedule store.</summary>
    public sealed class FileScheduleStore : IScheduleStore
    {
        private readonly string directory;

        /// <summary>Creates a store.</summary>
        /// <param name="directory">The storage directory.</param>
        public FileScheduleStore(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory))
            {
                throw new ArgumentException("The storage directory is required.", nameof(directory));
            }

            this.directory = directory;
            Directory.CreateDirectory(this.directory);
        }

        /// <inheritdoc />
        public void Delete(string scheduleId)
        {
            if (string.IsNullOrWhiteSpace(scheduleId))
            {
                throw new ArgumentException("The schedule id is required.", nameof(scheduleId));
            }

            string path = Path.Combine(this.directory, scheduleId + ".schedule.json");
            if (File.Exists(path))
            {
                File.Delete(path);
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
            foreach (string file in Directory.GetFiles(this.directory, "*.schedule.json"))
            {
                ids.Add(Path.GetFileNameWithoutExtension(Path.GetFileNameWithoutExtension(file)));
            }

            return ids.ToArray();
        }

        /// <inheritdoc />
        public MigrationSchedule? Load(string scheduleId)
        {
            if (string.IsNullOrWhiteSpace(scheduleId))
            {
                throw new ArgumentException("The schedule id is required.", nameof(scheduleId));
            }

            string path = Path.Combine(this.directory, scheduleId + ".schedule.json");
            if (!File.Exists(path))
            {
                return null;
            }

            string json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<MigrationSchedule>(json);
        }

        /// <inheritdoc />
        public void Save(MigrationSchedule schedule)
        {
            if (schedule == null)
            {
                throw new ArgumentNullException(nameof(schedule));
            }

            if (string.IsNullOrWhiteSpace(schedule.ScheduleId))
            {
                throw new ArgumentException("The schedule id is required.", nameof(schedule));
            }

            string path = Path.Combine(this.directory, schedule.ScheduleId + ".schedule.json");
            string json = JsonSerializer.Serialize(schedule, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(path, json);
        }
    }
}
