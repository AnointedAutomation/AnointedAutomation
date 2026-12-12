// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AiUseGuard
{
    /// <summary>
    /// What one redaction produced: the prompt with its values masked, the matches that were masked, the audit entries
    /// they wrote and, for the placeholder style, the token-to-value map. The map holds raw values and is for the caller
    /// only; never log it.
    /// </summary>
    public sealed class RedactionResult
    {
        private readonly List<RedactionMatch> _matches;
        private readonly List<RedactionAuditEntry> _auditEntries;
        private readonly Dictionary<string, string> _placeholders;

        /// <summary>Creates a result.</summary>
        /// <param name="redactedText">The prompt with its values masked. Not null; may be empty.</param>
        /// <param name="matches">The matches that were masked, in document order. Not null; may be empty.</param>
        /// <param name="auditEntries">The audit entries the redaction wrote. Not null; may be empty.</param>
        /// <param name="placeholders">The token-to-value map; empty unless the style is <see cref="RedactionMaskStyle.Placeholder"/>. Not null.</param>
        /// <exception cref="ArgumentException">A list or the map is null.</exception>
        public RedactionResult(
            string redactedText,
            IReadOnlyList<RedactionMatch> matches,
            IReadOnlyList<RedactionAuditEntry> auditEntries,
            IReadOnlyDictionary<string, string> placeholders)
        {
            if (redactedText == null)
            {
                throw new ArgumentException("A result needs the redacted text.", nameof(redactedText));
            }
            if (matches == null)
            {
                throw new ArgumentException("A result needs its matches; use an empty one for none.", nameof(matches));
            }
            if (auditEntries == null)
            {
                throw new ArgumentException("A result needs its audit entries; use an empty one for none.", nameof(auditEntries));
            }
            if (placeholders == null)
            {
                throw new ArgumentException("A result needs its placeholder map; use an empty one for none.", nameof(placeholders));
            }

            RedactedText = redactedText;
            _matches = new List<RedactionMatch>(matches);
            _auditEntries = new List<RedactionAuditEntry>(auditEntries);
            _placeholders = new Dictionary<string, string>(placeholders, StringComparer.Ordinal);
        }

        /// <summary>The prompt with its values masked.</summary>
        public string RedactedText { get; }

        /// <summary>The matches that were masked, in document order.</summary>
        public IReadOnlyList<RedactionMatch> Matches { get { return _matches.AsReadOnly(); } }

        /// <summary>The audit entries the redaction wrote.</summary>
        public IReadOnlyList<RedactionAuditEntry> AuditEntries { get { return _auditEntries.AsReadOnly(); } }

        /// <summary>The token-to-value map, empty unless the style is <see cref="RedactionMaskStyle.Placeholder"/>.</summary>
        public IReadOnlyDictionary<string, string> Placeholders { get { return _placeholders; } }
    }
}
