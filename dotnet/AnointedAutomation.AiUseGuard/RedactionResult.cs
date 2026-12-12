// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using AnointedAutomation.AiUseGuard.Redaction;

namespace AnointedAutomation.AiUseGuard
{
    /// <summary>
    /// What one redaction produced: the prompt with its values masked, the matches that were masked and, for the
    /// placeholder style, the token-to-value map. The map holds raw values and is for the caller only; never log it.
    /// The result holds no clock reading and no hash: <see cref="Audit.RedactionAuditor"/> writes the audit entries, so
    /// the redactor stays pure and two runs of the same prompt give the same result. <see cref="ToJson"/> writes the
    /// result without a raw value and the same bytes every time.
    /// </summary>
    public sealed class RedactionResult
    {
        private readonly List<RedactionMatch> _matches;
        private readonly Dictionary<string, string> _placeholders;
        private readonly List<Detection> _detections;
        private readonly string? _blockedCategoryName;

        /// <summary>Creates a result for a prompt that was masked.</summary>
        /// <param name="redactedText">The prompt with its values masked. Not null; may be empty.</param>
        /// <param name="matches">The matches that were masked, in document order. Not null; may be empty.</param>
        /// <param name="placeholders">The token-to-value map; empty unless the style is <see cref="RedactionMaskStyle.Placeholder"/>. Not null.</param>
        /// <exception cref="ArgumentException">A list or the map is null.</exception>
        public RedactionResult(
            string redactedText,
            IReadOnlyList<RedactionMatch> matches,
            IReadOnlyDictionary<string, string> placeholders)
            : this(redactedText, matches, placeholders, false, null)
        {
        }

        /// <summary>Creates a result and states whether the call was blocked.</summary>
        /// <param name="redactedText">The prompt with its values masked, or the unchanged prompt when the call was blocked. Not null.</param>
        /// <param name="matches">The matches that were masked, in document order. Not null; may be empty.</param>
        /// <param name="placeholders">The token-to-value map; empty unless the style is <see cref="RedactionMaskStyle.Placeholder"/>. Not null.</param>
        /// <param name="blocked">
        /// True when a detector refused the prompt, so the text is unchanged and the audit summary records the refusal.
        /// </param>
        /// <exception cref="ArgumentException">A list or the map is null.</exception>
        public RedactionResult(
            string redactedText,
            IReadOnlyList<RedactionMatch> matches,
            IReadOnlyDictionary<string, string> placeholders,
            bool blocked)
            : this(redactedText, matches, placeholders, blocked, null)
        {
        }

        /// <summary>Creates a result and states the category that refused the prompt.</summary>
        /// <param name="redactedText">The prompt with its values masked, or the empty text when the call was blocked. Not null.</param>
        /// <param name="matches">The detections that were masked or that refused the prompt. Not null; may be empty.</param>
        /// <param name="placeholders">The token-to-value map; empty unless the style is <see cref="RedactionMaskStyle.Placeholder"/>. Not null.</param>
        /// <param name="blocked">True when a detector refused the prompt.</param>
        /// <param name="blockedCategory">The category that refused the prompt, or null when it is not stated.</param>
        /// <exception cref="ArgumentException">A list or the map is null.</exception>
        private RedactionResult(
            string redactedText,
            IReadOnlyList<RedactionMatch> matches,
            IReadOnlyDictionary<string, string> placeholders,
            bool blocked,
            RedactionCategory? blockedCategory)
            : this(redactedText, matches, placeholders, blocked, blockedCategory, null, null)
        {
        }

        /// <summary>Creates a result and stores the detections and the blocked category name of the issue's model.</summary>
        private RedactionResult(
            string redactedText,
            IReadOnlyList<RedactionMatch> matches,
            IReadOnlyDictionary<string, string> placeholders,
            bool blocked,
            RedactionCategory? blockedCategory,
            IReadOnlyList<Detection>? detections,
            string? blockedCategoryName)
        {
            if (redactedText == null)
            {
                throw new ArgumentException("A result needs the redacted text.", nameof(redactedText));
            }
            if (matches == null)
            {
                throw new ArgumentException("A result needs its matches; use an empty one for none.", nameof(matches));
            }
            if (placeholders == null)
            {
                throw new ArgumentException("A result needs its placeholder map; use an empty one for none.", nameof(placeholders));
            }

            RedactedText = redactedText;
            _matches = new List<RedactionMatch>(matches);
            _placeholders = new Dictionary<string, string>(placeholders, StringComparer.Ordinal);
            this.blocked = blocked;
            this.blockedCategory = blockedCategory;
            _detections = detections == null ? new List<Detection>() : new List<Detection>(detections);
            _blockedCategoryName = blockedCategoryName;
        }

        /// <summary>
        /// The result of a prompt that was masked, stated with the detections and the token map of the issue's model.
        /// The detections are separate from <see cref="Matches"/>: they carry a category name and a strictness, so a
        /// later engine and its tests can read one shape.
        /// </summary>
        /// <param name="maskedText">The text with its values masked. Not null.</param>
        /// <param name="detections">The detections that were masked. Not null; may be empty.</param>
        /// <param name="tokenMap">The placeholder-to-original map; empty unless the placeholder kind is used. Holds raw values; never log it.</param>
        /// <returns>The masked result.</returns>
        /// <exception cref="ArgumentException">The masked text, the detections or the map is null, or a detection is null.</exception>
        public static RedactionResult Masked(
            string maskedText,
            IReadOnlyList<Detection> detections,
            IReadOnlyDictionary<string, string> tokenMap)
        {
            if (maskedText == null)
            {
                throw new ArgumentException("A masked result needs its masked text.", nameof(maskedText));
            }
            if (detections == null)
            {
                throw new ArgumentException("A masked result needs its detections; use an empty one for none.", nameof(detections));
            }
            if (tokenMap == null)
            {
                throw new ArgumentException("A masked result needs its token map; use an empty one for none.", nameof(tokenMap));
            }

            List<Detection> detectionCopy = CopyDetections(detections);
            return new RedactionResult(
                maskedText,
                Array.Empty<RedactionMatch>(),
                tokenMap,
                false,
                null,
                detectionCopy,
                null);
        }

        /// <summary>
        /// The result of a prompt a detector refused, stated with the category name of the issue's model. The masked
        /// text is null, the token map is empty and <see cref="BlockedCategory"/> names the category.
        /// </summary>
        /// <param name="category">The category that refused the prompt, for example <c>pastoral-care</c>. Not blank.</param>
        /// <param name="detections">The detections that refused the prompt. Not null; may be empty.</param>
        /// <returns>The blocked result.</returns>
        /// <exception cref="ArgumentException">The category is blank, the detections are null, or a detection is null.</exception>
        public static RedactionResult Blocked(string category, IReadOnlyList<Detection> detections)
        {
            if (string.IsNullOrWhiteSpace(category))
            {
                throw new ArgumentException("A blocked result names the category that refused the prompt.", nameof(category));
            }
            if (detections == null)
            {
                throw new ArgumentException("A blocked result needs its detections; use an empty one for none.", nameof(detections));
            }

            List<Detection> detectionCopy = CopyDetections(detections);
            return new RedactionResult(
                string.Empty,
                Array.Empty<RedactionMatch>(),
                new Dictionary<string, string>(StringComparer.Ordinal),
                true,
                null,
                detectionCopy,
                category);
        }

        /// <summary>
        /// The result of a prompt a blocking detector refused: an empty text, the detections that refused it and a true
        /// blocked flag. The lowest-start detection names the category, so one run always reports one decider.
        /// </summary>
        /// <param name="category">The category that refused the prompt. <see cref="RedactionCategory.None"/> is rejected.</param>
        /// <param name="detections">The detections that refused the prompt. Not null; may be empty.</param>
        /// <returns>The blocked result.</returns>
        /// <exception cref="ArgumentException">
        /// The category is <see cref="RedactionCategory.None"/> or the detections are null.
        /// </exception>
        public static RedactionResult Blocked(RedactionCategory category, IReadOnlyList<RedactionMatch> detections)
        {
            if (category == RedactionCategory.None)
            {
                throw new ArgumentException("A blocked result names the category that refused the prompt.", nameof(category));
            }
            if (detections == null)
            {
                throw new ArgumentException("A blocked result needs its detections; use an empty one for none.", nameof(detections));
            }

            return new RedactionResult(
                string.Empty,
                detections,
                new Dictionary<string, string>(StringComparer.Ordinal),
                true,
                category);
        }

        /// <summary>The prompt with its values masked.</summary>
        public string RedactedText { get; }

        /// <summary>
        /// The masked text of the issue's model. Null when <see cref="IsBlocked"/> is true, because a blocked call
        /// has no text to send.
        /// </summary>
        public string? MaskedText
        {
            get
            {
                if (blocked)
                {
                    return null;
                }

                return RedactedText;
            }
        }

        /// <summary>
        /// The detections of the issue's model, empty for a result built by the constructors of the engine. It never
        /// holds the value itself.
        /// </summary>
        public IReadOnlyList<Detection> Detections
        {
            get { return _detections.AsReadOnly(); }
        }

        /// <summary>The placeholder-to-original map; the same map as <see cref="Placeholders"/>. Holds raw values.</summary>
        public IReadOnlyDictionary<string, string> TokenMap { get { return _placeholders; } }

        /// <summary>True when a detector refused the prompt.</summary>
        public bool IsBlocked { get { return blocked; } }

        /// <summary>
        /// The category that refused the prompt, from <c>Blocked</c> or a blocked result of the engine; null
        /// when the result was not blocked.
        /// </summary>
        public string? BlockedCategory
        {
            get
            {
                if (_blockedCategoryName != null)
                {
                    return _blockedCategoryName;
                }
                if (blockedCategory.HasValue)
                {
                    return blockedCategory.Value.ToString();
                }

                return null;
            }
        }

        /// <summary>The matches that were masked, in document order.</summary>
        public IReadOnlyList<RedactionMatch> Matches { get { return _matches.AsReadOnly(); } }

        /// <summary>The token-to-value map, empty unless the style is <see cref="RedactionMaskStyle.Placeholder"/>.</summary>
        public IReadOnlyDictionary<string, string> Placeholders { get { return _placeholders; } }

        /// <summary>True when a detector refused the prompt; the audit summary then records the refusal.</summary>
        public bool blocked { get; }

        /// <summary>
        /// The category that refused the prompt, from <c>Blocked</c>; null when the result was not blocked, and
        /// when a caller built a blocked result without naming its category.
        /// </summary>
        public RedactionCategory? blockedCategory { get; }

        /// <summary>
        /// Puts the original values back into text that holds placeholders, for example the reply of a language model.
        /// With the placeholder style, <c>Restore(result.RedactedText)</c> gives the original prompt byte for byte; with
        /// any other style the map is empty and the text comes back unchanged. Restoring a reply turns masked values back
        /// into raw values, so keep the caller in charge of where the restored text goes.
        /// </summary>
        /// <param name="text">The text to restore. Not null.</param>
        /// <returns>The text with every known placeholder replaced; an unknown one stays as it is.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
        public string Restore(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            return RedactionEngine.RestoreTokens(text, _placeholders);
        }

        /// <summary>
        /// Writes the result as one JSON object for a log or a report: the redacted text, the spans and the placeholder
        /// tokens. It holds no raw value and no placeholder value, and the keys, their order and the number format are
        /// fixed, so the same result always gives the same bytes.
        /// </summary>
        /// <returns>The JSON, without indentation.</returns>
        public string ToJson()
        {
            using (MemoryStream stream = new MemoryStream())
            {
                using (Utf8JsonWriter json = new Utf8JsonWriter(stream, AiUseGuardJson.WriterOptions))
                {
                    json.WriteStartObject();
                    if (blocked)
                    {
                        json.WriteNull("maskedText");
                    }
                    else
                    {
                        json.WriteString("maskedText", RedactedText);
                    }

                    json.WriteBoolean("isBlocked", blocked);
                    string? categoryName = BlockedCategory;
                    if (categoryName == null)
                    {
                        json.WriteNull("blockedCategory");
                    }
                    else
                    {
                        json.WriteString("blockedCategory", categoryName);
                    }

                    json.WriteStartArray("detections");
                    if (_detections.Count > 0)
                    {
                        for (int i = 0; i < _detections.Count; i++)
                        {
                            Detection detection = _detections[i];
                            json.WriteStartObject();
                            json.WriteString("category", detection.Category);
                            json.WriteString("detectorId", detection.DetectorId);
                            json.WriteNumber("start", detection.Start);
                            json.WriteNumber("length", detection.Length);
                            json.WriteNumber("confidence", detection.Confidence);
                            json.WriteNumber("strictness", detection.Strictness);
                            json.WriteEndObject();
                        }
                    }
                    else
                    {
                        for (int i = 0; i < _matches.Count; i++)
                        {
                            RedactionMatch match = _matches[i];
                            json.WriteStartObject();
                            json.WriteString("category", match.category.ToString());
                            json.WriteString("detectorId", match.DetectorId);
                            json.WriteNumber("start", match.start);
                            json.WriteNumber("length", match.length);
                            json.WriteNumber("confidence", match.confidence);
                            json.WriteNumber("strictness", 0);
                            json.WriteEndObject();
                        }
                    }
                    json.WriteEndArray();
                    json.WriteEndObject();
                }

                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }

        /// <summary>Copies the detections and rejects a null entry, so a result never holds a hole.</summary>
        /// <param name="detections">The detections to copy. Not null.</param>
        /// <returns>The copy.</returns>
        /// <exception cref="ArgumentException">A detection is null.</exception>
        private static List<Detection> CopyDetections(IReadOnlyList<Detection> detections)
        {
            List<Detection> copy = new List<Detection>(detections.Count);
            for (int i = 0; i < detections.Count; i++)
            {
                Detection? detection = detections[i];
                if (detection == null)
                {
                    throw new ArgumentException("A detection entry is null.", nameof(detections));
                }

                copy.Add(detection);
            }

            return copy;
        }
    }
}
