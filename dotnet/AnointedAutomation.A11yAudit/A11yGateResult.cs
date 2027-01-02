// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.A11yAudit
{

    /// <summary>What the CI gate decided about one run.</summary>
    public sealed class A11yGateResult
    {
        /// <summary>Creates a gate result; the gate calls this.</summary>
        /// <param name="failed">How many findings failed a rule.</param>
        /// <param name="newFailed">How many of them the baseline does not accept.</param>
        /// <param name="acceptedByBaseline">How many the baseline accepted.</param>
        /// <param name="needsReview">How many findings need a person to look.</param>
        /// <param name="failUnder">The largest number of new failures that still passes.</param>
        /// <param name="pagesRead">How many pages the run read, so a run that read none cannot pass.</param>
        internal A11yGateResult(int failed, int newFailed, int acceptedByBaseline, int needsReview, int failUnder, int pagesRead)
        {
            this.failed = failed;
            this.newFailed = newFailed;
            this.acceptedByBaseline = acceptedByBaseline;
            this.needsReview = needsReview;
            this.failUnder = failUnder;
            this.pagesRead = pagesRead;
            readNothing = pagesRead == 0;
            passed = !readNothing && newFailed <= failUnder;
        }

        /// <summary>How many failed findings the baseline accepted.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int acceptedByBaseline { get; }

        /// <summary>How many findings failed a rule.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public int failed { get; }

        /// <summary>The largest number of new failures that still passes.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public int failUnder { get; }

        /// <summary>How many findings need a person to look.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public int needsReview { get; }

        /// <summary>How many failed findings the baseline does not accept, which the gate counts.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int newFailed { get; }

        /// <summary>How many pages the run read, which is every page whose fetch did not fail.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public int pagesRead { get; }

        /// <summary>True when the run read at least one page and its new failures are at most <see cref="failUnder"/>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public bool passed { get; }

        /// <summary>True when the run read no page at all, so the site was never audited.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public bool readNothing { get; }
    }
}
