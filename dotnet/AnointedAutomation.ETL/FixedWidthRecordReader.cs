// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace AnointedAutomation.ETL
{
    /// <summary>Fixed-width record layout descriptor.</summary>
    public sealed class FixedWidthField
    {
        /// <summary>Creates a field.</summary>
        public FixedWidthField(string name, int start, int length)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("name", nameof(name));
            if (start < 0) throw new ArgumentOutOfRangeException(nameof(start));
            if (length <= 0) throw new ArgumentOutOfRangeException(nameof(length));
            Name = name; Start = start; Length = length;
        }
        /// <summary>Gets name.</summary>
        public string Name { get; }
        /// <summary>Gets start.</summary>
        public int Start { get; }
        /// <summary>Gets length.</summary>
        public int Length { get; }
    }

    /// <summary>Reads fixed-width records.</summary>
    public static class FixedWidthRecordReader
    {
        /// <summary>Reads records.</summary>
        public static IEnumerable<Dictionary<string, string>> Read(TextReader reader, IReadOnlyList<FixedWidthField> fields, int recordWidth, Encoding encoding)
        {
            if (reader == null) throw new ArgumentNullException(nameof(reader));
            if (fields == null) throw new ArgumentNullException(nameof(fields));
            if (recordWidth <= 0) throw new ArgumentOutOfRangeException(nameof(recordWidth));
            if (encoding == null) throw new ArgumentNullException(nameof(encoding));
            return ReadIterator(reader, fields, recordWidth);
        }

        private static IEnumerable<Dictionary<string, string>> ReadIterator(TextReader reader, IReadOnlyList<FixedWidthField> fields, int recordWidth)
        {
            string? line;
            while ((line = reader.ReadLine()) != null)
            {
                if (line.Length != recordWidth)
                {
                    throw new InvalidOperationException("line width mismatch: " + line.Length + " != " + recordWidth);
                }
                Dictionary<string, string> record = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (FixedWidthField f in fields)
                {
                    if (f.Start + f.Length > line.Length)
                    {
                        throw new InvalidOperationException("field out of range: " + f.Name);
                    }
                    record[f.Name] = line.Substring(f.Start, f.Length);
                }
                yield return record;
            }
        }
    }
}
