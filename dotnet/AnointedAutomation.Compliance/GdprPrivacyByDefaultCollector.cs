// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.EvidenceFindingLimits;
using static AnointedAutomation.Utility.Text.TextSegments;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Checks that privacy settings default to off, so no more data is processed than the data subject chose.
    /// </summary>
    internal sealed class GdprPrivacyByDefaultCollector : GdprCollector
    {

        /// <summary>
        /// Matches a line that turns something on, so only a line that assigns true is split into the segments of the
        /// names it holds.
        /// </summary>
        private static readonly Regex AssignedTruePattern = new Regex(
            @"(?:=|:)\s*true\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// The prefixes that start a comment line, which documents a setting rather than declaring one.
        /// </summary>
        private static readonly string[] CommentPrefixes = { "//", "/*", "*", "#", "<!--" };

        /// <summary>
        /// The extensions in which <c>name: true</c> is a named argument of a call and not a key of a literal.
        /// </summary>
        private static readonly string[] NamedArgumentExtensions = { ".cs", ".swift", ".kt", ".kts" };

        /// <summary>
        /// The opt-out markers that are written as two adjacent segments of a setting name.
        /// </summary>
        private static readonly HashSet<string> OptOutSegmentPairs = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "optout", "optedout"
        };

        /// <summary>
        /// The words that mark a setting name as an opt-out flag, matched as a whole segment of the name. For such a
        /// flag, true switches the processing off, so it is the privacy-protective state.
        /// </summary>
        private static readonly HashSet<string> OptOutSegments = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "optout", "optedout", "unsubscribed", "suppressed", "disabled"
        };

        /// <summary>
        /// The privacy toggles that are written as two adjacent segments of a setting name.
        /// </summary>
        private static readonly HashSet<string> PrivacySegmentPairs = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "sharedata", "analyticsconsent"
        };

        /// <summary>
        /// The privacy toggles a setting name can carry, matched only as a whole segment of the name.
        /// </summary>
        private static readonly HashSet<string> PrivacySegments = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "marketing", "tracking", "advertising", "profiling", "newsletter", "consent"
        };

        /// <summary>
        /// Matches the text before an assignment when it is a member or index access on an existing object
        /// (<c>settings.Flag</c>, <c>flags["X"]</c>), which sets state at run time. A member of <c>this</c>, <c>self</c> or
        /// <c>base</c> is the object declaring its own default, so it is not matched. A bare name, a typed declaration and
        /// an initializer entry such as <c>["X"] = true</c> inside an object creation are not matched either.
        /// </summary>
        private static readonly Regex RuntimeAssignmentTargetPattern = new Regex(
            @"^\s*(?!(?:this|self|base)\b)[A-Za-z_@$][A-Za-z0-9_@$]*(?:\.[A-Za-z_@$][A-Za-z0-9_@$]*|\[[^\]]*\])+\s*$",
            RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        public GdprPrivacyByDefaultCollector(GdprProjectScan scan)
            : base(scan)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "GDPR-PRIVACY-BY-DEFAULT";

        /// <summary>
        /// Reports every privacy-related setting that is on unless the data subject turns it off.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            int total = 0;
            foreach (ScannedFile file in Scan.CodeFiles())
            {
                // A test fixture is not a runtime default: a flag catalog guard names marketing flags to prove the
                // catalog, so the path rule the other framework collectors use also applies here.
                if (TestSourcePath.IsTestSource(file.Path))
                {
                    continue;
                }

                string[] lines = file.Text.Split('\n');
                for (int i = 0; i < lines.Length; i++)
                {
                    if (!IsPrivacySettingDefaultOn(lines[i], file.Path))
                    {
                        continue;
                    }

                    total++;
                    if (result.Findings.Count < MaxFindings)
                    {
                        result.Findings.Add(InFile(
                            file.Path,
                            i + 1,
                            FindingSeverity.High,
                            "A privacy-related setting defaults to true, so processing happens without an explicit choice."));
                    }
                }
            }

            if (total > MaxFindings)
            {
                result.Findings.Add(At(
                    FindingSeverity.High,
                    "The scan stopped listing defaulted settings after " + MaxFindings + "; " + (total - MaxFindings) + " more were found.",
                    null));
            }

            if (total > 0)
            {
                result.status = ControlStatus.Fail;
                return;
            }

            Pass(result, "No marketing, tracking, advertising, profiling, newsletter, sharing or consent setting defaults to true.");
        }

        /// <summary>
        /// Tells whether a setting name carries a privacy toggle as a whole segment. A name that also carries an opt-out
        /// marker (<c>marketingOptOut</c>) is an opt-out flag: true turns the processing off, so it is not reported.
        /// </summary>
        /// <param name="name">The setting name, or null when no name could be read.</param>
        /// <returns>True when the name is a privacy setting.</returns>
        internal static bool IsPrivacyName(string? name)
        {
            if (name == null)
            {
                return false;
            }

            List<string> segments = SegmentsOf(name);
            return !RemovesTrackingParameters(segments) && HasProcessingDefault(segments);
        }

        /// <summary>Checks a setting name for a privacy switch without an opt-out marker.</summary>
        /// <param name="segments">The words in the setting name in source order.</param>
        /// <returns>True when enabling the switch starts processing personal data.</returns>
        private static bool HasProcessingDefault(List<string> segments)
        {
            bool hasPrivacySegment = false;
            bool hasOptOutMarker = false;
            for (int i = 0; i < segments.Count; i++)
            {
                if (PrivacySegments.Contains(segments[i]))
                {
                    hasPrivacySegment = true;
                }

                if (i + 1 < segments.Count && PrivacySegmentPairs.Contains(segments[i] + segments[i + 1]))
                {
                    hasPrivacySegment = true;
                }

                if (OptOutSegments.Contains(segments[i]))
                {
                    hasOptOutMarker = true;
                }

                if (i + 1 < segments.Count && OptOutSegmentPairs.Contains(segments[i] + segments[i + 1]))
                {
                    hasOptOutMarker = true;
                }
            }

            return hasPrivacySegment && !hasOptOutMarker;
        }

        /// <summary>
        /// Tells whether a character can be part of a setting name: a letter, a digit or the punctuation a name may hold.
        /// </summary>
        /// <param name="value">The character to read.</param>
        /// <returns>True when the character can be part of a name.</returns>
        private static bool IsNameCharacter(char value)
        {
            return char.IsLetterOrDigit(value) || value == '_' || value == '.' || value == '$' || value == '@';
        }

        /// <summary>
        /// Tells whether <c>name: true</c> in a file is a named argument of a call, which it is in C#, Swift and Kotlin
        /// and is not in a JavaScript, TypeScript or Python object literal.
        /// </summary>
        /// <param name="path">The repository relative path of the file.</param>
        /// <returns>True when the colon names an argument.</returns>
        private static bool IsNamedArgumentLanguage(string path)
        {
            return NamedArgumentExtensions.Any(extension => path.EndsWith(extension, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Tells whether a line turns on a setting whose name carries a privacy toggle as a whole segment, so an
        /// internal operational flag such as an analytics rollup job is not read as a user privacy setting. A comment
        /// documents a setting without declaring it, a <c>name: true</c> in C#, Swift or Kotlin is a named argument of a
        /// call, and a <c>settings.Flag = true;</c> statement sets state at run time, so none of the three is a default.
        /// </summary>
        /// <param name="line">The line to read.</param>
        /// <param name="path">The repository relative path of the file, which decides how <c>name: true</c> reads.</param>
        /// <returns>True when a privacy setting on the line is assigned true.</returns>
        private static bool IsPrivacySettingDefaultOn(string line, string path)
        {
            string trimmed = line.TrimStart();
            if (CommentPrefixes.Any(prefix => trimmed.StartsWith(prefix, StringComparison.Ordinal)))
            {
                return false;
            }

            bool colonIsNamedArgument = IsNamedArgumentLanguage(path);
            foreach (int index in AssignedTruePattern.ReadMatches(line).Select(match => match.Index))
            {
                if (colonIsNamedArgument && line[index] == ':')
                {
                    continue;
                }

                if (RuntimeAssignmentTargetPattern.CheckedIsMatch(line.Substring(0, index)))
                {
                    continue;
                }

                if (IsPrivacyName(NameBeforeAssignment(line, index)))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Reads the name that the assignment operator at <paramref name="index"/> turns on: the identifier or the
        /// quoted key just before the operator. The privacy word must therefore belong to the setting that is assigned
        /// true, so a privacy flag set to false on the same line as an operational flag set to true is not read as on.
        /// </summary>
        /// <param name="line">The line to read.</param>
        /// <param name="index">The index of the assignment operator.</param>
        /// <returns>The assigned name, or null when the line holds none.</returns>
        private static string? NameBeforeAssignment(string line, int index)
        {
            int end = PreviousNameEnd(line, index);
            if (end < 0)
            {
                return null;
            }

            char last = line[end];
            if (last == ']')
            {
                int bracket = line.LastIndexOf('[', end);
                return bracket < 0 ? null : line.Substring(bracket + 1, end - bracket - 1);
            }

            if (last == '"' || last == '\'')
            {
                int quote = line.LastIndexOf(last, end - 1);
                return quote < 0 ? null : line.Substring(quote + 1, end - quote - 1);
            }

            int start = end;
            while (start >= 0 && IsNameCharacter(line[start]))
            {
                start--;
            }

            return start == end ? null : line.Substring(start + 1, end - start);
        }

        private static int PreviousNameEnd(string line, int index)
        {
            int end = SkipSpaces(line, index - 1);
            // A property declaration puts its accessors between the name and the default.
            while (end >= 0 && line[end] == '}')
            {
                int brace = line.LastIndexOf('{', end);
                if (brace < 0)
                {
                    return -1;
                }

                end = SkipSpaces(line, brace - 1);
            }
            return end;
        }

        /// <summary>Recognizes a setting dedicated to removing tracking parameters.</summary>
        /// <param name="segments">The words in the setting name in source order.</param>
        /// <returns>True only for the removal setting alone. Compound names still require a privacy check.</returns>
        private static bool RemovesTrackingParameters(List<string> segments)
        {
            return segments.Count == 3
                && (string.Equals(segments[0], "remove", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(segments[0], "strip", StringComparison.OrdinalIgnoreCase))
                && string.Equals(segments[1], "tracking", StringComparison.OrdinalIgnoreCase)
                && string.Equals(segments[2], "parameters", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Splits a line into the word segments of the names it holds, so a toggle is matched as a whole segment and not
        /// as a substring: <c>ANALYTICS_ROLLUP_ENABLED</c> holds <c>analytics</c> and <c>rollup</c> but no privacy
        /// toggle, while <c>AnalyticsConsent</c> holds <c>consent</c>.
        /// </summary>
        /// <param name="line">The line to split.</param>
        /// <returns>The segments, in the order they appear.</returns>
        private static List<string> SegmentsOf(string line)
        {
            List<string> segments = new List<string>();
            StringBuilder current = new StringBuilder();
            for (int i = 0; i < line.Length; i++)
            {
                char value = line[i];
                if (!char.IsLetterOrDigit(value))
                {
                    Flush(segments, current);
                    continue;
                }

                if (current.Length > 0)
                {
                    char previous = line[i - 1];
                    bool startsSegment = char.IsUpper(value)
                        && (char.IsLower(previous) || char.IsDigit(previous)
                            || (char.IsUpper(previous) && i + 1 < line.Length && char.IsLower(line[i + 1])));
                    if (startsSegment)
                    {
                        Flush(segments, current);
                    }
                }

                current.Append(value);
            }

            Flush(segments, current);
            return segments;
        }

        private static int SkipSpaces(string line, int end)
        {
            while (end >= 0 && char.IsWhiteSpace(line[end]))
            {
                end--;
            }
            return end;
        }
    }
}
