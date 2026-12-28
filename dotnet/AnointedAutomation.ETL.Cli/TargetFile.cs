// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json.Nodes;

namespace AnointedAutomation.ETL.Cli
{
    /// <summary>
    /// A file-backed target document. Existing lines without a usable key or with a duplicate key are kept as they are.
    /// </summary>
    internal sealed class TargetFile
    {
        private readonly string keyField;
        private readonly Dictionary<string, int> keyIndexes = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly List<string> rawLines = new List<string>();
        private readonly List<JsonObject?> records = new List<JsonObject?>();

        private TargetFile(string keyField)
        {
            this.keyField = keyField;
        }

        /// <summary>Applies a record in insert or upsert mode.</summary>
        /// <param name="mode">The write mode.</param>
        /// <param name="record">The record.</param>
        /// <returns>The outcome.</returns>
        public ApplyOutcome Apply(string mode, JsonObject record)
        {
            if (!record.ContainsKey(this.keyField))
            {
                return ApplyOutcome.Rejected;
            }

            JsonNode? keyNode = record[this.keyField];
            if (keyNode == null)
            {
                return ApplyOutcome.Rejected;
            }

            string key = keyNode.ToString();
            int index;
            if (this.keyIndexes.TryGetValue(key, out index))
            {
                if (string.Equals(mode, "upsert", StringComparison.Ordinal))
                {
                    this.records[index] = record;
                    return ApplyOutcome.Written;
                }

                return ApplyOutcome.Skipped;
            }

            this.keyIndexes.Add(key, this.records.Count);
            this.records.Add(record);
            this.rawLines.Add(record.ToJsonString());
            return ApplyOutcome.Written;
        }

        /// <summary>Loads a target file, keeping every existing line.</summary>
        /// <param name="path">The target path.</param>
        /// <param name="keyField">The target key field.</param>
        /// <returns>The target document.</returns>
        public static TargetFile Load(string path, string keyField)
        {
            TargetFile file = new TargetFile(keyField);
            if (!File.Exists(path))
            {
                return file;
            }

            string[] lines = File.ReadAllLines(path);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                file.AddLine(line);
            }

            return file;
        }

        /// <summary>Writes the target atomically, preserving every existing line.</summary>
        /// <param name="path">The target path.</param>
        public void Save(string path)
        {
            string? directory = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            using (StreamWriter writer = new StreamWriter(temp, false, new UTF8Encoding(false)))
            {
                for (int i = 0; i < this.records.Count; i++)
                {
                    JsonObject? item = this.records[i];
                    if (item == null)
                    {
                        writer.WriteLine(this.rawLines[i]);
                    }
                    else
                    {
                        writer.WriteLine(item.ToJsonString());
                    }
                }
            }

            File.Move(temp, path, true);
        }

        /// <summary>Gets a stored record by key.</summary>
        /// <param name="key">The target key.</param>
        /// <param name="record">The record when found.</param>
        /// <returns>True when the key exists.</returns>
        public bool TryGet(string key, out JsonObject? record)
        {
            int index;
            if (this.keyIndexes.TryGetValue(key, out index))
            {
                record = this.records[index];
                return record != null;
            }

            record = null;
            return false;
        }

        private void AddLine(string line)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                this.records.Add(null);
                this.rawLines.Add(line);
                return;
            }

            JsonNode? node = JsonNode.Parse(line);
            JsonObject? item = node as JsonObject;
            if (item == null)
            {
                this.records.Add(null);
                this.rawLines.Add(line);
                return;
            }

            JsonNode? keyNode = item[this.keyField];
            if (keyNode == null)
            {
                this.records.Add(null);
                this.rawLines.Add(line);
                return;
            }

            string key = keyNode.ToString();
            if (this.keyIndexes.ContainsKey(key))
            {
                this.records.Add(null);
                this.rawLines.Add(line);
                return;
            }

            this.keyIndexes.Add(key, this.records.Count);
            this.records.Add(item);
            this.rawLines.Add(line);
        }
    }
}
