// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace AnointedAutomation.A11yAudit
{
    /// <summary>
    /// One row of the WCAG 2.2 coverage table: the success criterion, what it asks for, the conformance level, how far
    /// the kit checks it, the rules that test it and the reason for that status.
    /// </summary>
    public sealed class WcagCoverageRow
    {
        /// <summary>Creates a coverage row.</summary>
        /// <param name="criterion">The success criterion, for example <c>1.1.1</c>. Not null or blank.</param>
        /// <param name="title">The W3C title of the criterion, for example <c>Non-text Content</c>. Not null or blank.</param>
        /// <param name="level">The conformance level. <see cref="A11yLevel.None"/> is rejected.</param>
        /// <param name="status">How far the kit checks it. <see cref="WcagCoverageStatus.None"/> is rejected.</param>
        /// <param name="ruleIds">The rules that test the criterion; empty only for a manual row.</param>
        /// <param name="reason">Why the row has that status. Not null or blank.</param>
        /// <exception cref="ArgumentException">A string is blank, the level or status is None, or the status and the rule list disagree.</exception>
        public WcagCoverageRow(
            string criterion,
            string title,
            A11yLevel level,
            WcagCoverageStatus status,
            IReadOnlyList<string> ruleIds,
            string reason)
        {
            ValidateCriterionTitle(criterion, title);
            ValidateLevel(level);
            ValidateStatus(status, ruleIds);
            ValidateReason(reason);
            List<string> copy = CopyRuleIds(ruleIds);

            Criterion = criterion;
            Title = title;
            this.level = level;
            this.status = status;
            RuleIds = new ReadOnlyCollection<string>(copy);
            Reason = reason;
        }

        /// <summary>The WCAG 2.2 success criterion, for example <c>1.1.1</c>.</summary>
        public string Criterion { get; }

        /// <summary>The conformance level, A or AA.</summary>
        public A11yLevel level { get; }

        /// <summary>Why the criterion has that status, in one sentence.</summary>
        public string Reason { get; }

        /// <summary>The rule ids that test the criterion, in registry order; empty for a manual row.</summary>
        public IReadOnlyList<string> RuleIds { get; }

        /// <summary>How far the kit checks the criterion from static HTML.</summary>
        public WcagCoverageStatus status { get; }

        /// <summary>The W3C title of the criterion, for example <c>Non-text Content</c>.</summary>
        public string Title { get; }

        /// <summary>Renders the level as <c>A</c> or <c>AA</c>.</summary>
        /// <returns>The level word.</returns>
        public string LevelText()
        {
            return level == A11yLevel.A ? "A" : "AA";
        }

        /// <summary>Renders the status as the wording of the README table: <c>checked</c>, <c>partly</c> or <c>manual</c>.</summary>
        /// <returns>The short status word.</returns>
        public string StatusText()
        {
            if (status == WcagCoverageStatus.Checked)
            {
                return "checked";
            }
            if (status == WcagCoverageStatus.PartlyChecked)
            {
                return "partly";
            }

            return "manual";
        }

        private static List<string> CopyRuleIds(IReadOnlyList<string> ruleIds)
        {
            List<string> copy = new List<string>(ruleIds.Count);
            for (int i = 0; i < ruleIds.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(ruleIds[i]))
                {
                    throw new ArgumentException("A coverage row names a blank rule id.", nameof(ruleIds));
                }
                copy.Add(ruleIds[i]);
            }
            return copy;
        }

        private static void ValidateCriterionTitle(string criterion, string title)
        {
            if (string.IsNullOrWhiteSpace(criterion))
            {
                throw new ArgumentException("A coverage row needs a success criterion.", nameof(criterion));
            }
            if (string.IsNullOrWhiteSpace(title))
            {
                throw new ArgumentException("A coverage row needs the title of the criterion.", nameof(title));
            }
        }

        private static void ValidateLevel(A11yLevel level)
        {
            if (level == A11yLevel.None)
            {
                throw new ArgumentException("A coverage row needs a conformance level of A or AA.", nameof(level));
            }
        }

        private static void ValidateReason(string reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
            {
                throw new ArgumentException("A coverage row needs the reason for its status.", nameof(reason));
            }
        }

        private static void ValidateStatus(WcagCoverageStatus status, IReadOnlyList<string>? ruleIds)
        {
            if (status == WcagCoverageStatus.None)
            {
                throw new ArgumentException("A coverage row needs a status.", nameof(status));
            }
            if (ruleIds == null)
            {
                throw new ArgumentNullException(nameof(ruleIds));
            }
            if (status == WcagCoverageStatus.NeedsManualReview && ruleIds.Count > 0)
            {
                throw new ArgumentException("A manual coverage row names no rule.", nameof(ruleIds));
            }
            if (status != WcagCoverageStatus.NeedsManualReview && ruleIds.Count == 0)
            {
                throw new ArgumentException("A checked or partly checked coverage row names at least one rule.", nameof(ruleIds));
            }
        }
    }
}
