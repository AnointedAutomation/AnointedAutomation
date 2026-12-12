// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.AiUseGuard.Audit
{
    /// <summary>
    /// Turns one <see cref="RedactionResult"/> and the text it came from into audit entries: one per masked value with
    /// an HMAC of it, then one summary with the count per category. The redactor stays pure and never sees the key or
    /// the clock; this auditor is the only place that hashes or dates an entry, so the proof of what was masked can be
    /// written without the masked value ever leaving the prompt.
    /// </summary>
    public sealed class RedactionAuditor
    {
        private static readonly LogSource Log = LogMessage.For<RedactionAuditor>();

        private readonly IRedactionAuditSink _sink;
        private readonly byte[] _hmacKey;
        private readonly TimeProvider _clock;

        /// <summary>Creates an auditor.</summary>
        /// <param name="sink">The sink that receives every entry. Not null.</param>
        /// <param name="hmacKey">
        /// The secret key of every value hash. At least 32 bytes, from a key store, never a literal in the code; the
        /// key is copied, so the caller may clear its array afterwards. There is no default key.
        /// </param>
        /// <param name="clock">The clock the entries are dated from, read once per call. Not null.</param>
        /// <exception cref="ArgumentNullException"><paramref name="sink"/>, <paramref name="hmacKey"/> or <paramref name="clock"/> is null.</exception>
        /// <exception cref="ArgumentException">The key is shorter than 32 bytes.</exception>
        public RedactionAuditor(IRedactionAuditSink sink, byte[] hmacKey, TimeProvider clock)
        {
            if (sink == null)
            {
                throw new ArgumentNullException(nameof(sink));
            }
            if (hmacKey == null)
            {
                throw new ArgumentException("The audit HMAC key must be at least 32 bytes.", nameof(hmacKey));
            }
            if (hmacKey.Length < 32)
            {
                throw new ArgumentException("The audit HMAC key must be at least 32 bytes.", nameof(hmacKey));
            }
            if (clock == null)
            {
                throw new ArgumentNullException(nameof(clock));
            }

            _sink = sink;
            _hmacKey = (byte[])hmacKey.Clone();
            _clock = clock;
        }

        /// <summary>
        /// Writes the audit entries of one redaction: a detection entry per masked value, in document order, then a
        /// summary entry with the count per category. Every entry of the call carries one timestamp and the caller's
        /// correlation id. No entry holds the original text, a value or the token map.
        /// </summary>
        /// <param name="result">The result the redactor gave for <paramref name="originalText"/>. Not null.</param>
        /// <param name="originalText">The text that was redacted, to slice each masked value from. Not null.</param>
        /// <param name="correlationId">The caller's id for the call. Not null or blank.</param>
        /// <param name="ct">Cancels the writes.</param>
        /// <returns>A task that completes when the summary has been written.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="result"/> or <paramref name="originalText"/> is null.</exception>
        /// <exception cref="ArgumentException">
        /// The correlation id is blank, a span lies outside the original text, or the result was made from another text.
        /// </exception>
        public async Task RecordAsync(RedactionResult result, string originalText, string correlationId, CancellationToken ct)
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }
            if (originalText == null)
            {
                throw new ArgumentNullException(nameof(originalText));
            }
            if (string.IsNullOrWhiteSpace(correlationId))
            {
                throw new ArgumentException("An audit record needs the correlation id of the call.", nameof(correlationId));
            }

            DateTimeOffset timestamp = _clock.GetUtcNow();
            Dictionary<RedactionCategory, int> counts = new Dictionary<RedactionCategory, int>();
            IReadOnlyList<RedactionMatch> matches = result.Matches;
            for (int i = 0; i < matches.Count; i++)
            {
                RedactionMatch match = matches[i];
                if (match.start > originalText.Length || match.length > originalText.Length - match.start)
                {
                    throw new ArgumentException("The audit result spans a value outside the original text.", nameof(result));
                }

                string value = originalText.Substring(match.start, match.length);
                if (!string.Equals(value, match.Value, StringComparison.Ordinal))
                {
                    throw new ArgumentException("The audit result was made from another text; pass the text it masked.", nameof(originalText));
                }

                AuditEntry entry = new AuditEntry(
                    timestamp,
                    correlationId,
                    match.category,
                    match.DetectorId,
                    match.start,
                    match.length,
                    Hash(value));
                await _sink.WriteAsync(entry, ct).ConfigureAwait(false);

                int seen;
                if (counts.TryGetValue(match.category, out seen))
                {
                    counts[match.category] = seen + 1;
                }
                else
                {
                    counts.Add(match.category, 1);
                }
            }

            AuditEntry summary = new AuditEntry(timestamp, correlationId, counts, result.blocked);
            await _sink.WriteAsync(summary, ct).ConfigureAwait(false);
        }

        /// <summary>Hashes one masked value with the caller's key, so an entry proves the value without holding it.</summary>
        /// <param name="value">The masked value; never stored or logged.</param>
        /// <returns>The HMAC-SHA256 of the value, lower-case hex.</returns>
        private string Hash(string value)
        {
            byte[] hash = HMACSHA256.HashData(_hmacKey, Encoding.UTF8.GetBytes(value));
            return Convert.ToHexString(hash).ToLowerInvariant();
        }
    }
}
