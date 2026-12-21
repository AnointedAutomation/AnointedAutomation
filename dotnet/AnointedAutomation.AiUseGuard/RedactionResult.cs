// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;

namespace AnointedAutomation.AiUseGuard
{
    /// <summary>
    /// What one redaction produced: the prompt with its values masked, the detections that were masked and, for the
    /// placeholder kind, the token-to-value map. The map holds raw values and is for the caller only; never log it.
    /// The result holds no clock reading and no hash: <see cref="Audit.RedactionAuditor"/> writes the audit entries, so
    /// the redactor stays pure and two runs of the same prompt give the same result. <see cref="ToJson"/> writes the
    /// result without a raw value and the same bytes every time.
    /// </summary>
    public sealed class RedactionResult
    {
        private readonly List<Detection> _detections;
        private readonly Dictionary<string, string> _tokenMap;

        /// <summary>Creates a result for a prompt that was masked.</summary>
        /// <param name="maskedText">The prompt with its values masked. Not null; may be empty.</param>
        /// <param name="detections">The detections that were masked, in document order. Not null; may be empty.</param>
        /// <param name="tokenMap">The token-to-value map; empty unless the kind is <see cref="MaskingKind.Placeholder"/>. Not null.</param>
        /// <exception cref="ArgumentException">The text, a list or the map is null, or a detection is null.</exception>
        public RedactionResult(
            string maskedText,
            IReadOnlyList<Detection> detections,
            IReadOnlyDictionary<string, string> tokenMap)
            : this(maskedText, detections, tokenMap, false, null)
        {
        }

        /// <summary>Creates a result and states whether the call was blocked.</summary>
        /// <param name="maskedText">The prompt with its values masked, or null when the call was blocked.</param>
        /// <param name="detections">The detections that were masked, in document order. Not null; may be empty.</param>
        /// <param name="tokenMap">The token-to-value map; empty unless the kind is <see cref="MaskingKind.Placeholder"/>. Not null.</param>
        /// <param name="blocked">
        /// True when a detector refused the prompt, so <see cref="MaskedText"/> is null and the audit summary records the
        /// refusal.
        /// </param>
        /// <exception cref="ArgumentException">The text, a list or the map is null, or a detection is null.</exception>
        public RedactionResult(
            string? maskedText,
            IReadOnlyList<Detection> detections,
            IReadOnlyDictionary<string, string> tokenMap,
            bool blocked)
            : this(maskedText, detections, tokenMap, blocked, null)
        {
        }

        /// <summary>Creates a result and states the category that refused the prompt.</summary>
        /// <param name="maskedText">The prompt with its values masked, or null when the call was blocked.</param>
        /// <param name="detections">The detections that were masked or that refused the prompt. Not null; may be empty.</param>
        /// <param name="tokenMap">The token-to-value map; empty unless the kind is <see cref="MaskingKind.Placeholder"/>. Not null.</param>
        /// <param name="blocked">True when a detector refused the prompt.</param>
        /// <param name="blockedCategory">The category that refused the prompt, or null when it is not stated.</param>
        /// <exception cref="ArgumentException">
        /// The text is null for a result that is not blocked, a list or the map is null, or a detection is null.
        /// </exception>
        private RedactionResult(
            string? maskedText,
            IReadOnlyList<Detection> detections,
            IReadOnlyDictionary<string, string> tokenMap,
            bool blocked,
            RedactionCategory? blockedCategory)
        {
            if (!blocked && maskedText == null)
            {
                throw new ArgumentException("A result that is not blocked needs the masked text.", nameof(maskedText));
            }
            if (detections == null)
            {
                throw new ArgumentException("A result needs its detections; use an empty one for none.", nameof(detections));
            }
            if (tokenMap == null)
            {
                throw new ArgumentException("A result needs its token map; use an empty one for none.", nameof(tokenMap));
            }

            MaskedText = blocked ? null : maskedText;
            _detections = CopyDetections(detections);
            _tokenMap = new Dictionary<string, string>(tokenMap, StringComparer.Ordinal);
            this.IsBlocked = blocked;
            this.blockedCategory = blockedCategory;
        }

        /// <summary>
        /// The category that refused the prompt, from <c>Blocked</c>; null when the result was not blocked, and
        /// when a caller built a blocked result without naming its category.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public RedactionCategory? blockedCategory { get; }

        /// <summary>The detections that were masked or that refused the prompt, in document order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<Detection> Detections { get { return _detections.AsReadOnly(); } }

        /// <summary>True when a detector refused the prompt; the audit summary then records the refusal.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public bool IsBlocked { get; }

        /// <summary>The prompt with its values masked; null when <see cref="IsBlocked"/> is true.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string? MaskedText { get; }

        /// <summary>The token-to-value map, empty unless the kind is <see cref="MaskingKind.Placeholder"/>. Holds raw values.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public IReadOnlyDictionary<string, string> TokenMap { get { return _tokenMap; } }

        /// <summary>
        /// The result of a prompt a blocking detector refused: no masked text, the detections that refused it and a true
        /// blocked flag. The lowest-start detection names the category, so one run always reports one decider.
        /// </summary>
        /// <param name="category">The category that refused the prompt. <see cref="RedactionCategory.None"/> is rejected.</param>
        /// <param name="detections">The detections that refused the prompt. Not null; may be empty.</param>
        /// <returns>The blocked result.</returns>
        /// <exception cref="ArgumentException">
        /// The category is <see cref="RedactionCategory.None"/> or the detections are null.
        /// </exception>
        public static RedactionResult Blocked(RedactionCategory category, IReadOnlyList<Detection> detections)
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
                null,
                detections,
                new Dictionary<string, string>(StringComparer.Ordinal),
                true,
                category);
        }

        /// <summary>
        /// Puts the original values back into text that holds placeholders, for example the reply of a language model.
        /// With the placeholder kind, <c>Restore(result.MaskedText!)</c> gives the original prompt byte for byte; with
        /// any other kind the map is empty and the text comes back unchanged. Restoring a reply turns masked values back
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

            return Redaction.RedactionEngine.RestoreTokens(text, _tokenMap);
        }

        /// <summary>
        /// Writes the result as one JSON object for a log or a report: the masked text, the spans and the placeholder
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
                    if (MaskedText == null)
                    {
                        json.WriteNull("maskedText");
                    }
                    else
                    {
                        json.WriteString("maskedText", MaskedText);
                    }

                    json.WriteBoolean("isBlocked", IsBlocked);
                    if (blockedCategory.HasValue)
                    {
                        json.WriteString("blockedCategory", blockedCategory.Value.ToString());
                    }
                    else
                    {
                        json.WriteNull("blockedCategory");
                    }

                    json.WriteStartArray("detections");
                    for (int i = 0; i < _detections.Count; i++)
                    {
                        Detection detection = _detections[i];
                        json.WriteStartObject();
                        json.WriteString("category", detection.category.ToString());
                        json.WriteString("detectorId", detection.DetectorId);
                        json.WriteNumber("start", detection.start);
                        json.WriteNumber("length", detection.length);
                        json.WriteNumber("confidence", detection.confidence);
                        json.WriteEndObject();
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
