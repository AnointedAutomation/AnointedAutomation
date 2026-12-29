// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Globalization;
using System.IO;
using System.Text;

namespace AnointedAutomation.ETL
{
    /// <summary>Options for reading and writing CSV.</summary>
    public sealed class CsvOptions
    {
        /// <summary>The column delimiter. Default comma.</summary>
        public char Delimiter { get; set; } = ',';

        /// <summary>The line ending used by the writer and expected by the reader. Default <c>"\r\n"</c> (RFC 4180).</summary>
        public string LineEnding { get; set; } = "\r\n";

        /// <summary>The encoding used to open streams. Default UTF-8 without BOM.</summary>
        public Encoding Encoding { get; set; } = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

        /// <summary>True to reject rows whose cell count does not match the header column count. Default true.</summary>
        public bool StrictRowWidth { get; set; } = true;

        /// <summary>True to trim whitespace from cells. Default false: whitespace is preserved exactly.</summary>
        public bool TrimValues { get; set; }

        /// <summary>True to skip a leading UTF-8 byte order mark when reading. Default true.</summary>
        public bool DetectBom { get; set; } = true;

        /// <summary>When set, rows whose cell count differs from this are rejected during a strict read.</summary>
        public int? ExpectedCellCount { get; set; }

        /// <summary>True to prefix fields that start with a formula character (<c>=</c>, <c>+</c>, <c>-</c>, <c>@</c>) with an apostrophe
        /// so spreadsheets do not evaluate them. Opt-in only: machine-import data is never silently altered. Default false.</summary>
        public bool SpreadsheetSafe { get; set; }

        /// <summary>When set, a cell equal to this text reads as null and null is written as this text. Used by the record adapters. Default null (empty string for null).</summary>
        public string? NullSentinel { get; set; }

        /// <summary>True to read an empty cell as null. Used by the record adapters. Default false.</summary>
        public bool EmptyStringIsNull { get; set; }

        /// <summary>True to mark a missing column as absent; false to mark it null. Used by the record adapters. Default true.</summary>
        public bool DistinguishAbsentAsMissingColumn { get; set; } = true;

        /// <summary>True to treat the first CSV record as the header and write a header on targets. Used by the record adapters. Default true.</summary>
        public bool IncludeHeader { get; set; } = true;
    }
}
