// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// Reads the data inventory every framework reuses. A checkout declares the fields it handles in a
    /// <c>data-inventory.yaml</c> or <c>personal-data-inventory.yaml</c>; each YAML list item is one field with its
    /// purpose, retention period and (for GDPR) lawful basis.
    /// </summary>
    internal static class DataInventoryParser
    {
        /// <summary>
        /// The file names a checkout may declare its data inventory in.
        /// </summary>
        public static readonly string[] InventoryFileNames =
        {
            "data-inventory.yaml", "data-inventory.yml", "personal-data-inventory.yaml", "personal-data-inventory.yml"
        };

        /// <summary>
        /// Reads every inventory entry from the scanned files.
        /// </summary>
        /// <param name="files">The scanned files.</param>
        /// <returns>The entries, in file order.</returns>
        public static List<PersonalDataEntry> Parse(IReadOnlyList<ScannedFile> files)
        {
            List<PersonalDataEntry> entries = new List<PersonalDataEntry>();
            foreach (ScannedFile file in files)
            {
                if (!IsInventoryFile(file.Path))
                {
                    continue;
                }

                PersonalDataEntry? current = null;
                string[] lines = file.Text.Split('\n');
                for (int i = 0; i < lines.Length; i++)
                {
                    string trimmed = lines[i].Trim();
                    if (trimmed.Length == 0 || trimmed.StartsWith("#", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    string item = trimmed;
                    if (trimmed.StartsWith("- ", StringComparison.Ordinal))
                    {
                        if (current != null)
                        {
                            entries.Add(current);
                        }

                        current = new PersonalDataEntry { FilePath = file.Path, line = i + 1 };
                        item = trimmed.Substring(2).Trim();
                    }

                    if (current != null)
                    {
                        ApplyField(current, item);
                    }
                }

                if (current != null)
                {
                    entries.Add(current);
                }
            }

            return entries;
        }

        /// <summary>
        /// Tells whether a path names a data inventory file.
        /// </summary>
        /// <param name="path">The repository relative path.</param>
        /// <returns>True when the file name is one of the inventory names.</returns>
        public static bool IsInventoryFile(string path)
        {
            string name = Path.GetFileName(path);
            foreach (string candidate in InventoryFileNames)
            {
                if (string.Equals(name, candidate, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Applies one <c>key: value</c> line to an inventory entry.
        /// </summary>
        /// <param name="entry">The entry being read.</param>
        /// <param name="line">The trimmed line.</param>
        private static void ApplyField(PersonalDataEntry entry, string line)
        {
            int separator = line.IndexOf(':');
            if (separator <= 0)
            {
                return;
            }

            string key = line.Substring(0, separator).Trim();
            string value = line.Substring(separator + 1).Trim().Trim('"', '\'');
            if (string.Equals(key, "field", StringComparison.OrdinalIgnoreCase))
            {
                entry.Field = value;
            }
            else if (string.Equals(key, "purpose", StringComparison.OrdinalIgnoreCase))
            {
                entry.Purpose = value;
            }
            else if (string.Equals(key, "retention", StringComparison.OrdinalIgnoreCase))
            {
                entry.Retention = value;
            }
            else if (string.Equals(key, "lawfulBasis", StringComparison.OrdinalIgnoreCase)
                || string.Equals(key, "lawful-basis", StringComparison.OrdinalIgnoreCase)
                || string.Equals(key, "lawful_basis", StringComparison.OrdinalIgnoreCase))
            {
                entry.LawfulBasis = value;
            }
        }
    }
}
