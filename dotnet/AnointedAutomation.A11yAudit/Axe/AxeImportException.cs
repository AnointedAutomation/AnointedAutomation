// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.A11yAudit.Axe
{
    /// <summary>
    /// An axe-core results file this kit cannot read: the text is not JSON, or it is JSON but not a result object or an
    /// array of them with the fields the import needs. The message names the file and, when the JSON reader knows it, the
    /// line and byte of the problem, so a caller can fix the file instead of guessing.
    /// </summary>
    public sealed class AxeImportException : FormatException
    {
        /// <summary>Creates the exception.</summary>
        /// <param name="message">What is wrong with the file, for the user.</param>
        public AxeImportException(string message)
            : base(message)
        {
        }

        /// <summary>Creates the exception and keeps the JSON reader's error.</summary>
        /// <param name="message">What is wrong with the file, for the user.</param>
        /// <param name="innerException">The error the JSON reader raised.</param>
        public AxeImportException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
