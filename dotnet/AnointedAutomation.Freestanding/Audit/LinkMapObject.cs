// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Freestanding.Audit
{
    /// <summary>
    /// One object provenance record from a freestanding link map.
    /// </summary>
    public sealed class LinkMapObject
    {
        /// <summary>
        /// Creates an object provenance record.
        /// </summary>
        /// <param name="file">The object file path.</param>
        /// <param name="sha256">The SHA-256 hex digest of the object file bytes.</param>
        /// <param name="allowedSymbols">The symbol names allowed from this object.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when an argument is empty.</exception>
        public LinkMapObject(string file, string sha256, IReadOnlyList<string> allowedSymbols)
        {
            if (file == null)
            {
                throw new ArgumentNullException(nameof(file));
            }

            if (string.Equals(file, string.Empty, StringComparison.Ordinal))
            {
                throw new ArgumentException("The object file must not be empty.", nameof(file));
            }

            if (sha256 == null)
            {
                throw new ArgumentNullException(nameof(sha256));
            }

            if (string.Equals(sha256, string.Empty, StringComparison.Ordinal))
            {
                throw new ArgumentException("The object hash must not be empty.", nameof(sha256));
            }

            if (allowedSymbols == null)
            {
                throw new ArgumentNullException(nameof(allowedSymbols));
            }

            File = file;
            Sha256 = sha256;
            AllowedSymbols = allowedSymbols;
        }

        /// <summary>The symbol names allowed from this object.</summary>
        public IReadOnlyList<string> AllowedSymbols { get; }

        /// <summary>The object file path.</summary>
        public string File { get; }

        /// <summary>The SHA-256 hex digest of the object file bytes.</summary>
        public string Sha256 { get; }
    }
}
