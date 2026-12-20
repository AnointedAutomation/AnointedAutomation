// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace AnointedAutomation.AiUseGuard.Detectors
{
    /// <summary>
    /// Finds a US-style street address or a PO box. An address needs a house number, one to four capitalised street
    /// name words, a street suffix such as <c>St</c>, <c>Ave</c> or <c>Blvd</c>, and it takes the optional unit, city,
    /// state and ZIP that follow when they are written, so <c>123 Main St Apt 4, Springfield, IL 62704</c> is one
    /// match with the exact span of the whole address. A PO box such as <c>PO Box 12</c> is a match on its own.
    /// <para>
    /// Precision is limited on purpose. Only US forms with an English suffix are known, the house number is required so
    /// a business name that carries a suffix is not an address, and the street name words must be capitalised. A
    /// missing unit or an unusual state name can shorten a match, and a short street name can be part of a company
    /// name; the detector prefers a false positive to a missed address. Every match carries a confidence, so a caller
    /// can drop the weaker ones, and the policy's <c>MinConfidence</c> setting does the same for a whole guard.
    /// </para>
    /// </summary>
    public sealed partial class AddressDetector : IDetector
    {
        /// <summary>The confidence of a street address.</summary>
        private const double StreetConfidence = 0.85;

        /// <summary>The confidence of a PO box.</summary>
        private const double PoBoxConfidence = 0.90;

        /// <summary>The unit labels an address can carry, the longest first so a prefix never wins.</summary>
        private static readonly string[] UnitLabels = { "Apartment", "Apt", "Suite", "Ste", "Unit" };

        /// <summary>The fifty states and the District of Columbia, as a two-letter code after a city.</summary>
        private static readonly HashSet<string> States = new HashSet<string>(StringComparer.Ordinal)
        {
            "AL", "AK", "AZ", "AR", "CA", "CO", "CT", "DE", "DC", "FL", "GA", "HI", "ID", "IL", "IN", "IA", "KS",
            "KY", "LA", "ME", "MD", "MA", "MI", "MN", "MS", "MO", "MT", "NE", "NV", "NH", "NJ", "NM", "NY", "NC",
            "ND", "OH", "OK", "OR", "PA", "RI", "SC", "SD", "TN", "TX", "UT", "VT", "VA", "WA", "WV", "WI", "WY"
        };

        /// <summary>
        /// The street part of an address: a house number, an optional direction, one to four capitalised street name
        /// words and a suffix with an optional full stop. The longer suffix comes first in every pair so a prefix never
        /// wins.
        /// </summary>
        /// <returns>The compiled pattern.</returns>
        [GeneratedRegex(
            @"[0-9]{1,6}\s+(?:(?:NE|NW|SE|SW|N|S|E|W)\s+)?(?:[A-Z][A-Za-z'\-]*\s+){1,4}(?:Street|St|Avenue|Ave|Boulevard|Blvd|Road|Rd|Lane|Ln|Drive|Dr|Court|Ct|Terrace|Ter|Circle|Cir|Parkway|Pkwy|Highway|Hwy|Place|Pl|Way)\.?",
            RegexOptions.NonBacktracking | RegexOptions.CultureInvariant)]
        private static partial Regex StreetPattern();

        /// <summary>The pattern of a PO box, such as <c>PO Box 12</c> or <c>P.O. Box 99</c>, in any case.</summary>
        /// <returns>The compiled pattern.</returns>
        [GeneratedRegex(
            @"\bP\.?\s?O\.?\s?Box\s[0-9]{1,8}\b",
            RegexOptions.NonBacktracking | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
        private static partial Regex PoBoxPattern();

        /// <summary>Creates the detector.</summary>
        public AddressDetector()
        {
        }

        /// <summary>The stable detector id.</summary>
        public string Id { get { return DetectorIds.Address; } }

        /// <summary>The category of every match.</summary>
        public RedactionCategory category { get { return RedactionCategory.StreetAddress; } }

        /// <summary>Masks what it finds; it never blocks the prompt.</summary>
        public SensitiveContentAction action { get { return SensitiveContentAction.Mask; } }

        /// <summary>
        /// Finds every street address and PO box in the prompt.
        /// </summary>
        /// <param name="text">The prompt. Not null; a blank prompt gives no match.</param>
        /// <returns>One match per address, ordered by start, and by length descending at the same start.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
        public IReadOnlyList<Detection> Detect(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            List<Detection> matches = new List<Detection>();
            foreach (Match match in StreetPattern().Matches(text))
            {
                if (!IsStartBoundary(text, match.Index))
                {
                    continue;
                }

                int coreEnd = match.Index + match.Length;
                if (!IsBoundary(text, coreEnd))
                {
                    continue;
                }

                int end = ExtendUnit(text, coreEnd);
                end = ExtendCityStateZip(text, end);
                matches.Add(new Detection(
                    DetectorIds.Address,
                    category,
                    match.Index,
                    end - match.Index,
                    text.Substring(match.Index, end - match.Index),
                    StreetConfidence));
            }

            foreach (Match match in PoBoxPattern().Matches(text))
            {
                matches.Add(new Detection(
                    DetectorIds.Address,
                    category,
                    match.Index,
                    match.Length,
                    match.Value,
                    PoBoxConfidence));
            }

            matches.Sort(CompareMatches);
            return matches.AsReadOnly();
        }

        /// <summary>Tells whether the character before a house number starts the word.</summary>
        /// <param name="text">The prompt.</param>
        /// <param name="start">The offset of the house number.</param>
        /// <returns>False when a letter or a digit comes before it, as in <c>A12 Main St</c>.</returns>
        private static bool IsStartBoundary(string text, int start)
        {
            return start == 0 || !char.IsLetterOrDigit(text[start - 1]);
        }

        /// <summary>Tells whether the character after a street suffix ends the word.</summary>
        /// <param name="text">The prompt.</param>
        /// <param name="end">The exclusive end of the street match.</param>
        /// <returns>False when a letter or a digit follows, as in <c>123 Main Stand</c>.</returns>
        private static bool IsBoundary(string text, int end)
        {
            return end >= text.Length || !char.IsLetterOrDigit(text[end]);
        }

        /// <summary>Extends an address over an optional unit, such as <c>Apt 4</c>, <c>Ste. 200</c> or <c>#4</c>.</summary>
        /// <param name="text">The prompt.</param>
        /// <param name="end">The exclusive end of the street match.</param>
        /// <returns>The new exclusive end, or <paramref name="end"/> when no full unit follows.</returns>
        private static int ExtendUnit(string text, int end)
        {
            if (end >= text.Length)
            {
                return end;
            }

            int index = SkipSpaces(text, end);
            if (index < text.Length && text[index] == '#')
            {
                int hashValue = MatchUnitValue(text, SkipSpaces(text, index + 1));
                if (hashValue < 0)
                {
                    return end;
                }

                return hashValue;
            }

            if (index == end)
            {
                return end;
            }

            int labelEnd = MatchUnitLabel(text, index);
            if (labelEnd < 0)
            {
                return end;
            }

            index = labelEnd;
            if (index < text.Length && text[index] == '.')
            {
                index++;
            }

            int valueEnd = MatchUnitValue(text, SkipSpaces(text, index));
            if (valueEnd < 0)
            {
                return end;
            }

            return valueEnd;
        }

        /// <summary>Matches a unit label at an offset.</summary>
        /// <param name="text">The prompt.</param>
        /// <param name="start">The offset to match at.</param>
        /// <returns>The offset after the label, or -1 for no label.</returns>
        private static int MatchUnitLabel(string text, int start)
        {
            for (int index = 0; index < UnitLabels.Length; index++)
            {
                string label = UnitLabels[index];
                if (start + label.Length > text.Length)
                {
                    continue;
                }

                if (string.Compare(text, start, label, 0, label.Length, StringComparison.OrdinalIgnoreCase) != 0)
                {
                    continue;
                }

                int after = start + label.Length;
                if (after >= text.Length || !char.IsLetterOrDigit(text[after]))
                {
                    return after;
                }
            }

            return -1;
        }

        /// <summary>Matches the value of a unit, such as <c>4</c> or <c>12B</c>, of at most six characters.</summary>
        /// <param name="text">The prompt.</param>
        /// <param name="start">The offset to match at.</param>
        /// <returns>The offset after the value, or -1 for none.</returns>
        private static int MatchUnitValue(string text, int start)
        {
            int index = start;
            while (index < text.Length && index - start < 6 && IsUnitValueChar(text[index]))
            {
                index++;
            }

            if (index == start)
            {
                return -1;
            }

            if (index < text.Length && IsUnitValueChar(text[index]))
            {
                return -1;
            }

            return index;
        }

        /// <summary>Tells whether a character is part of a unit value.</summary>
        /// <param name="value">The character.</param>
        /// <returns>True for a letter, a digit or a hyphen.</returns>
        private static bool IsUnitValueChar(char value)
        {
            return char.IsLetterOrDigit(value) || value == '-';
        }

        /// <summary>Extends an address over an optional <c>, City</c>, <c>, ST</c> and ZIP, with or without ZIP+4.</summary>
        /// <param name="text">The prompt.</param>
        /// <param name="end">The exclusive end of the address so far.</param>
        /// <returns>The new exclusive end, or <paramref name="end"/> when no complete tail follows.</returns>
        private static int ExtendCityStateZip(string text, int end)
        {
            int comma = SkipSpaces(text, end);
            if (comma >= text.Length || text[comma] != ',')
            {
                return end;
            }

            int cityStart = SkipSpaces(text, comma + 1);
            int cityEnd = MatchCity(text, cityStart);
            if (cityEnd < 0)
            {
                return end;
            }

            int stateEnd = HandleStateAndZip(text, cityEnd);
            if (stateEnd < 0)
            {
                return end;
            }

            return stateEnd;
        }

        private static int HandleStateAndZip(string text, int cityEnd)
        {
            int stateComma = SkipSpaces(text, cityEnd);
            if (stateComma >= text.Length || text[stateComma] != ',')
            {
                if (cityEnd == text.Length)
                {
                    return cityEnd;
                }

                return -1;
            }

            int stateStart = SkipSpaces(text, stateComma + 1);
            if (stateStart + 2 > text.Length)
            {
                return -1;
            }

            if (!States.Contains(text.Substring(stateStart, 2)))
            {
                return -1;
            }

            int stateEnd = stateStart + 2;
            if (stateEnd < text.Length && char.IsLetterOrDigit(text[stateEnd]))
            {
                return -1;
            }

            int zipEnd = MatchZip(text, SkipSpaces(text, stateEnd));
            if (zipEnd >= 0)
            {
                return zipEnd;
            }

            return stateEnd;
        }

        /// <summary>Matches a city name of one to three capitalised words at an offset.</summary>
        /// <param name="text">The prompt.</param>
        /// <param name="start">The offset to match at.</param>
        /// <returns>The offset after the city, or -1 for none.</returns>
        private static int MatchCity(string text, int start)
        {
            int index = start;
            int words = 0;
            int end = start;
            while (words < 3 && index < text.Length && IsUpperAt(text, index))
            {
                index = AdvancePastCityWord(text, index);
                words++;
                end = index;
                if (!HasNextCityWord(text, index))
                {
                    break;
                }
            }

            if (words == 0)
            {
                return -1;
            }

            return end;
        }

        private static bool IsUpperAt(string text, int offset)
        {
            return offset < text.Length && char.IsUpper(text[offset]);
        }

        private static int AdvancePastCityWord(string text, int start)
        {
            int index = start + 1;
            while (index < text.Length && IsCityChar(text[index]))
            {
                index++;
            }

            return index;
        }

        private static bool HasNextCityWord(string text, int offset)
        {
            if (offset >= text.Length)
            {
                return false;
            }

            if (text[offset] != ' ')
            {
                return false;
            }

            int next = offset + 1;
            return next < text.Length && char.IsUpper(text[next]);
        }

        /// <summary>Tells whether a character continues a city word.</summary>
        /// <param name="value">The character.</param>
        /// <returns>True for a letter, an apostrophe or a hyphen.</returns>
        private static bool IsCityChar(char value)
        {
            return char.IsLetter(value) || value == '\'' || value == '-';
        }

        /// <summary>Matches a five-digit ZIP with an optional four-digit extension at an offset.</summary>
        /// <param name="text">The prompt.</param>
        /// <param name="start">The offset to match at.</param>
        /// <returns>The offset after the ZIP, or -1 for none.</returns>
        private static int MatchZip(string text, int start)
        {
            int end = ExtractZipEnd(text, start);
            if (end < 0)
            {
                return -1;
            }

            if (end < text.Length && char.IsDigit(text[end]))
            {
                return -1;
            }

            return end;
        }

        private static int ExtractZipEnd(string text, int start)
        {
            int index = start;
            while (index < text.Length && index - start < 5 && char.IsDigit(text[index]))
            {
                index++;
            }

            if (index - start != 5)
            {
                return -1;
            }

            int end = index;
            if (TryExtendZip(text, end, out int extensionEnd))
            {
                end = extensionEnd;
            }

            return end;
        }

        private static bool TryExtendZip(string text, int end, out int extensionEnd)
        {
            extensionEnd = end;
            if (end + 1 < text.Length && text[end] == '-' && char.IsDigit(text[end + 1]))
            {
                int extension = end + 1;
                int count = 0;
                while (extension < text.Length && count < 4 && char.IsDigit(text[extension]))
                {
                    extension++;
                    count++;
                }

                if (count == 4)
                {
                    extensionEnd = extension;
                    return true;
                }
            }

            return false;
        }

        /// <summary>Skips the whitespace at an offset.</summary>
        /// <param name="text">The prompt.</param>
        /// <param name="index">The offset.</param>
        /// <returns>The offset of the first character that is not whitespace.</returns>
        private static int SkipSpaces(string text, int index)
        {
            int cursor = index;
            while (cursor < text.Length && char.IsWhiteSpace(text[cursor]))
            {
                cursor++;
            }

            return cursor;
        }

        /// <summary>Orders the matches by their start, and by length descending at the same start.</summary>
        /// <param name="left">The first match.</param>
        /// <param name="right">The second match.</param>
        /// <returns>A negative number, zero or a positive number.</returns>
        private static int CompareMatches(Detection left, Detection right)
        {
            int result = left.start.CompareTo(right.start);
            if (result != 0)
            {
                return result;
            }

            return right.length.CompareTo(left.length);
        }
    }
}
