// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace AnointedAutomation.Agents.Terminal
{
    /// <summary>
    /// Reads the verdict of a cloud code review from its body: a verdict line first, and a <c>sha=</c> marker naming the
    /// commit it judged (for example <c>&lt;!-- claude-review sha=0a1b2c3 --&gt;</c>).
    /// </summary>
    public static class ReviewVerdictParser
    {
        private const string ApprovedText = "review: approved";
        private const string ChangesRequestedText = "changes requested";

        private static readonly Regex ShaPattern = new Regex("sha=([0-9a-f]{7,40})", RegexOptions.CultureInvariant);

        /// <summary>
        /// Reads one review body.
        /// </summary>
        /// <param name="body">The review or comment body.</param>
        /// <returns>
        /// The verdict, or null when the body has no <c>sha=</c> marker or its FIRST non-blank line says neither
        /// <c>review: approved</c> nor <c>changes requested</c>; an author reply that quotes a verdict on a later line is not a verdict.
        /// </returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="body"/> is null.</exception>
        public static ReviewVerdict? Parse(string body)
        {
            if (body == null)
            {
                throw new ArgumentNullException(nameof(body));
            }

            Match sha = ShaPattern.Match(body);
            if (!sha.Success)
            {
                return null;
            }

            string firstLine = FirstNonBlankLine(body);
            if (firstLine.Contains(ApprovedText, StringComparison.Ordinal))
            {
                return new ReviewVerdict(ReviewVerdictKind.Approved, sha.Groups[1].Value, body);
            }

            if (firstLine.Contains(ChangesRequestedText, StringComparison.Ordinal))
            {
                return new ReviewVerdict(ReviewVerdictKind.ChangesRequested, sha.Groups[1].Value, body);
            }

            return null;
        }

        /// <summary>
        /// Finds the newest verdict that judged the given head commit.
        /// </summary>
        /// <param name="bodiesOldestFirst">Review bodies in the order they were posted.</param>
        /// <param name="headSha">The full sha of the pull request head.</param>
        /// <returns>The newest verdict whose sha is a prefix of <paramref name="headSha"/>, or null when none judged this head.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static ReviewVerdict? LatestForHead(IReadOnlyList<string> bodiesOldestFirst, string headSha)
        {
            if (bodiesOldestFirst == null)
            {
                throw new ArgumentNullException(nameof(bodiesOldestFirst));
            }

            if (headSha == null)
            {
                throw new ArgumentNullException(nameof(headSha));
            }

            for (int index = bodiesOldestFirst.Count - 1; index >= 0; index--)
            {
                ReviewVerdict? verdict = Parse(bodiesOldestFirst[index]);
                if (verdict != null && headSha.StartsWith(verdict.Sha, StringComparison.Ordinal))
                {
                    return verdict;
                }
            }

            return null;
        }

        private static string FirstNonBlankLine(string body)
        {
            foreach (string line in body.Split('\n'))
            {
                if (!string.IsNullOrWhiteSpace(line))
                {
                    return line;
                }
            }

            return string.Empty;
        }
    }
}
