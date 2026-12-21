// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace AnointedAutomation.AiUseGuard.Detectors
{
    /// <summary>
    /// Finds US phone numbers in the common written forms and E.164 numbers. A US number is three groups with the same
    /// separator, or a parenthesised area code; an E.164 number starts with a plus and has 8 to 15 digits and no
    /// separator. The detector rejects an ISBN, a date and a fragment of a longer digit run, so a catalogue number or a
    /// date is not masked by mistake. A ten-digit number with separators is still a phone number to this detector, which
    /// is the safe direction.
    /// </summary>
    /// <remarks>
    /// An E.164 number reports a confidence of 0.90 and a US number 0.80. The detector is deterministic: the same text
    /// gives the same matches with the same spans.
    /// </remarks>
    public sealed partial class PhoneDetector : IDetector
    {
        /// <summary>The number of characters on each side of a match that can hold a date.</summary>
        private const int DateLookAhead = 10;

        /// <summary>The confidence of an E.164 number.</summary>
        private const double E164Confidence = 0.90;

        /// <summary>The number of characters before a match that can name an ISBN.</summary>
        private const int IsbnLookBehind = 8;

        /// <summary>The confidence of a US number.</summary>
        private const double UsConfidence = 0.80;

        /// <summary>Creates the detector. It has no settings, because the US and E.164 forms are fixed.</summary>
        public PhoneDetector()
        {
        }

        /// <summary>Masks what it finds; it never blocks the prompt.</summary>
        public SensitiveContentAction action { get { return SensitiveContentAction.Mask; } }

        /// <summary>The category of every match.</summary>
        public RedactionCategory category { get { return RedactionCategory.Phone; } }

        /// <summary>The stable detector id, <see cref="DetectorIds.Phone"/>.</summary>
        public string Id { get { return DetectorIds.Phone; } }

        /// <summary>Finds every phone number in the text.</summary>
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
            foreach (Match match in E164Pattern().Matches(text))
            {
                AddIfValid(matches, text, match, E164Confidence);
            }

            foreach (Match match in ParenthesizedPattern().Matches(text))
            {
                AddIfValid(matches, text, match, UsConfidence);
            }

            foreach (Match match in PlainPattern().Matches(text))
            {
                AddIfSeparatorsMatch(matches, text, match);
            }

            matches.Sort(CompareMatches);
            return KeepNonOverlapping(matches);
        }

        private static void AddIfSeparatorsMatch(List<Detection> matches, string text, Match match)
        {
            if (string.Equals(
                match.Groups["sep1"].Value,
                match.Groups["sep2"].Value,
                StringComparison.Ordinal))
            {
                AddIfValid(matches, text, match, UsConfidence);
            }
        }

        /// <summary>Adds one match when its boundary, ISBN context and date context all pass.</summary>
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
            if (!HasCleanBoundary(text, match.Index, match.Length)
                || HasIsbnBefore(text, match.Index)
                || OverlapsDate(text, match.Index, match.Length))
            {
                return;
            }

            matches.Add(new Detection(
                DetectorIds.Phone,
                RedactionCategory.Phone,
                match.Index,
                match.Length,
                match.Value,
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

        /// <summary>The pattern of an E.164 number: a plus, a nonzero first digit and 8 to 15 digits in total.</summary>
        [GeneratedRegex(@"[+][1-9][0-9]{7,14}", RegexOptions.NonBacktracking | RegexOptions.CultureInvariant)]
        private static partial Regex E164Pattern();

        /// <summary>
        /// Tells whether the text around a match is a boundary. A digit, letter or underscore on either side, or a
        /// hyphen that joins another digit, means the match is part of a longer token.
        /// </summary>
        /// <param name="text">The text that was scanned.</param>
        /// <param name="start">The 0-based start of the match.</param>
        /// <param name="length">The length of the match.</param>
        /// <returns>True when neither side continues the token.</returns>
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

        /// <summary>Tells whether the eight characters before a match name an ISBN.</summary>
        /// <param name="text">The text that was scanned.</param>
        /// <param name="start">The 0-based start of the match.</param>
        /// <returns>True when <c>ISBN</c> appears in the window, in any case.</returns>
        private static bool HasIsbnBefore(string text, int start)
        {
            int from = start - IsbnLookBehind;
            if (from < 0)
            {
                from = 0;
            }

            int length = start - from;
            if (length == 0)
            {
                return false;
            }

            return text.IndexOf("ISBN", from, length, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>The pattern of an ISO date, checked so a date near a match is not read as a phone number.</summary>
        [GeneratedRegex(@"[0-9]{4}-[0-9]{2}-[0-9]{2}", RegexOptions.NonBacktracking | RegexOptions.CultureInvariant)]
        private static partial Regex IsoDatePattern();

        /// <summary>Drops a match that shares a character with a longer match already kept.</summary>
        /// <param name="matches">The matches in document order.</param>
        /// <returns>The kept matches, in document order.</returns>
        private static IReadOnlyList<Detection> KeepNonOverlapping(List<Detection> matches)
        {
            List<Detection> kept = new List<Detection>(matches.Count);
            int end = 0;
            for (int i = 0; i < matches.Count; i++)
            {
                Detection match = matches[i];
                if (match.start < end)
                {
                    continue;
                }

                kept.Add(match);
                end = match.start + match.length;
            }

            return kept.AsReadOnly();
        }

        /// <summary>Tells whether one date match in a window covers part of the phone match.</summary>
        /// <param name="dates">The dates found in the window.</param>
        /// <param name="windowStart">The absolute index where the window starts.</param>
        /// <param name="start">The 0-based start of the phone match.</param>
        /// <param name="length">The length of the phone match.</param>
        /// <returns>True when a date and the phone match share a character.</returns>
        private static bool OverlapsAny(MatchCollection dates, int windowStart, int start, int length)
        {
            int phoneEnd = start + length;
            foreach (Match date in dates)
            {
                int dateStart = windowStart + date.Index;
                int dateEnd = dateStart + date.Length;
                if (dateStart < phoneEnd && start < dateEnd)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Tells whether a date pattern shares a character with a match.</summary>
        /// <param name="text">The text that was scanned.</param>
        /// <param name="start">The 0-based start of the match.</param>
        /// <param name="length">The length of the match.</param>
        /// <returns>True when a date in the window covers part of the match.</returns>
        private static bool OverlapsDate(string text, int start, int length)
        {
            int from = start - DateLookAhead;
            if (from < 0)
            {
                from = 0;
            }

            int to = start + length + DateLookAhead;
            if (to > text.Length)
            {
                to = text.Length;
            }

            int windowLength = to - from;
            if (windowLength <= 0)
            {
                return false;
            }

            string window = text.Substring(from, windowLength);
            return OverlapsAny(IsoDatePattern().Matches(window), from, start, length)
                || OverlapsAny(SlashDatePattern().Matches(window), from, start, length);
        }

        /// <summary>The pattern of a US number whose area code is in parentheses.</summary>
        [GeneratedRegex(
            @"(?:[+]?1[ .-])?\((?<area>[2-9][0-9]{2})\)[ ]?(?<exchange>[2-9][0-9]{2})(?<sep>[ .-])(?<line>[0-9]{4})",
            RegexOptions.NonBacktracking | RegexOptions.CultureInvariant)]
        private static partial Regex ParenthesizedPattern();

        /// <summary>The pattern of a US number with a separator between every pair of groups.</summary>
        [GeneratedRegex(
            @"(?:[+]?1[ .-])?(?<area>[2-9][0-9]{2})(?<sep1>[ .-])(?<exchange>[2-9][0-9]{2})(?<sep2>[ .-])(?<line>[0-9]{4})",
            RegexOptions.NonBacktracking | RegexOptions.CultureInvariant)]
        private static partial Regex PlainPattern();

        /// <summary>The pattern of a slash date, checked so a date near a match is not read as a phone number.</summary>
        [GeneratedRegex(@"[0-9]{2}/[0-9]{2}/[0-9]{4}", RegexOptions.NonBacktracking | RegexOptions.CultureInvariant)]
        private static partial Regex SlashDatePattern();
    }
}
