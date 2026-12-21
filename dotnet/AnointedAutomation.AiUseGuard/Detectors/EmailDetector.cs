// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace AnointedAutomation.AiUseGuard.Detectors
{
    /// <summary>
    /// Finds email addresses with a practical subset of RFC 5322, and, when its options ask for it, the obfuscated
    /// written form <c>name [at] host dot com</c>. The pattern is bounded and runs in linear time; the shapes that
    /// look like an address but cannot be one, such as a leading or trailing dot in the local part, a label that
    /// starts or ends with a hyphen, or a last label that is a file extension, are rejected in code so a broken or
    /// file-like token is not masked by mistake.
    /// </summary>
    /// <remarks>
    /// A standard address reports a confidence of 0.95 and an obfuscated one 0.70. The detector is deterministic: the
    /// same text gives the same matches with the same spans.
    /// </remarks>
    public sealed partial class EmailDetector : IDetector
    {
        /// <summary>The longest address this detector accepts, the RFC 5321 forward-path limit.</summary>
        private const int MaxAddressLength = 254;

        /// <summary>The confidence of an obfuscated address.</summary>
        private const double ObfuscatedConfidence = 0.70;

        /// <summary>The confidence of a standard address.</summary>
        private const double StandardConfidence = 0.95;

        /// <summary>
        /// The file extensions that end a name, not a domain. A last label from this list makes the candidate a file name
        /// such as <c>photo@2x.png</c>, so it is not reported as an address.
        /// </summary>
        /// <remarks>
        /// An ending that is also a live top-level domain is never listed, because a real address on that domain would
        /// then go unredacted. <c>md</c> (Moldova), <c>so</c> (Somalia), <c>sh</c> (Saint Helena), <c>py</c> (Paraguay)
        /// and the generic domains <c>zip</c>, <c>mov</c> and <c>log</c> are all reachable, so <c>ana@firma.md</c> and
        /// <c>juan@gob.py</c> stay matches. Every entry is letters only, because <see cref="AddressPattern"/> accepts
        /// only a letters-only last label, so an ending such as <c>mp3</c> or <c>7z</c> could never reach this set.
        /// </remarks>
        private static readonly HashSet<string> FileExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "png", "jpg", "jpeg", "gif", "bmp", "webp", "svg", "ico", "tif", "tiff",
            "pdf", "doc", "docx", "xls", "xlsx", "ppt", "pptx", "txt", "rtf", "csv",
            "html", "htm", "css", "js", "json", "xml", "yaml", "yml", "gz", "tar",
            "rar", "exe", "dll", "avi", "mkv", "wav", "ogg", "flac", "ini"
        };

        private readonly bool _detectObfuscated;

        /// <summary>Creates the detector from its required settings.</summary>
        /// <param name="options">The settings. Not null.</param>
        /// <exception cref="ArgumentNullException"><paramref name="options"/> is null.</exception>
        public EmailDetector(EmailDetectorOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            _detectObfuscated = options.DetectObfuscated;
        }

        /// <summary>Masks what it finds; it never blocks the prompt.</summary>
        public SensitiveContentAction action { get { return SensitiveContentAction.Mask; } }

        /// <summary>The category of every match.</summary>
        public RedactionCategory category { get { return RedactionCategory.Email; } }

        /// <summary>The stable detector id, <see cref="DetectorIds.Email"/>.</summary>
        public string Id { get { return DetectorIds.Email; } }

        /// <summary>Finds every email address in the text.</summary>
        /// <param name="text">The text to scan. Not null; an empty text gives an empty list.</param>
        /// <returns>One match per address, ordered by start, then by length from longest to shortest.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
        public IReadOnlyList<Detection> Detect(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            List<Detection> matches = new List<Detection>();
            foreach (Match match in AddressPattern().Matches(text))
            {
                AddIfValid(matches, text, match, StandardConfidence);
            }

            if (_detectObfuscated)
            {
                foreach (Match match in ObfuscatedPattern().Matches(text))
                {
                    AddIfValid(matches, text, match, ObfuscatedConfidence);
                }
            }

            matches.Sort(CompareMatches);
            return matches.AsReadOnly();
        }

        /// <summary>Adds one match when its parts and its boundary pass every check.</summary>
        /// <param name="matches">The list to add to.</param>
        /// <param name="text">The text that was scanned.</param>
        /// <param name="match">The pattern match.</param>
        /// <param name="confidence">The confidence of the form that matched.</param>
        private static void AddIfValid(
            List<Detection> matches,
            string text,
            Match match,
            double confidence)
        {
            if (match.Length > MaxAddressLength
                || !HasValidLocal(match.Groups["local"].Value)
                || !HasValidDomain(match.Groups["domain"].Value)
                || FileExtensions.Contains(match.Groups["tld"].Value)
                || !HasCleanBoundary(text, match.Index, match.Length))
            {
                return;
            }

            matches.Add(new Detection(
                DetectorIds.Email,
                RedactionCategory.Email,
                match.Index,
                match.Length,
                match.Value,
                confidence));
        }

        /// <summary>The pattern of a standard address: a bounded local part, an at sign and a dotted domain.</summary>
        [GeneratedRegex(
            @"(?<local>[A-Za-z0-9._%+\-]{1,64})@(?<domain>(?:[A-Za-z0-9\-]{1,63}\.)+)(?<tld>[A-Za-z]{2,24})",
            RegexOptions.NonBacktracking | RegexOptions.CultureInvariant)]
        private static partial Regex AddressPattern();

        /// <summary>Orders two matches by start, then by length from longest to shortest.</summary>
        /// <param name="left">The first match.</param>
        /// <param name="right">The second match.</param>
        /// <returns>A negative number, zero or a positive number.</returns>
        private static int CompareMatches(Detection left, Detection right)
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

        /// <summary>
        /// Tells whether the text around a match is a boundary: a letter, a digit, an underscore, a hyphen or a dot
        /// before an alphanumeric character would mean the match is part of a longer token, such as a file name.
        /// </summary>
        /// <param name="text">The text that was scanned.</param>
        /// <param name="start">The 0-based start of the match.</param>
        /// <param name="length">The length of the match.</param>
        /// <returns>True when neither side continues the token.</returns>
        private static bool HasCleanBoundary(string text, int start, int length)
        {
            if (!HasCleanStart(text, start))
            {
                return false;
            }

            int end = start + length;
            if (end < text.Length)
            {
                char after = text[end];
                if (char.IsLetterOrDigit(after) || after == '_' || after == '-')
                {
                    return false;
                }
                if (after == '.' && end + 1 < text.Length && char.IsLetterOrDigit(text[end + 1]))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool HasCleanStart(string text, int start)
        {
            if (start > 0)
            {
                char before = text[start - 1];
                if (char.IsLetterOrDigit(before) || before == '_' || before == '-')
                {
                    return false;
                }
                if (before == '.' && char.IsLetterOrDigit(text[start]))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Tells whether every domain label follows the practical rules.</summary>
        /// <param name="domain">The domain labels, which include the trailing dot of the pattern.</param>
        /// <returns>False for a label that is empty, or starts or ends with a hyphen.</returns>
        private static bool HasValidDomain(string domain)
        {
            string trimmed = domain.TrimEnd('.');
            string[] labels = trimmed.Split('.');
            for (int i = 0; i < labels.Length; i++)
            {
                string label = labels[i];
                if (label.Length == 0
                    || label[0] == '-'
                    || label[label.Length - 1] == '-')
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Tells whether the local part follows the practical rules.</summary>
        /// <param name="local">The local part before the at sign.</param>
        /// <returns>False for an empty part, a leading or trailing dot, or two dots in a row.</returns>
        private static bool HasValidLocal(string local)
        {
            if (local.Length == 0 || local[0] == '.' || local[local.Length - 1] == '.')
            {
                return false;
            }

            return !local.Contains("..", StringComparison.Ordinal);
        }

        /// <summary>
        /// The pattern of the obfuscated form. The at and dot tokens are bracketed, parenthesised or bare, in any case,
        /// with one space or none on either side.
        /// </summary>
        [GeneratedRegex(
            @"(?<local>[A-Za-z0-9._%+\-]{1,64})[ ]?(?:\[at\]|\(at\)|at)[ ]?(?<domain>(?:[A-Za-z0-9\-]{1,63}\.)*[A-Za-z0-9\-]{1,63})[ ]?(?:\[dot\]|\(dot\)|dot)[ ]?(?<tld>[A-Za-z]{2,24})",
            RegexOptions.NonBacktracking | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
        private static partial Regex ObfuscatedPattern();
    }
}
