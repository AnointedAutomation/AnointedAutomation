// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.A11yAudit
{
    /// <summary>Every finding of a run, in one list: the page findings in page order, then the site findings.</summary>
    public static class A11yFindings
    {
        /// <summary>Collects every finding of a site result.</summary>
        /// <param name="site">The site result. Not null.</param>
        /// <returns>The page findings in page order, then the site findings.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="site"/> is null.</exception>
        public static IReadOnlyList<A11yFinding> All(A11ySiteResult site)
        {
            if (site == null)
            {
                throw new ArgumentNullException(nameof(site));
            }

            List<A11yFinding> findings = new List<A11yFinding>();
            for (int i = 0; i < site.Pages.Count; i++)
            {
                findings.AddRange(site.Pages[i].Findings);
            }

            findings.AddRange(site.SiteFindings);
            return findings.AsReadOnly();
        }
    }

    /// <summary>What the CI gate decided about one run.</summary>
    public sealed class A11yGateResult
    {
        /// <summary>Creates a gate result; the gate calls this.</summary>
        /// <param name="failed">How many findings failed a rule.</param>
        /// <param name="newFailed">How many of them the baseline does not accept.</param>
        /// <param name="acceptedByBaseline">How many the baseline accepted.</param>
        /// <param name="needsReview">How many findings need a person to look.</param>
        /// <param name="failUnder">The largest number of new failures that still passes.</param>
        internal A11yGateResult(int failed, int newFailed, int acceptedByBaseline, int needsReview, int failUnder)
        {
            this.failed = failed;
            this.newFailed = newFailed;
            this.acceptedByBaseline = acceptedByBaseline;
            this.needsReview = needsReview;
            this.failUnder = failUnder;
            passed = newFailed <= failUnder;
        }

        /// <summary>How many findings failed a rule.</summary>
        public int failed { get; }

        /// <summary>How many failed findings the baseline does not accept, which the gate counts.</summary>
        public int newFailed { get; }

        /// <summary>How many failed findings the baseline accepted.</summary>
        public int acceptedByBaseline { get; }

        /// <summary>How many findings need a person to look.</summary>
        public int needsReview { get; }

        /// <summary>The largest number of new failures that still passes.</summary>
        public int failUnder { get; }

        /// <summary>True when the run passes the gate.</summary>
        public bool passed { get; }
    }

    /// <summary>
    /// The CI gate: a run passes when its new failed findings are at most <c>fail-under</c>, so a team can start with a
    /// threshold and tighten it, or accept today's problems in a baseline and fail on the next new one. Findings that
    /// need a person never fail the gate on their own; the report lists them.
    /// </summary>
    public static class A11yGate
    {
        /// <summary>The default threshold: a run with no new failure passes.</summary>
        public const int DefaultFailUnder = 0;

        /// <summary>Decides whether a run passes.</summary>
        /// <param name="site">The run to judge. Not null.</param>
        /// <param name="failUnder">The largest number of new failed findings that passes. Not negative.</param>
        /// <param name="baseline">The accepted findings, or null to count every failure as new.</param>
        /// <returns>The decision and its counts.</returns>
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

            return new A11yGateResult(failed, newFailed, accepted, site.needsReviewCount, failUnder);
        }
    }
}
