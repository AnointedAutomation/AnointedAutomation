// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.A11yAudit
{
    /// <summary>
    /// Scores one page or one site from its failed findings. The score is 100 minus the weighted impact counts, floored at 0:
    /// critical is 10, serious 5, moderate 2, minor 1. A finding that needs review does not change the score because no rule
    /// has decided it is a failure. The weights are fixed so two runs of the same input give the same score.
    /// </summary>
    public static class A11yScore
    {
        /// <summary>The weight a critical failed finding subtracts from a page score.</summary>
        public const int CriticalWeight = 10;

        /// <summary>The weight a minor failed finding subtracts from a page score.</summary>
        public const int MinorWeight = 1;

        /// <summary>The weight a moderate failed finding subtracts from a page score.</summary>
        public const int ModerateWeight = 2;

        /// <summary>The weight a serious failed finding subtracts from a page score.</summary>
        public const int SeriousWeight = 5;

        /// <summary>Returns the score of one page: 100 minus the weight of its failed findings, never below 0.</summary>
        /// <param name="findings">The findings of the page. Not null.</param>
        /// <returns>The page score, 0 to 100.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="findings"/> is null.</exception>
        public static int PageScore(IEnumerable<A11yFinding> findings)
        {
            if (findings == null)
            {
                throw new ArgumentNullException(nameof(findings));
            }

            int lost = 0;
            foreach (A11yFinding finding in findings)
            {
                if (finding == null)
                {
                    continue;
                }
                if (finding.status == A11yStatus.Failed)
                {
                    lost += Weight(finding.impact);
                }
            }

            int score = 100 - lost;
            if (score < 0)
            {
                return 0;
            }

            return score;
        }

        /// <summary>Returns the score of one site: the integer floor of the mean of its page scores; 0 when there are no pages.</summary>
        /// <param name="pageScores">The per-page scores. Not null.</param>
        /// <returns>The site score, 0 to 100.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="pageScores"/> is null.</exception>
        public static int SiteScore(IReadOnlyList<int> pageScores)
        {
            if (pageScores == null)
            {
                throw new ArgumentNullException(nameof(pageScores));
            }
            if (pageScores.Count == 0)
            {
                return 0;
            }

            int total = 0;
            for (int i = 0; i < pageScores.Count; i++)
            {
                total += pageScores[i];
            }

            return total / pageScores.Count;
        }

        /// <summary>Returns the weight one failed finding of the given impact subtracts from a page score.</summary>
        /// <param name="impact">The impact.</param>
        /// <returns>The weight.</returns>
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
                    return 0;
            }
        }
    }
}
