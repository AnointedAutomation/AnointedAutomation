// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;

namespace AnointedAutomation.AiUseGuard.Redaction
{
    /// <summary>
    /// Combines the policy's detectors into one masked prompt: it runs every detector, drops a detection below the
    /// policy's minimum confidence, refuses the prompt when a blocking detector matched, keeps the stronger detection
    /// of every overlap and replaces each kept value with the style its category uses. It is stateless, so one instance
    /// serves every call and the same text and policy give the same result byte for byte. The placeholder map belongs
    /// to one call, lives only in the result and is never logged.
    /// </summary>
    /// <remarks>
    /// The overlap rule is in <see cref="OverlapResolver"/>: the longer span wins, then the higher confidence, then the
    /// stricter category, then the ordinal-smaller detector id.
    /// </remarks>
    public sealed class RedactionEngine
    {
        private const string DetectorPrefix = "The detector '";

        /// <summary>Masks one prompt with the policy's detectors and styles.</summary>
        /// <param name="text">The prompt. Not null; an empty prompt gives no detection.</param>
        /// <param name="policy">The detectors, mask style, minimum confidence and per-category styles. Not null.</param>
        /// <returns>
        /// The masked prompt, the detections that were masked and, for the placeholder style, the token map; or a blocked
        /// result, which holds the detections that refused the prompt, an empty text and no token map.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> or <paramref name="policy"/> is null.</exception>
        /// <exception cref="InvalidOperationException">A detector returned no list, a null detection or a span outside the prompt.</exception>
#pragma warning disable S2325, CA1822 // The engine is a stateless public service used as an instance by callers.
        public RedactionResult Redact(string text, RedactionPolicy policy)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }
            if (policy == null)
            {
                throw new ArgumentNullException(nameof(policy));
            }

            List<Detection> masking = new List<Detection>();
            List<Detection> blocking = new List<Detection>();
            Collect(text, policy, masking, blocking);

            List<Detection> blockingAbove = AboveConfidence(blocking, policy.minConfidence);
            if (blockingAbove.Count > 0)
            {
                blockingAbove.Sort(CompareByStartThenDetector);
                return RedactionResult.Blocked(blockingAbove[0].category, blockingAbove);
            }

            IReadOnlyList<Detection> kept = OverlapResolver.Resolve(
                AboveConfidence(masking, policy.minConfidence));
            if (kept.Count == 0)
            {
                return new RedactionResult(
                    text,
                    Array.Empty<Detection>(),
                    new Dictionary<string, string>(StringComparer.Ordinal));
            }

            Dictionary<string, string> placeholders = new Dictionary<string, string>(StringComparer.Ordinal);
            PlaceholderMaskStrategy? placeholder = null;
            StringBuilder masked = new StringBuilder(text.Length);
            int cursor = 0;
            for (int i = 0; i < kept.Count; i++)
            {
                Detection match = kept[i];
                masked.Append(text, cursor, match.start - cursor);
                masked.Append(Replacement(match, policy, placeholders, ref placeholder));
                cursor = match.start + match.length;
            }

            masked.Append(text, cursor, text.Length - cursor);
            return new RedactionResult(masked.ToString(), kept, placeholders);
        }
#pragma warning restore S2325, CA1822

        /// <summary>
        /// Puts the original values back into text that holds placeholders, for example the reply of a language model.
        /// It reads the text once from left to right and replaces each exact placeholder it finds, so restoring the
        /// masked prompt gives the original prompt byte for byte. Text that looks like a placeholder but is not in the
        /// map stays as it is.
        /// </summary>
        /// <remarks>
        /// When more than one placeholder matches at the same place, the longest one wins, then the ordinal-smaller
        /// key. So a key that is the start of a longer key never hides the longer one, and the map restores as a whole.
        /// </remarks>
        /// <param name="text">The text to restore. Not null; an empty text gives an empty text.</param>
        /// <param name="tokenMap">The placeholder-to-value map a result reported. Not null; may be empty.</param>
        /// <returns>The text with every known placeholder replaced.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> or <paramref name="tokenMap"/> is null.</exception>
        /// <exception cref="ArgumentException">A map key is blank or a map value is null.</exception>
#pragma warning disable S2325, CA1822 // The engine is a stateless public service used as an instance by callers.
        public string Restore(string text, IReadOnlyDictionary<string, string> tokenMap)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }
            if (tokenMap == null)
            {
                throw new ArgumentNullException(nameof(tokenMap));
            }

            foreach (KeyValuePair<string, string> entry in tokenMap)
            {
                if (string.IsNullOrWhiteSpace(entry.Key))
                {
                    throw new ArgumentException("A token map key is the placeholder text and may not be blank.", nameof(tokenMap));
                }
                if (entry.Value == null)
                {
                    throw new ArgumentException("A token map value is the value the placeholder stands for.", nameof(tokenMap));
                }
            }

            return RestoreTokens(text, tokenMap);
        }
#pragma warning restore S2325, CA1822

        /// <summary>
        /// Replaces every known placeholder in one left-to-right pass, leaving an unknown one untouched. The keys are
        /// kept in a bucket per first character, longest first, so each index looks at the keys that can start with its
        /// character and the longest match wins.
        /// </summary>
        /// <param name="text">The text to restore.</param>
        /// <param name="tokenMap">The placeholder-to-value map; every key is present and not blank.</param>
        /// <returns>The restored text.</returns>
        internal static string RestoreTokens(string text, IReadOnlyDictionary<string, string> tokenMap)
        {
            if (tokenMap.Count == 0 || text.Length == 0)
            {
                return text;
            }

            Dictionary<char, List<string>> tokensByFirst = BuildTokenBuckets(tokenMap);
            StringBuilder restored = new StringBuilder(text.Length);
            int index = 0;
            while (index < text.Length)
            {
                string? token = FindToken(tokensByFirst, text, index);
                if (token == null)
                {
                    restored.Append(text[index]);
                    index++;
                    continue;
                }

                restored.Append(tokenMap[token]);
                index += token.Length;
            }

            return restored.ToString();
        }

        /// <summary>Drops every detection below the policy's minimum confidence.</summary>
        /// <param name="detections">The detections to filter.</param>
        /// <param name="minConfidence">The least confidence a detection needs.</param>
        /// <returns>The detections that meet the minimum, in their original order.</returns>
        private static List<Detection> AboveConfidence(List<Detection> detections, double minConfidence)
        {
            List<Detection> above = new List<Detection>(detections.Count);
            for (int i = 0; i < detections.Count; i++)
            {
                if (detections[i].confidence < minConfidence)
                {
                    continue;
                }

                above.Add(detections[i]);
            }

            return above;
        }

        private static Dictionary<char, List<string>> BuildTokenBuckets(IReadOnlyDictionary<string, string> tokenMap)
        {
            Dictionary<char, List<string>> tokensByFirst = new Dictionary<char, List<string>>();
            foreach (string key in tokenMap.Keys)
            {
                List<string>? bucket;
                if (!tokensByFirst.TryGetValue(key[0], out bucket))
                {
                    bucket = new List<string>();
                    tokensByFirst.Add(key[0], bucket);
                }

                bucket.Add(key);
            }

            foreach (List<string> bucket in tokensByFirst.Values)
            {
                bucket.Sort(CompareLongestThenOrdinal);
            }

            return tokensByFirst;
        }

        /// <summary>Runs every detector and sorts each detection into the masking pile or the blocking pile.</summary>
        /// <param name="text">The prompt.</param>
        /// <param name="policy">The policy.</param>
        /// <param name="masking">The list that receives the detections to mask.</param>
        /// <param name="blocking">The list that receives the detections that refuse the prompt.</param>
        /// <exception cref="InvalidOperationException">A detector returned no list, a null detection or a span that does not hold its value.</exception>
        private static void Collect(
            string text,
            RedactionPolicy policy,
            List<Detection> masking,
            List<Detection> blocking)
        {
            IReadOnlyList<IDetector> detectors = policy.Detectors;
            for (int i = 0; i < detectors.Count; i++)
            {
                IDetector detector = detectors[i];
                IReadOnlyList<Detection> found = detector.Detect(text);
                if (found == null)
                {
                    throw new InvalidOperationException(DetectorPrefix + detector.Id + "' returned no detection list.");
                }

                for (int f = 0; f < found.Count; f++)
                {
                    Detection detection = found[f];
                    ValidateDetection(detector, detection, text);
                    if (detector.action == SensitiveContentAction.Block)
                    {
                        blocking.Add(detection);
                    }
                    else
                    {
                        masking.Add(detection);
                    }
                }
            }
        }

        /// <summary>Orders blocking detections by start, then by detector id, so the first one decides.</summary>
        /// <param name="left">The first detection.</param>
        /// <param name="right">The second detection.</param>
        /// <returns>A negative number, zero or a positive number.</returns>
        private static int CompareByStartThenDetector(Detection left, Detection right)
        {
            if (left.start != right.start)
            {
                return left.start.CompareTo(right.start);
            }

            return string.CompareOrdinal(left.DetectorId, right.DetectorId);
        }

        /// <summary>Orders two placeholders by length, longest first, then by ordinal so the order is the same every call.</summary>
        /// <param name="left">The first placeholder.</param>
        /// <param name="right">The second placeholder.</param>
        /// <returns>A negative number, zero or a positive number.</returns>
        private static int CompareLongestThenOrdinal(string left, string right)
        {
            if (left.Length != right.Length)
            {
                return right.Length.CompareTo(left.Length);
            }

            return string.CompareOrdinal(left, right);
        }

        private static string? FindToken(Dictionary<char, List<string>> tokensByFirst, string text, int index)
        {
            List<string>? candidates;
            if (!tokensByFirst.TryGetValue(text[index], out candidates))
            {
                return null;
            }

            for (int i = 0; i < candidates.Count; i++)
            {
                int length = candidates[i].Length;
                if (text.Length - index < length)
                {
                    continue;
                }
                if (string.CompareOrdinal(text, index, candidates[i], 0, length) == 0)
                {
                    return candidates[i];
                }
            }

            return null;
        }

        /// <summary>Writes the replacement of one detection with the style its category uses.</summary>
        /// <param name="match">The detection to replace.</param>
        /// <param name="policy">The policy.</param>
        /// <param name="placeholders">The token-to-value map of this call.</param>
        /// <param name="placeholder">The placeholder strategy of this call, made when the first value needs it.</param>
        /// <returns>The replacement text.</returns>
        /// <exception cref="InvalidOperationException">The policy carries a style other than the three the engine writes.</exception>
        private static string Replacement(
            Detection match,
            RedactionPolicy policy,
            Dictionary<string, string> placeholders,
            ref PlaceholderMaskStrategy? placeholder)
        {
            switch (policy.StyleFor(match.category))
            {
                case MaskingKind.Label:
                    return LabelMaskStrategy.Instance.Mask(match);
                case MaskingKind.Mask:
                    return FixedMaskStrategy.Instance.Mask(match);
                case MaskingKind.Placeholder:
                    if (placeholder == null)
                    {
                        placeholder = new PlaceholderMaskStrategy(placeholders);
                    }

                    return placeholder.Mask(match);
                case MaskingKind.Unknown:
                default:
                    throw new InvalidOperationException(
                        "The policy carries a mask style the engine cannot write: " + policy.maskStyle + ".");
            }
        }

        private static void ValidateDetection(IDetector detector, Detection detection, string text)
        {
            if (detection == null)
            {
                throw new InvalidOperationException(DetectorPrefix + detector.Id + "' returned a null detection.");
            }
            if (detection.start + detection.length > text.Length)
            {
                throw new InvalidOperationException(DetectorPrefix + detector.Id + "' returned a span outside the prompt.");
            }
            if (!string.Equals(
                text.Substring(detection.start, detection.length),
                detection.Value,
                StringComparison.Ordinal))
            {
                throw new InvalidOperationException(DetectorPrefix + detector.Id + "' returned a value that is not at its span.");
            }
        }
    }
}
