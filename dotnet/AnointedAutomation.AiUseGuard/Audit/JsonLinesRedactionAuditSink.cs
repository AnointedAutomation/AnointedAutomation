// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;

namespace AnointedAutomation.AiUseGuard.Audit
{
    /// <summary>
    /// Appends each audit entry to a file as one JSON object per line, so the log is a stream a person can read and a
    /// program can add to without reading the whole file. The keys and their order are fixed, and the entry holds a
    /// salted hash, never the value.
    /// </summary>
    public sealed class JsonLinesRedactionAuditSink : IRedactionAuditSink
    {
        private readonly string _path;

        /// <summary>Creates a sink that writes to a file.</summary>
        /// <param name="path">The file to append to. Not null or blank; the file is created on the first write.</param>
        /// <exception cref="ArgumentException">The path is blank.</exception>
        public JsonLinesRedactionAuditSink(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("A JSON Lines audit sink needs a file path.", nameof(path));
            }

            _path = path;
        }

        /// <summary>Appends one entry as one JSON line.</summary>
        /// <param name="entry">The entry to write. Not null.</param>
        /// <exception cref="ArgumentNullException"><paramref name="entry"/> is null.</exception>
        public void Write(RedactionAuditEntry entry)
        {
            if (entry == null)
            {
                throw new ArgumentNullException(nameof(entry));
            }

            string line;
            using (MemoryStream stream = new MemoryStream())
            {
                using (Utf8JsonWriter json = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = false }))
                {
                    json.WriteStartObject();
                    json.WriteString("occurredAt", entry.occurredAt.ToString("O", CultureInfo.InvariantCulture));
                    json.WriteString("detectorId", entry.DetectorId);
                    json.WriteString("category", entry.category.ToString());
                    json.WriteNumber("start", entry.start);
                    json.WriteNumber("length", entry.length);
                    json.WriteString("valueHash", entry.ValueHash);
                    json.WriteEndObject();
                }

                line = Encoding.UTF8.GetString(stream.ToArray());
            }

            File.AppendAllText(_path, line + "\n", new UTF8Encoding(false));
        }
    }
}
