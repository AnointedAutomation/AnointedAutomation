// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace AnointedAutomation.AiUseGuard
{
    /// <summary>
    /// What one audit entry records: one value that was masked, or the summary of one call to the guard.
    /// <see cref="None"/> is the undetermined value (the enum convention for value 0); an entry never carries it.
    /// </summary>
    public enum AuditEntryKind
    {
        /// <summary>Not determined. A constructor rejects it.</summary>
        Unknown = 0,

        /// <summary>Not determined, the value the package used before the name <see cref="Unknown"/>; the same value 0.</summary>
        None = 0,

        /// <summary>One value was masked: its category, detector, span and hash.</summary>
        Detection = 1,

        /// <summary>The end of one call: how many values of each category were masked, and whether the call was blocked.</summary>
        Summary = 2
    }

    /// <summary>
    /// One record of a redaction: when it happened, which call it belongs to, and a salted hash of the value, never
    /// the value. A detection entry names one masked value by its category, detector and span; a summary entry counts
    /// the values of one call per category. An entry never holds the original text, a raw value or a token map, so an
    /// audit log can be stored and shared without becoming a second copy of the data it proves was removed.
    /// </summary>
    public sealed class AuditEntry
    {
        private readonly Dictionary<RedactionCategory, int> _categoryCounts;
        private readonly string? _categoryName;
        private readonly Dictionary<string, int>? _namedCounts;

        /// <summary>Creates a detection entry, for one value that was masked.</summary>
        /// <param name="timestamp">When the redaction happened, read once per call from the injected clock.</param>
        /// <param name="correlationId">The caller's id for the call. Not null or blank.</param>
        /// <param name="category">The category of the value. <see cref="RedactionCategory.None"/> is rejected.</param>
        /// <param name="detectorId">The detector that found the value. Not null or blank.</param>
        /// <param name="start">The 0-based offset in the original prompt. Not negative.</param>
        /// <param name="length">The length of the value. At least 1.</param>
        /// <param name="valueHash">The HMAC of the value, lower-case hex. Not null or blank.</param>
        /// <exception cref="ArgumentException">
        /// The correlation id, the detector id or the hash is blank, the category is <see cref="RedactionCategory.None"/>,
        /// the start is negative, or the length is below 1.
        /// </exception>
        public AuditEntry(
            DateTimeOffset timestamp,
            string correlationId,
            RedactionCategory category,
            string detectorId,
            int start,
            int length,
            string valueHash)
        {
            RequireCorrelationId(correlationId);
            if (category == RedactionCategory.None)
            {
                throw new ArgumentException("An audit entry needs a category.", nameof(category));
            }
            if (string.IsNullOrWhiteSpace(detectorId))
            {
                throw new ArgumentException("An audit entry needs the detector id.", nameof(detectorId));
            }
            if (start < 0)
            {
                throw new ArgumentException("An audit entry start is 0-based.", nameof(start));
            }
            if (length < 1)
            {
                throw new ArgumentException("An audit entry covers at least one character.", nameof(length));
            }
            if (string.IsNullOrWhiteSpace(valueHash))
            {
                throw new ArgumentException("An audit entry needs the hash of the value.", nameof(valueHash));
            }

            this.timestamp = timestamp;
            CorrelationId = correlationId;
            this.category = category;
            DetectorId = detectorId;
            this.start = start;
            this.length = length;
            ValueHash = valueHash;
            kind = AuditEntryKind.Detection;
            _categoryCounts = new Dictionary<RedactionCategory, int>();
            _categoryName = null;
            _namedCounts = null;
            blocked = null;
        }

        /// <summary>Creates the summary entry that ends one call to the guard.</summary>
        /// <param name="timestamp">When the call happened, the same instant as its detection entries.</param>
        /// <param name="correlationId">The caller's id for the call. Not null or blank.</param>
        /// <param name="categoryCounts">How many values of each category were masked. Not null; may be empty.</param>
        /// <param name="blocked">
        /// True when a detector refused the prompt instead of masking it. Pass null (or false) when it did not, so the
        /// entry leaves <c>blocked</c> out and only a refusal states it.
        /// </param>
        /// <exception cref="ArgumentException">
        /// The correlation id is blank, the counts are null, or a count is negative.
        /// </exception>
        public AuditEntry(
            DateTimeOffset timestamp,
            string correlationId,
            IReadOnlyDictionary<RedactionCategory, int> categoryCounts,
            bool? blocked)
        {
            RequireCorrelationId(correlationId);
            if (categoryCounts == null)
            {
                throw new ArgumentException("An audit summary needs its category counts; use an empty one for none.", nameof(categoryCounts));
            }

            Dictionary<RedactionCategory, int> copy = new Dictionary<RedactionCategory, int>(categoryCounts.Count);
            foreach (KeyValuePair<RedactionCategory, int> pair in categoryCounts)
            {
                if (pair.Key == RedactionCategory.None)
                {
                    throw new ArgumentException("An audit summary counts named categories only.", nameof(categoryCounts));
                }
                if (pair.Value < 0)
                {
                    throw new ArgumentException("An audit summary count is 0 or more.", nameof(categoryCounts));
                }

                copy.Add(pair.Key, pair.Value);
            }

            this.timestamp = timestamp;
            CorrelationId = correlationId;
            category = RedactionCategory.None;
            DetectorId = string.Empty;
            start = 0;
            length = 0;
            ValueHash = string.Empty;
            kind = AuditEntryKind.Summary;
            _categoryCounts = copy;
            _categoryName = null;
            _namedCounts = null;
            this.blocked = blocked.HasValue && blocked.Value ? true : (bool?)null;
        }

        /// <summary>
        /// Creates an entry with the category names and counts of the issue's model: a detection entry names one
        /// masked value by its category name, detector, span and hash; a summary entry counts the values of one call
        /// per category name. Every value is validated, so a malformed entry never reaches a sink.
        /// </summary>
        /// <param name="timestamp">When the redaction happened, read once per call from the injected clock.</param>
        /// <param name="correlationId">The caller's id for the call. Not null or blank.</param>
        /// <param name="kind">Detection for one masked value, Summary for the end of a call. Unknown is rejected.</param>
        /// <param name="category">
        /// For a detection, the category name of the value, for example <c>email</c>. Null in a summary.
        /// </param>
        /// <param name="detectorId">For a detection, the detector that found the value. Null in a summary.</param>
        /// <param name="start">For a detection, the 0-based offset of the value. Null in a summary.</param>
        /// <param name="length">For a detection, the length of the value. Null in a summary.</param>
        /// <param name="valueHash">For a detection, the hash of the value. Null in a summary.</param>
        /// <param name="categoryCounts">For a summary, how many values of each category name were masked. Null in a detection entry.</param>
        /// <exception cref="ArgumentException">
        /// The correlation id is blank, the kind is Unknown, a detection field is missing or out of range, a summary
        /// carries a detection field, or a count is negative.
        /// </exception>
        public AuditEntry(
            DateTimeOffset timestamp,
            string correlationId,
            AuditEntryKind kind,
            string? category,
            string? detectorId,
            int? start,
            int? length,
            string? valueHash,
            IReadOnlyDictionary<string, int>? categoryCounts)
        {
            RequireCorrelationId(correlationId);
            if (kind == AuditEntryKind.Unknown)
            {
                throw new ArgumentException("An audit entry needs its kind: Detection or Summary.", nameof(kind));
            }

            if (kind == AuditEntryKind.Detection)
            {
                if (string.IsNullOrWhiteSpace(category))
                {
                    throw new ArgumentException("A detection entry needs the category name of the value.", nameof(category));
                }
                if (string.IsNullOrWhiteSpace(detectorId))
                {
                    throw new ArgumentException("A detection entry needs the detector id.", nameof(detectorId));
                }
                if (!start.HasValue || start.Value < 0)
                {
                    throw new ArgumentException("A detection entry start is 0-based.", nameof(start));
                }
                if (!length.HasValue || length.Value < 1)
                {
                    throw new ArgumentException("A detection entry covers at least one character.", nameof(length));
                }
                if (string.IsNullOrWhiteSpace(valueHash))
                {
                    throw new ArgumentException("A detection entry needs the hash of the value.", nameof(valueHash));
                }
                if (categoryCounts != null)
                {
                    throw new ArgumentException("A detection entry has no category counts.", nameof(categoryCounts));
                }

                this.timestamp = timestamp;
                CorrelationId = correlationId;
                this.category = RedactionCategory.Custom;
                _categoryName = category;
                DetectorId = detectorId;
                this.start = start.Value;
                this.length = length.Value;
                ValueHash = valueHash;
                this.kind = AuditEntryKind.Detection;
                _categoryCounts = new Dictionary<RedactionCategory, int>();
                _namedCounts = null;
                blocked = null;
                return;
            }

            if (category != null || detectorId != null || start.HasValue || length.HasValue || valueHash != null)
            {
                throw new ArgumentException(
                    "A summary entry has no category, detector, span or hash.",
                    nameof(category));
            }
            if (categoryCounts == null)
            {
                throw new ArgumentException("A summary entry needs its category counts; use an empty one for none.", nameof(categoryCounts));
            }

            Dictionary<string, int> namedCounts = new Dictionary<string, int>(categoryCounts.Count, StringComparer.Ordinal);
            foreach (KeyValuePair<string, int> pair in categoryCounts)
            {
                if (string.IsNullOrWhiteSpace(pair.Key))
                {
                    throw new ArgumentException("A summary counts named categories only.", nameof(categoryCounts));
                }
                if (pair.Value < 0)
                {
                    throw new ArgumentException("A summary count is 0 or more.", nameof(categoryCounts));
                }

                namedCounts.Add(pair.Key, pair.Value);
            }

            this.timestamp = timestamp;
            CorrelationId = correlationId;
            this.category = RedactionCategory.None;
            _categoryName = null;
            DetectorId = string.Empty;
            this.start = 0;
            this.length = 0;
            ValueHash = string.Empty;
            this.kind = AuditEntryKind.Summary;
            _categoryCounts = new Dictionary<RedactionCategory, int>();
            _namedCounts = namedCounts;
            blocked = null;
        }

        /// <summary>Which record this is: one masked value, or the summary of one call.</summary>
        public AuditEntryKind kind { get; }

        /// <summary>When the redaction happened, from the injected clock.</summary>
        public DateTimeOffset timestamp { get; }

        /// <summary>The caller's id for the call, which ties its entries together.</summary>
        public string CorrelationId { get; }

        /// <summary>The category of the masked value; <see cref="RedactionCategory.None"/> in a summary.</summary>
        public RedactionCategory category { get; }

        /// <summary>The detector that found the value; empty in a summary.</summary>
        public string DetectorId { get; }

        /// <summary>The 0-based offset of the value in the original prompt; 0 in a summary.</summary>
        public int start { get; }

        /// <summary>The length of the value; 0 in a summary.</summary>
        public int length { get; }

        /// <summary>The HMAC of the value, lower-case hex; empty in a summary.</summary>
        public string ValueHash { get; }

        /// <summary>The instant of the entry; the same value as <see cref="timestamp"/>.</summary>
        public DateTimeOffset Timestamp { get { return timestamp; } }

        /// <summary>Which record this is; the same value as <see cref="kind"/>.</summary>
        public AuditEntryKind Kind { get { return kind; } }

        /// <summary>
        /// The category name of the value, from the constructor that takes a name, or the enum name of
        /// <see cref="category"/>; null in a summary.
        /// </summary>
        public string? Category
        {
            get
            {
                if (_categoryName != null)
                {
                    return _categoryName;
                }
                if (category == RedactionCategory.None)
                {
                    return null;
                }

                return category.ToString();
            }
        }

        /// <summary>The 0-based offset of the value in a detection entry; null in a summary.</summary>
        public int? Start { get { return kind == AuditEntryKind.Detection ? start : (int?)null; } }

        /// <summary>The length of the value in a detection entry; null in a summary.</summary>
        public int? Length { get { return kind == AuditEntryKind.Detection ? length : (int?)null; } }

        /// <summary>How many values of each category were masked in the call; empty in a detection entry.</summary>
        public IReadOnlyDictionary<RedactionCategory, int> CategoryCounts { get { return _categoryCounts; } }

        /// <summary>
        /// True when the call was blocked; null when it was not blocked and in a detection entry, where the question
        /// does not apply. Only a true value reaches the JSON, so a normal call carries no <c>blocked</c> key.
        /// </summary>
        public bool? blocked { get; }

        /// <summary>
        /// Writes the entry as one JSON object: <c>timestamp</c>, <c>correlationId</c>, <c>kind</c>, then for a
        /// detection <c>category</c>, <c>detectorId</c>, <c>start</c>, <c>length</c> and <c>valueHash</c>, or for a
        /// summary <c>blocked</c> (only when the call was blocked) and <c>categoryCounts</c> with its keys in ordinal
        /// order. The keys and their order are fixed and a null property is left out, so the same entry always gives the
        /// same text.
        /// </summary>
        /// <returns>The JSON, without indentation and without a line break.</returns>
        public string ToJsonLine()
        {
            using (MemoryStream stream = new MemoryStream())
            {
                JsonWriterOptions options = new JsonWriterOptions
                {
                    Indented = false,
                    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                };
                using (Utf8JsonWriter json = new Utf8JsonWriter(stream, options))
                {
                    json.WriteStartObject();
                    json.WriteString("timestamp", timestamp.ToString("O", CultureInfo.InvariantCulture));
                    json.WriteString("correlationId", CorrelationId);
                    json.WriteString("kind", kind == AuditEntryKind.Detection ? "detection" : "summary");
                    if (kind == AuditEntryKind.Detection)
                    {
                        json.WriteString("category", _categoryName == null ? category.ToString() : _categoryName);
                        json.WriteString("detectorId", DetectorId);
                        json.WriteNumber("start", start);
                        json.WriteNumber("length", length);
                        json.WriteString("valueHash", ValueHash);
                    }
                    else
                    {
                        if (blocked.HasValue)
                        {
                            json.WriteBoolean("blocked", blocked.Value);
                        }

                        json.WriteStartObject("categoryCounts");
                        if (_namedCounts != null)
                        {
                            List<KeyValuePair<string, int>> named = new List<KeyValuePair<string, int>>(_namedCounts);
                            named.Sort(CompareNamedCounts);
                            for (int i = 0; i < named.Count; i++)
                            {
                                json.WriteNumber(named[i].Key, named[i].Value);
                            }
                        }
                        else
                        {
                            List<KeyValuePair<RedactionCategory, int>> counts = new List<KeyValuePair<RedactionCategory, int>>(_categoryCounts);
                            counts.Sort(CompareCounts);
                            for (int i = 0; i < counts.Count; i++)
                            {
                                json.WriteNumber(counts[i].Key.ToString(), counts[i].Value);
                            }
                        }

                        json.WriteEndObject();
                    }

                    json.WriteEndObject();
                }

                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }

        /// <summary>Orders two counts by the ordinal name of their category, so the keys never move between runs.</summary>
        /// <param name="left">The first count.</param>
        /// <param name="right">The second count.</param>
        /// <returns>A negative number, zero or a positive number.</returns>
        private static int CompareCounts(KeyValuePair<RedactionCategory, int> left, KeyValuePair<RedactionCategory, int> right)
        {
            return string.CompareOrdinal(left.Key.ToString(), right.Key.ToString());
        }

        /// <summary>Orders two named counts by their ordinal category name, so the keys never move between runs.</summary>
        /// <param name="left">The first count.</param>
        /// <param name="right">The second count.</param>
        /// <returns>A negative number, zero or a positive number.</returns>
        private static int CompareNamedCounts(KeyValuePair<string, int> left, KeyValuePair<string, int> right)
        {
            return string.CompareOrdinal(left.Key, right.Key);
        }

        /// <summary>Rejects a missing correlation id, so every entry can be tied to its call.</summary>
        /// <param name="correlationId">The caller's id.</param>
        /// <exception cref="ArgumentException">The id is null or blank.</exception>
        private static void RequireCorrelationId(string correlationId)
        {
            if (string.IsNullOrWhiteSpace(correlationId))
            {
                throw new ArgumentException("An audit entry needs the correlation id of its call.", nameof(correlationId));
            }
        }
    }
}
