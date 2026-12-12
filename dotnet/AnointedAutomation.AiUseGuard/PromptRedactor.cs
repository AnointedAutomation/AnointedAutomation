// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;

namespace AnointedAutomation.AiUseGuard
{
    /// <summary>
    /// The guard: it runs every detector on a prompt, keeps the longest of two overlapping matches, replaces each kept
    /// value with its category label or a numbered placeholder, and reports what it masked. One value always gets one
    /// placeholder, so a repeated value reuses its token and the result restores byte for byte. A detector whose action
    /// is <see cref="SensitiveContentAction.Block"/> refuses the whole prompt. It is pure and deterministic: it holds no
    /// clock, no hash key and no sink, so the same prompt and options give the same result and
    /// <see cref="Audit.RedactionAuditor"/> writes the audit log from that result.
    /// </summary>
    public sealed class PromptRedactor
    {
        private readonly RedactionOptions _options;

        /// <summary>Creates a redactor.</summary>
        /// <param name="options">The detectors and the mask style. Not null.</param>
        /// <exception cref="ArgumentNullException"><paramref name="options"/> is null.</exception>
        public PromptRedactor(RedactionOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            _options = options;
        }

        /// <summary>Masks every value the detectors find in one prompt.</summary>
        /// <param name="text">The prompt. Not null.</param>
        /// <returns>The masked prompt, the masked matches and the placeholder map.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
        /// <exception cref="InvalidOperationException">A detector reported a null match or a span outside the prompt.</exception>
        /// <exception cref="PromptBlockedException">A detector whose action is <see cref="SensitiveContentAction.Block"/> matched the prompt; nothing is masked or sent.</exception>
        public RedactionResult Redact(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            List<RedactionMatch> candidates = Collect(text);
            List<RedactionMatch> kept = Resolve(candidates);

            if (kept.Count == 0)
            {
                return new RedactionResult(
                    text,
                    Array.Empty<RedactionMatch>(),
                    new Dictionary<string, string>(StringComparer.Ordinal));
            }

            StringBuilder masked = new StringBuilder(text.Length);
            Dictionary<string, string> placeholders = new Dictionary<string, string>(StringComparer.Ordinal);
            Dictionary<string, string> tokensByValue = new Dictionary<string, string>(StringComparer.Ordinal);
            int cursor = 0;
            for (int i = 0; i < kept.Count; i++)
            {
                RedactionMatch match = kept[i];
                masked.Append(text, cursor, match.start - cursor);
                masked.Append(Mask(match, tokensByValue, placeholders));
                cursor = match.start + match.length;
            }

            masked.Append(text, cursor, text.Length - cursor);
            return new RedactionResult(masked.ToString(), kept.AsReadOnly(), placeholders);
        }

        /// <summary>Runs every detector and checks each match against the prompt.</summary>
        /// <param name="text">The prompt.</param>
        /// <returns>Every match, unchecked for overlap.</returns>
        /// <exception cref="InvalidOperationException">A detector returned no list, a null match, or a span that does not hold its value.</exception>
        private List<RedactionMatch> Collect(string text)
        {
            List<RedactionMatch> candidates = new List<RedactionMatch>();
            IReadOnlyList<IPiiDetector> detectors = _options.Detectors;
            for (int i = 0; i < detectors.Count; i++)
            {
                IPiiDetector detector = detectors[i];
                IReadOnlyList<RedactionMatch> found = detector.Detect(text);
                if (found == null)
                {
                    throw new InvalidOperationException("The detector '" + detector.Id + "' returned no match list.");
                }

                for (int f = 0; f < found.Count; f++)
                {
                    RedactionMatch match = found[f];
                    if (match == null)
                    {
                        throw new InvalidOperationException("The detector '" + detector.Id + "' returned a null match.");
                    }
                    if (match.start + match.length > text.Length)
                    {
                        throw new InvalidOperationException("The detector '" + detector.Id + "' returned a span outside the prompt.");
                    }
                    if (!string.Equals(text.Substring(match.start, match.length), match.Value, StringComparison.Ordinal))
                    {
                        throw new InvalidOperationException("The detector '" + detector.Id + "' returned a value that is not at its span.");
                    }
                    if (detector.action == SensitiveContentAction.Block)
                    {
                        throw new PromptBlockedException(detector.Id, match.category);
                    }

                    candidates.Add(match);
                }
            }

            return candidates;
        }

        /// <summary>Keeps the longest match, then the next ones that do not overlap it.</summary>
        /// <param name="candidates">Every match.</param>
        /// <returns>The matches to mask, in document order.</returns>
        private static List<RedactionMatch> Resolve(List<RedactionMatch> candidates)
        {
            candidates.Sort(CompareMatches);
            List<RedactionMatch> kept = new List<RedactionMatch>(candidates.Count);
            int end = 0;
            for (int i = 0; i < candidates.Count; i++)
            {
                RedactionMatch match = candidates[i];
                if (match.start < end)
                {
                    continue;
                }

                kept.Add(match);
                end = match.start + match.length;
            }

            return kept;
        }

        /// <summary>Orders by start, then longest first, then detector id, so a tie never depends on detector order.</summary>
        /// <param name="left">The first match.</param>
        /// <param name="right">The second match.</param>
        /// <returns>A negative number, zero or a positive number.</returns>
        private static int CompareMatches(RedactionMatch left, RedactionMatch right)
        {
            if (left.start != right.start)
            {
                return left.start.CompareTo(right.start);
            }
            if (left.length != right.length)
            {
                return right.length.CompareTo(left.length);
            }

            return string.CompareOrdinal(left.DetectorId, right.DetectorId);
        }

        /// <summary>Writes the replacement of one match, reusing the token a value already has.</summary>
        /// <param name="match">The match to replace.</param>
        /// <param name="tokensByValue">The value-to-token map, so a repeated value keeps one token.</param>
        /// <param name="placeholders">The token-to-value map, filled for the placeholder style.</param>
        /// <returns>The replacement text.</returns>
        private string Mask(RedactionMatch match, Dictionary<string, string> tokensByValue, Dictionary<string, string> placeholders)
        {
            if (_options.maskStyle == RedactionMaskStyle.Placeholder)
            {
                string? existing;
                if (tokensByValue.TryGetValue(match.Value, out existing))
                {
                    return existing;
                }

                string token = "[[PII-" + (tokensByValue.Count + 1) + "]]";
                tokensByValue.Add(match.Value, token);
                placeholders.Add(token, match.Value);
                return token;
            }

            return "[" + Label(match.category) + "]";
        }

        /// <summary>Names a category in the mask.</summary>
        /// <param name="category">The category.</param>
        /// <returns>The upper-case label, for example <c>SSN</c>.</returns>
        private static string Label(RedactionCategory category)
        {
            switch (category)
            {
                case RedactionCategory.Email:
                    return "EMAIL";
                case RedactionCategory.Phone:
                    return "PHONE";
                case RedactionCategory.SocialSecurityNumber:
                    return "SSN";
                case RedactionCategory.PersonName:
                    return "NAME";
                case RedactionCategory.StreetAddress:
                    return "ADDRESS";
                case RedactionCategory.PastoralNote:
                    return "PASTORAL_NOTE";
                case RedactionCategory.CounselingNote:
                    return "COUNSELING_NOTE";
                default:
                    return "SENSITIVE";
            }
        }
    }
}
