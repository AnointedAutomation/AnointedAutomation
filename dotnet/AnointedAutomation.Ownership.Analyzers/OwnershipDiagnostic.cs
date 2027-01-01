// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Ownership
{
    /// <summary>
    /// An ownership diagnostic.
    /// </summary>
    public sealed class OwnershipDiagnostic
    {
        /// <summary>Creates the diagnostic.</summary>
        public OwnershipDiagnostic(string id, string message, string filePath, int line, int column, bool wasSuppressed)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }

            if (message == null)
            {
                throw new ArgumentNullException(nameof(message));
            }

            if (filePath == null)
            {
                throw new ArgumentNullException(nameof(filePath));
            }

            Id = id;
            Message = message;
            FilePath = filePath;
            Line = line;
            Column = column;
            WasSuppressed = wasSuppressed;
        }

        /// <summary>The 1-based column.</summary>
        public int Column { get; }

        /// <summary>The file path.</summary>
        public string FilePath { get; }

        /// <summary>The diagnostic id (AA10xx).</summary>
        public string Id { get; }

        /// <summary>The 1-based line.</summary>
        public int Line { get; }

        /// <summary>The message.</summary>
        public string Message { get; }

        /// <summary>Whether the diagnostic was suppressed.</summary>
        public bool WasSuppressed { get; }
    }
}
