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

        /// <summary>The matches that were masked, in document order.</summary>
        public IReadOnlyList<RedactionMatch> Matches { get { return _matches.AsReadOnly(); } }

        /// <summary>The token-to-value map, empty unless the style is <see cref="RedactionMaskStyle.Placeholder"/>.</summary>
        public IReadOnlyDictionary<string, string> Placeholders { get { return _placeholders; } }

        /// <summary>True when a detector refused the prompt; the audit summary then records the refusal.</summary>
        public bool blocked { get; }

        /// <summary>
        /// The category that refused the prompt, from <see cref="Blocked"/>; null when the result was not blocked, and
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
                using (Utf8JsonWriter json = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = false }))
                {
                    json.WriteStartObject();
                    json.WriteString("redactedText", RedactedText);
                    json.WriteBoolean("blocked", blocked);
                    json.WriteStartArray("matches");
                    for (int i = 0; i < _matches.Count; i++)
                    {
                        RedactionMatch match = _matches[i];
                        json.WriteStartObject();
                        json.WriteString("detectorId", match.DetectorId);
                        json.WriteString("category", match.category.ToString());
                        json.WriteNumber("start", match.start);
                        json.WriteNumber("length", match.length);
                        json.WriteEndObject();
                    }
                    json.WriteEndArray();

                    List<string> tokens = new List<string>(_placeholders.Keys);
                    tokens.Sort(StringComparer.Ordinal);
                    json.WriteStartArray("placeholderTokens");
                    for (int i = 0; i < tokens.Count; i++)
                    {
                        json.WriteStringValue(tokens[i]);
                    }
                    json.WriteEndArray();
                    json.WriteEndObject();
                }

                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }
    }
}
