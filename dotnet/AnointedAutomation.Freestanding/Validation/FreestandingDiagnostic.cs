// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Freestanding.Validation
{
    /// <summary>
    /// A diagnostic reported by the freestanding validator.
    /// </summary>
    public sealed class FreestandingDiagnostic
    {
        /// <summary>
        /// Creates a diagnostic.
        /// </summary>
        public FreestandingDiagnostic(string id, string message, string filePath, int line, int column)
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
        }

        /// <summary>The 1-based column number.</summary>
        public int Column { get; }

        /// <summary>The source file path.</summary>
        public string FilePath { get; }

        /// <summary>The diagnostic id.</summary>
        public string Id { get; }

        /// <summary>The 1-based line number.</summary>
        public int Line { get; }

        /// <summary>The diagnostic message.</summary>
        public string Message { get; }
    }
}
