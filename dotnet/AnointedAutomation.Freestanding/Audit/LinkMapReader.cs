// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace AnointedAutomation.Freestanding.Audit
{
    /// <summary>
    /// Reads a freestanding link map file.
    /// </summary>
    public static class LinkMapReader
    {
        /// <summary>
        /// Reads and parses a link map.
        /// </summary>
        /// <param name="mapPath">The link map path.</param>
        /// <returns>The parsed link map.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mapPath is null.</exception>
        /// <exception cref="ArgumentException">Thrown when mapPath is empty or the map is malformed.</exception>
        public static LinkMap Read(string mapPath)
        {
            if (mapPath == null)
            {
                throw new ArgumentNullException(nameof(mapPath));
            }

            if (string.Equals(mapPath, string.Empty, StringComparison.Ordinal))
            {
                throw new ArgumentException("The map path must not be empty.", nameof(mapPath));
            }

            string[] lines = File.ReadAllLines(mapPath);
            List<LinkMapObject> objects = new List<LinkMapObject>();
            List<LinkMapEntry> entries = new List<LinkMapEntry>();
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.Equals(line, string.Empty, StringComparison.Ordinal))
                {
                    continue;
                }

                if (line.StartsWith("# allowed-objects ", StringComparison.Ordinal))
                {
                    ParseAllowedObjectsLine(line, objects);
                    continue;
                }

                if (line[0] == '#')
                {
                    continue;
                }

                entries.Add(ParseEntryLine(line));
            }

            return new LinkMap(objects, entries);
        }

        private static void ParseAllowedObjectRecord(string record, List<LinkMapObject> objects)
        {
            int equals = record.IndexOf('=');
            if (equals <= 0)
            {
                throw new ArgumentException("The allowed-objects record is malformed: '" + record + "'.", nameof(record));
            }

            string file = record.Substring(0, equals);
            string rest = record.Substring(equals + 1);
            int hashSeparator = rest.IndexOf(':');
            if (hashSeparator < 0)
            {
                throw new ArgumentException("The allowed-objects record is missing a hash: '" + record + "'.", nameof(record));
            }

            string sha256 = rest.Substring(0, hashSeparator);
            string symbolsText = rest.Substring(hashSeparator + 1);
            List<string> symbols = new List<string>();
            if (!string.Equals(symbolsText, string.Empty, StringComparison.Ordinal))
            {
                string[] parts = symbolsText.Split(';', StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < parts.Length; i++)
                {
                    symbols.Add(parts[i]);
                }
            }

            objects.Add(new LinkMapObject(file, sha256, symbols));
        }

        private static void ParseAllowedObjectsLine(string line, List<LinkMapObject> objects)
        {
            string payload = line.Substring("# allowed-objects ".Length);
            string[] records = payload.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < records.Length; i++)
            {
                ParseAllowedObjectRecord(records[i], objects);
            }
        }

        private static LinkMapEntry ParseEntryLine(string line)
        {
            string[] parts = line.Split('|');
            if (parts.Length != 5)
            {
                throw new ArgumentException("The map entry must have 5 fields: '" + line + "'.", nameof(line));
            }

            string name = parts[0].Trim();
            ulong address = ParseHex(parts[1].Trim(), "address", line);
            ulong size = ParseHex(parts[2].Trim(), "size", line);
            string section = parts[3].Trim();
            string provenance = parts[4].Trim();
            return new LinkMapEntry(name, address, size, section, provenance);
        }

        private static ulong ParseHex(string text, string field, string line)
        {
            string value = text;
            if (value.StartsWith("0x", StringComparison.Ordinal))
            {
                value = value.Substring(2);
            }

            ulong parsed;
            bool ok = ulong.TryParse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out parsed);
            if (!ok)
            {
                throw new ArgumentException("The map entry field '" + field + "' is not hex: '" + line + "'.", nameof(line));
            }

            return parsed;
        }
    }
}
