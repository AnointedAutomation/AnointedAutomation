// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace AnointedAutomation.AiUseGuard.Detectors
{
    /// <summary>
    /// Finds US Social Security numbers in the dashed and spaced forms, and in the nine bare digits when its options
    /// allow them. A number is reported only when the Social Security Administration could have issued it: the area is
    /// not <c>000</c>, <c>666</c> or <c>900</c> to <c>999</c>, the group is not <c>00</c> and the serial is not
    /// <c>0000</c>. A cue such as <c>SSN</c> or <c>social security</c> within 32 characters before the number raises
    /// the confidence.
    /// </summary>
    /// <remarks>
    /// A dashed number reports 0.90, a spaced one 0.85 and a bare one 0.60; a nearby cue adds 0.09. The detector is
    /// deterministic: the same text gives the same matches with the same spans.
    /// </remarks>
    public sealed partial class SsnDetector : IDetector
    {
        /// <summary>How much a nearby cue adds to a number's confidence.</summary>
        private const double ContextKeywordBonus = 0.09;

        /// <summary>How far before a number a cue must end.</summary>
        private const int ContextWindow = 32;

        /// <summary>The confidence of a dashed number.</summary>
        private const double DashedConfidence = 0.90;

        /// <summary>The length of the longest cue, so the search window can hold all of it.</summary>
        private const int LongestKeyword = 15;

        /// <summary>The confidence of a spaced number.</summary>
        private const double SpacedConfidence = 0.85;

        /// <summary>The confidence of a bare nine-digit number.</summary>
        private const double UndashedConfidence = 0.60;

        private readonly bool _allowUndashed;
        private readonly bool _useContextKeywords;

        /// <summary>Creates the detector from its required settings.</summary>
        /// <param name="options">The settings. Not null.</param>
        /// <exception cref="ArgumentNullException"><paramref name="options"/> is null.</exception>
        public SsnDetector(SsnDetectorOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            _allowUndashed = options.AllowUndashed;
            _useContextKeywords = options.UseContextKeywords;
        }

        /// <summary>Masks what it finds; it never blocks the prompt.</summary>
        public SensitiveContentAction action { get { return SensitiveContentAction.Mask; } }

        /// <summary>The category of every match.</summary>
        public RedactionCategory category { get { return RedactionCategory.SocialSecurityNumber; } }

        /// <summary>The stable detector id, <see cref="DetectorIds.Ssn"/>.</summary>
        public string Id { get { return DetectorIds.Ssn; } }

        /// <summary>Finds every issued Social Security number in the text.</summary>
        /// <param name="text">The text to scan. Not null; an empty text gives an empty list.</param>
        /// <returns>One match per number, ordered by start, then by length from longest to shortest.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
        public IReadOnlyList<Detection> Detect(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            List<Detection> matches = new List<Detection>();
            foreach (Match match in SeparatedPattern().Matches(text))
            {
                double confidence = match.Value[3] == '-' ? DashedConfidence : SpacedConfidence;
                AddIfIssued(matches, text, match, confidence);
            }

            if (_allowUndashed)
            {
                foreach (Match match in UndashedPattern().Matches(text))
                {
                    AddIfIssued(matches, text, match, UndashedConfidence);
                }
            }

            matches.Sort(CompareMatches);
            return matches.AsReadOnly();
        }

        /// <summary>Adds one match when its groups are issued and its boundary is clean.</summary>
        /// <param name="matches">The list to add to.</param>
        /// <param name="text">The text that was scanned.</param>
        /// <param name="match">The pattern match.</param>
        /// <param name="confidence">The confidence of the form that matched.</param>
        private void AddIfIssued(
            List<Detection> matches,
            string text,
            Match match,
            double confidence)
        {
            string value = match.Value;
            if (!IsIssued(value)
                || !HasCleanBoundary(text, match.Index, match.Length))
            {
                return;
            }

            if (_useContextKeywords && HasContextKeyword(text, match.Index))
            {
                confidence += ContextKeywordBonus;
            }

            matches.Add(new Detection(
                DetectorIds.Ssn,
                RedactionCategory.SocialSecurityNumber,
                match.Index,
                match.Length,
                value,
                confidence));
        }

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
        /// Tells whether the text around a match is a boundary. A digit, letter or underscore on either side, or a
        /// hyphen that joins another digit, means the match is part of a longer number.
        /// </summary>
        /// <param name="text">The text that was scanned.</param>
        /// <param name="start">The 0-based start of the match.</param>
        /// <param name="length">The length of the match.</param>
        /// <returns>True when neither side continues the number.</returns>
        private static bool HasCleanBoundary(string text, int start, int length)
        {
            return HasCleanStart(text, start) && HasCleanEnd(text, start + length);
        }

        private static bool HasCleanEnd(string text, int end)
        {
            if (end >= text.Length)
            {
                return true;
            }

            char after = text[end];
            if (char.IsLetterOrDigit(after) || after == '_')
            {
                return false;
            }

            return after != '-' || end + 1 >= text.Length || !char.IsDigit(text[end + 1]);
        }

        private static bool HasCleanStart(string text, int start)
        {
            if (start == 0)
            {
                return true;
            }

            char before = text[start - 1];
            if (char.IsLetterOrDigit(before) || before == '_')
            {
                return false;
            }

            return before != '-' || start <= 1 || !char.IsDigit(text[start - 2]);
        }

        /// <summary>Tells whether a cue ends within 32 characters before a match.</summary>
        /// <param name="text">The text that was scanned.</param>
        /// <param name="matchStart">The 0-based start of the match.</param>
        /// <returns>True for <c>SSN</c> or <c>social security</c> as whole words.</returns>
        private static bool HasContextKeyword(string text, int matchStart)
        {
            int from = matchStart - ContextWindow - LongestKeyword;
            if (from < 0)
            {
                from = 0;
            }

            int length = matchStart - from;
            if (length <= 0)
            {
                return false;
            }

            return HasKeyword(text, from, length, matchStart, "ssn")
                || HasKeyword(text, from, length, matchStart, "social security");
        }

        /// <summary>Tells whether one cue appears as a whole word near a match.</summary>
        /// <param name="text">The text that was scanned.</param>
        /// <param name="from">The first index of the search window.</param>
        /// <param name="length">The length of the search window.</param>
        /// <param name="matchStart">The 0-based start of the match.</param>
        /// <param name="keyword">The cue to look for.</param>
        /// <returns>True when the cue ends from 0 to 32 characters before the match.</returns>
        private static bool HasKeyword(
            string text,
            int from,
            int length,
            int matchStart,
            string keyword)
        {
            int index = text.IndexOf(keyword, from, length, StringComparison.OrdinalIgnoreCase);
            while (index >= 0)
            {
                int end = index + keyword.Length;
                bool startIsWordBoundary = index == 0 || !char.IsLetterOrDigit(text[index - 1]);
                bool endIsWordBoundary = end >= text.Length || !char.IsLetterOrDigit(text[end]);
                if (startIsWordBoundary
                    && endIsWordBoundary
                    && end <= matchStart
                    && end >= matchStart - ContextWindow)
                {
                    return true;
                }

                int next = index + 1;
                if (next >= from + length)
                {
                    break;
                }

                index = text.IndexOf(keyword, next, from + length - next, StringComparison.OrdinalIgnoreCase);
            }

            return false;
        }

        /// <summary>Tells whether the three groups can be an issued number.</summary>
        /// <param name="value">The matched number, dashed, spaced or bare.</param>
        /// <returns>False for an unissued area, group or serial.</returns>
        private static bool IsIssued(string value)
        {
            string area;
            string group;
            string serial;
            if (value.Length == 11)
            {
                area = value.Substring(0, 3);
                group = value.Substring(4, 2);
                serial = value.Substring(7, 4);
            }
            else
            {
                area = value.Substring(0, 3);
                group = value.Substring(3, 2);
                serial = value.Substring(5, 4);
            }

            if (string.Equals(area, "000", StringComparison.Ordinal)
                || string.Equals(area, "666", StringComparison.Ordinal)
                || area[0] == '9')
            {
                return false;
            }
            if (string.Equals(group, "00", StringComparison.Ordinal))
            {
                return false;
            }

            return !string.Equals(serial, "0000", StringComparison.Ordinal);
        }

        /// <summary>The pattern of a dashed or spaced number: <c>AAA-GG-SSSS</c> or <c>AAA GG SSSS</c>.</summary>
        [GeneratedRegex(
            @"(?:[0-9]{3}-[0-9]{2}-[0-9]{4}|[0-9]{3} [0-9]{2} [0-9]{4})",
            RegexOptions.NonBacktracking | RegexOptions.CultureInvariant)]
        private static partial Regex SeparatedPattern();

        /// <summary>The pattern of nine bare digits, used only when the options allow it.</summary>
        [GeneratedRegex(@"[0-9]{9}", RegexOptions.NonBacktracking | RegexOptions.CultureInvariant)]
        private static partial Regex UndashedPattern();
    }
}
