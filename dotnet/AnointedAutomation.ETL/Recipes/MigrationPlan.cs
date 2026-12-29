// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace AnointedAutomation.ETL.Recipes
{
    /// <summary>
    /// The declarative, serializable migration plan shared by the CLI and the graphical client. A plan
    /// carries no secrets and no source data; credentials are supplied by the caller's secure store.
    /// </summary>
    public sealed class MigrationPlan
    {
        private const string JsonlFormat = "jsonl";

        /// <summary>Gets or sets the allowed filesystem roots for host mode.</summary>
        public List<string> AllowedRoots { get; set; } = new List<string>();

        /// <summary>Gets or sets the batch size.</summary>
        public int BatchSize { get; set; } = 100;

        /// <summary>Gets or sets the write mode: "insert" or "upsert".</summary>
        public string Mode { get; set; } = "insert";

        /// <summary>Gets or sets the number of rows to preview.</summary>
        public int PreviewCount { get; set; } = 5;

        /// <summary>Gets or sets an optional rejected-row export path.</summary>
        public string? RejectedRowsPath { get; set; }

        /// <summary>Gets or sets the source format: "jsonl" or "json".</summary>
        public string SourceFormat { get; set; } = JsonlFormat;

        /// <summary>Gets or sets the source file path.</summary>
        public string SourcePath { get; set; } = string.Empty;

        /// <summary>Gets or sets the target format: "jsonl" (file-backed database).</summary>
        public string TargetFormat { get; set; } = JsonlFormat;

        /// <summary>Gets or sets the target key field used for idempotency.</summary>
        public string TargetKey { get; set; } = "id";

        /// <summary>Gets or sets the target path (a local database file or connection alias).</summary>
        public string TargetPath { get; set; } = string.Empty;

        /// <summary>Computes the stable plan digest.</summary>
        /// <returns>The hex digest.</returns>
        public string ComputeDigest()
        {
            string canonical = JsonSerializer.Serialize(this, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = false,
            });

            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(canonical));
                StringBuilder builder = new StringBuilder(bytes.Length * 2);
                for (int i = 0; i < bytes.Length; i++)
                {
                    builder.Append(bytes[i].ToString("x2"));
                }

                return builder.ToString();
            }
        }

        /// <summary>Loads a plan from a JSON file.</summary>
        /// <param name="path">The plan file path.</param>
        /// <returns>The plan.</returns>
        public static MigrationPlan Load(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("The plan path is required.", nameof(path));
            }

            string json = File.ReadAllText(path);
            MigrationPlan? plan = JsonSerializer.Deserialize<MigrationPlan>(json);
            if (plan == null)
            {
                throw new InvalidOperationException("The plan file is empty or invalid.");
            }

            return plan;
        }

        /// <summary>Saves the plan to a JSON file.</summary>
        /// <param name="path">The destination path.</param>
        public void Save(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("The plan path is required.", nameof(path));
            }

            string json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(path, json);
        }

        /// <summary>Validates the plan. Throws on invalid input.</summary>
        public void Validate()
        {
            this.ValidateRequired();
            this.ValidateFormats();
            this.ValidatePaths();
        }

        private void ValidateFormats()
        {
            if (!string.Equals(this.SourceFormat, JsonlFormat, StringComparison.Ordinal)
                && !string.Equals(this.SourceFormat, "json", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("SourceFormat must be jsonl or json.");
            }

            if (!string.Equals(this.TargetFormat, JsonlFormat, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("TargetFormat must be jsonl.");
            }

            if (!string.Equals(this.Mode, "insert", StringComparison.Ordinal)
                && !string.Equals(this.Mode, "upsert", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Mode must be insert or upsert.");
            }
        }

        private void ValidatePaths()
        {
            if (!File.Exists(this.SourcePath))
            {
                throw new FileNotFoundException("The source file does not exist.", this.SourcePath);
            }

            if (string.Equals(Path.GetFullPath(this.SourcePath), Path.GetFullPath(this.TargetPath), StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Source and target paths must differ.");
            }
        }

        private void ValidateRequired()
        {
            if (string.IsNullOrWhiteSpace(this.SourcePath))
            {
                throw new InvalidOperationException("SourcePath is required.");
            }

            if (string.IsNullOrWhiteSpace(this.TargetPath))
            {
                throw new InvalidOperationException("TargetPath is required.");
            }

            if (this.BatchSize <= 0)
            {
                throw new InvalidOperationException("BatchSize must be greater than zero.");
            }

            if (this.PreviewCount < 0)
            {
                throw new InvalidOperationException("PreviewCount cannot be negative.");
            }

            if (string.IsNullOrWhiteSpace(this.TargetKey))
            {
                throw new InvalidOperationException("TargetKey is required.");
            }
        }
    }
}