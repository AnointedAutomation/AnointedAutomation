// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.A11yAudit
{

    /// <summary>
    /// The CI gate: a run passes when it read at least one page and its new failed findings are at most <c>fail-under</c>,
    /// so a team can start with a threshold and tighten it, or accept today's problems in a baseline and fail on the next
    /// new one. A run that read no page fails, because a site the audit could not reach is not a clean site. Findings
    /// that need a person never fail the gate on their own; the report lists them.
    /// </summary>
    public static class A11yGate
    {
        /// <summary>The default threshold: a run with no new failure passes.</summary>
        public const int DefaultFailUnder = 0;

        /// <summary>Decides whether a run passes.</summary>
        /// <param name="site">The run to judge. Not null.</param>
        /// <param name="failUnder">The largest number of new failed findings that passes. Not negative.</param>
        /// <param name="baseline">The accepted findings, or null to count every failure as new.</param>
        /// <returns>The decision and its counts. A run whose pages all failed to load does not pass.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="site"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="failUnder"/> is negative.</exception>
        public static A11yGateResult Evaluate(A11ySiteResult site, int failUnder, A11yBaseline? baseline)
        {
            if (site == null)
            {
                throw new ArgumentNullException(nameof(site));
            }
            if (failUnder < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(failUnder), "fail-under cannot be negative.");
            }

            IReadOnlyList<A11yFinding> findings = A11yFindings.All(site);
            int failed = 0;
            int newFailed = 0;
            int accepted = 0;
            for (int i = 0; i < findings.Count; i++)
            {
                A11yFinding finding = findings[i];
                if (finding.status != A11yStatus.Failed)
                {
                    continue;
                }

                failed++;
                if (baseline != null && baseline.Contains(finding))
                {
                    accepted++;
                    continue;
                }

                newFailed++;
            }

            int pagesRead = 0;
            for (int i = 0; i < site.Pages.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(site.Pages[i].Failure))
                {
                    pagesRead++;
                }
            }

            return new A11yGateResult(failed, newFailed, accepted, site.needsReviewCount, failUnder, pagesRead);
        }
    }
}
