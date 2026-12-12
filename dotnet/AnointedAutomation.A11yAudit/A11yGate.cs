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
        /// <param name="score">The site score of the counted findings, 0 to 100.</param>
        /// <param name="failOn">The impact that failed the gate, or null when the call gave none.</param>
        /// <param name="failOnReached">True when a counted finding is as serious as <paramref name="failOn"/>.</param>
        /// <param name="failUnder">The largest number of new failures that still passes.</param>
        /// <param name="pagesRead">How many pages the run read, so a run that read none cannot pass.</param>
        internal A11yGateResult(
            int failed,
            int newFailed,
            int acceptedByBaseline,
            int needsReview,
            int score,
            A11yImpact? failOn,
            bool failOnReached,
            int failUnder,
            int pagesRead)
        {
            this.failed = failed;
            this.newFailed = newFailed;
            this.acceptedByBaseline = acceptedByBaseline;
            this.needsReview = needsReview;
            this.score = score;
            this.failOn = failOn;
            this.failOnReached = failOnReached;
            this.failUnder = failUnder;
            this.pagesRead = pagesRead;
            readNothing = pagesRead == 0;
            passed = !readNothing && !failOnReached && newFailed <= failUnder;
        }

        /// <summary>How many findings failed a rule.</summary>
        public int failed { get; }

        /// <summary>How many failed findings the baseline does not accept, which the gate counts.</summary>
        public int newFailed { get; }

        /// <summary>How many failed findings the baseline accepted.</summary>
        public int acceptedByBaseline { get; }

        /// <summary>How many findings need a person to look.</summary>
        public int needsReview { get; }

        /// <summary>The site score of the counted findings, 0 to 100.</summary>
        public int score { get; }

        /// <summary>The impact the gate failed on, or null when the call gave no impact threshold.</summary>
        public A11yImpact? failOn { get; }

        /// <summary>True when a counted finding is as serious as <see cref="failOn"/>.</summary>
        public bool failOnReached { get; }

        /// <summary>The largest number of new failures that still passes.</summary>
        public int failUnder { get; }

        /// <summary>How many pages the run read, which is every page whose fetch did not fail.</summary>
        public int pagesRead { get; }

        /// <summary>True when the run read no page at all, so the site was never audited.</summary>
        public bool readNothing { get; }

        /// <summary>
        /// True when the run read at least one page, its new failures are at most <see cref="failUnder"/> and no counted
        /// finding reached <see cref="failOn"/>.
        /// </summary>
        public bool passed { get; }
    }

    /// <summary>
    /// The CI gate: a run passes when it read at least one page and its new failed findings are at most <c>fail-under</c>,
    /// so a team can start with a threshold and tighten it, or accept today's problems in a baseline and fail on the next
    /// new one. A run that read no page fails, because a site the audit could not reach is not a clean site. A call that
    /// names an impact with <c>fail-on</c> fails when a counted finding is that serious or worse. Findings that need a
    /// person never fail the gate on their own; the report lists them. The gate also reports the 0 to 100 site score, so
    /// a pipeline can watch it run by run.
    /// </summary>
    public static class A11yGate
    {
        /// <summary>The default threshold: a run with no new failure passes.</summary>
        public const int DefaultFailUnder = 0;

        /// <summary>Decides whether a run passes.</summary>
        /// <param name="site">The run to judge. Not null.</param>
        /// <param name="failOn">
        /// The smallest impact that fails the gate, or null to ignore the impact. <see cref="A11yImpact.None"/> is rejected.
        /// </param>
        /// <param name="failUnder">The largest number of new failed findings that passes. Not negative.</param>
        /// <param name="baseline">The accepted findings, or null to count every failure as new.</param>
        /// <returns>The decision, its counts and the site score. A run whose pages all failed to load does not pass.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="site"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">
        /// <paramref name="failOn"/> is <see cref="A11yImpact.None"/>, or <paramref name="failUnder"/> is negative.
        /// </exception>
        public static A11yGateResult Evaluate(A11ySiteResult site, A11yImpact? failOn, int failUnder, A11yBaseline? baseline)
        {
            if (site == null)
            {
                throw new ArgumentNullException(nameof(site));
            }
            if (failOn != null && failOn.Value == A11yImpact.None)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(failOn),
                    "fail-on takes minor, moderate, serious or critical, not None.");
            }
            if (failUnder < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(failUnder), "fail-under cannot be negative.");
            }

            int failed = 0;
            int newFailed = 0;
            int accepted = 0;
            bool failOnReached = false;

            List<int> pageScores = new List<int>(site.Pages.Count);
            for (int i = 0; i < site.Pages.Count; i++)
            {
                pageScores.Add(Counted(
                    site.Pages[i].Findings, baseline, ref failed, ref newFailed, ref accepted, ref failOnReached, failOn));
            }

            int score = pageScores.Count == 0 ? 0 : A11yScore.SiteScore(pageScores);
            int siteWeight = 0;
            for (int i = 0; i < site.SiteFindings.Count; i++)
            {
                A11yFinding finding = site.SiteFindings[i];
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
                siteWeight += A11yScore.Weight(finding.impact);
                if (failOn != null && finding.impact >= failOn.Value)
                {
                    failOnReached = true;
                }
            }

            score -= siteWeight;
            if (score < 0)
            {
                score = 0;
            }

            int pagesRead = 0;
            for (int i = 0; i < site.Pages.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(site.Pages[i].Failure))
                {
                    pagesRead++;
                }
            }

            return new A11yGateResult(
                failed, newFailed, accepted, site.needsReviewCount, score, failOn, failOnReached, failUnder, pagesRead);
        }

        /// <summary>Scores the counted findings of one page and adds them to the counts the gate reports.</summary>
        /// <param name="findings">The page findings.</param>
        /// <param name="baseline">The baseline, or null.</param>
        /// <param name="failed">The failed count to add to.</param>
        /// <param name="newFailed">The new failed count to add to.</param>
        /// <param name="accepted">The accepted count to add to.</param>
        /// <param name="failOnReached">True when a counted finding reached the impact threshold.</param>
        /// <param name="failOn">The impact threshold, or null.</param>
        /// <returns>The page score from the counted findings, 0 to 100.</returns>
        private static int Counted(
            IReadOnlyList<A11yFinding> findings,
            A11yBaseline? baseline,
            ref int failed,
            ref int newFailed,
            ref int accepted,
            ref bool failOnReached,
            A11yImpact? failOn)
        {
            List<A11yFinding> counted = new List<A11yFinding>();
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
                counted.Add(finding);
                if (failOn != null && finding.impact >= failOn.Value)
                {
                    failOnReached = true;
                }
            }

            return A11yScore.PageScore(counted);
        }
    }
}
