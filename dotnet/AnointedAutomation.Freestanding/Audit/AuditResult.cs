// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Freestanding.Audit
{
    /// <summary>
    /// The machine-readable result of auditing one freestanding image.
    /// </summary>
    public sealed class AuditResult
    {
        /// <summary>
        /// Creates an audit result.
        /// </summary>
        /// <param name="imageSha256">The SHA-256 hex digest of the flat image bytes.</param>
        /// <param name="elfSha256">The SHA-256 hex digest of the ELF bytes.</param>
        /// <param name="verdict">The verdict: pass or fail.</param>
        /// <param name="symbols">The audited symbols ordered by address.</param>
        /// <param name="objects">The audited objects.</param>
        /// <param name="findings">The findings.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when an argument is empty or invalid.</exception>
        public AuditResult(string imageSha256, string elfSha256, string verdict, IReadOnlyList<LinkMapEntry> symbols, IReadOnlyList<LinkMapObject> objects, IReadOnlyList<AuditFinding> findings)
        {
            ImageSha256 = RequireText(imageSha256, nameof(imageSha256), "The image digest must not be empty.");
            ElfSha256 = RequireText(elfSha256, nameof(elfSha256), "The ELF digest must not be empty.");
            Verdict = RequireVerdict(verdict);
            Symbols = RequireList(symbols, nameof(symbols));
            Objects = RequireList(objects, nameof(objects));
            Findings = RequireList(findings, nameof(findings));
        }

        /// <summary>The SHA-256 hex digest of the ELF bytes.</summary>
        public string ElfSha256 { get; }

        /// <summary>The findings.</summary>
        public IReadOnlyList<AuditFinding> Findings { get; }

        /// <summary>The SHA-256 hex digest of the flat image bytes.</summary>
        public string ImageSha256 { get; }

        /// <summary>The audited objects.</summary>
        public IReadOnlyList<LinkMapObject> Objects { get; }

        /// <summary>The audited symbols ordered by address.</summary>
        public IReadOnlyList<LinkMapEntry> Symbols { get; }

        /// <summary>The verdict: pass or fail.</summary>
        public string Verdict { get; }

        private static IReadOnlyList<T> RequireList<T>(IReadOnlyList<T> value, string paramName)
        {
            if (value == null)
            {
                throw new ArgumentNullException(paramName);
            }

            return value;
        }

        private static string RequireText(string value, string paramName, string message)
        {
            if (value == null)
            {
                throw new ArgumentNullException(paramName);
            }

            if (string.Equals(value, string.Empty, StringComparison.Ordinal))
            {
                throw new ArgumentException(message, paramName);
            }

            return value;
        }

        private static string RequireVerdict(string verdict)
        {
            string value = RequireText(verdict, nameof(verdict), "The verdict must not be empty.");
            if (!string.Equals(value, "pass", StringComparison.Ordinal) && !string.Equals(value, "fail", StringComparison.Ordinal))
            {
                throw new ArgumentException("The verdict must be pass or fail.", nameof(verdict));
            }

            return value;
        }
    }
}
