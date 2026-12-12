// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;

namespace AnointedAutomation.A11yAudit
{
    /// <summary>
    /// The 0 to 100 score of a page and of a site, from the failed findings only: 100 minus the weight of each failure,
    /// so a page with one critical and one serious failure scores 85. The weights are critical 10, serious 5, moderate 2
    /// and minor 1, in the same order as <see cref="A11yImpact"/>. A finding that needs review never moves the score,
    /// because nobody has decided it is a failure yet.
    /// </summary>
    public static class A11yScore
    {
        /// <summary>The weight of a critical finding.</summary>
        public const int CriticalWeight = 10;

        /// <summary>The weight of a serious finding.</summary>
        public const int SeriousWeight = 5;

        /// <summary>The weight of a moderate finding.</summary>
        public const int ModerateWeight = 2;

        /// <summary>The weight of a minor finding.</summary>
        public const int MinorWeight = 1;

        /// <summary>The largest score a page or a site can carry.</summary>
        public const int PerfectScore = 100;

        /// <summary>Reads the weight of an impact.</summary>
        /// <param name="impact">The impact. <see cref="A11yImpact.None"/> is rejected.</param>
        /// <returns>The weight.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The impact is <see cref="A11yImpact.None"/>.</exception>
        public static int Weight(A11yImpact impact)
        {
            switch (impact)
            {
                case A11yImpact.Critical:
                    return CriticalWeight;
                case A11yImpact.Serious:
                    return SeriousWeight;
                case A11yImpact.Moderate:
                    return ModerateWeight;
                case A11yImpact.Minor:
                    return MinorWeight;
                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(impact),
                        "A score needs an impact of Minor, Moderate, Serious or Critical, not None.");
            }
        }

        /// <summary>Scores one page: 100 minus the weight of each failed finding, never below zero.</summary>
        /// <param name="findings">The page findings. Not null.</param>
        /// <returns>The score, 0 to 100.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="findings"/> is null.</exception>
        public static int PageScore(IEnumerable<A11yFinding> findings)
        {
            if (findings == null)
            {
                throw new ArgumentNullException(nameof(findings));
            }

            int score = PerfectScore;
            foreach (A11yFinding finding in findings)
            {
                if (finding == null)
                {
                    throw new ArgumentException("A page score needs findings, not a null entry.", nameof(findings));
                }
                if (finding.status != A11yStatus.Failed)
                {
                    continue;
                }

                score -= Weight(finding.impact);
            }

            return score < 0 ? 0 : score;
        }

        /// <summary>Scores a site as the whole-number mean of its page scores, so 91 and 86 score 88.</summary>
        /// <param name="pageScores">The score of each page, 0 to 100. Not empty.</param>
        /// <returns>The site score, 0 to 100.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="pageScores"/> is null.</exception>
        /// <exception cref="ArgumentException">A list member is outside 0 to 100, or the list is empty.</exception>
        public static int SiteScore(IReadOnlyList<int> pageScores)
        {
            if (pageScores == null)
            {
                throw new ArgumentNullException(nameof(pageScores));
            }
            if (pageScores.Count == 0)
            {
                throw new ArgumentException("A site score needs at least one page score.", nameof(pageScores));
            }

            long total = 0;
            for (int i = 0; i < pageScores.Count; i++)
            {
                if (pageScores[i] < 0 || pageScores[i] > PerfectScore)
                {
                    throw new ArgumentException(
                        "A page score is 0 to " + PerfectScore + ", not "
                        + pageScores[i].ToString(CultureInfo.InvariantCulture) + ".",
                        nameof(pageScores));
                }

                total += pageScores[i];
            }

            return (int)(total / pageScores.Count);
        }
    }
}
