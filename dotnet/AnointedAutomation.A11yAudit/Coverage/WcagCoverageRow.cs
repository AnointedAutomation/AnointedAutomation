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
            ValidateArguments(criterion, title, level, status, ruleIds, reason);
            List<string> copy = CopyRuleIds(ruleIds);

            Criterion = criterion;
            Title = title;
            this.level = level;
            this.status = status;
            RuleIds = new ReadOnlyCollection<string>(copy);
            Reason = reason;
        }

        /// <summary>The WCAG 2.2 success criterion, for example <c>1.1.1</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Criterion { get; }

        /// <summary>The conformance level, A or AA.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public A11yLevel level { get; }

        /// <summary>Why the criterion has that status, in one sentence.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public string Reason { get; }

        /// <summary>The rule ids that test the criterion, in registry order; empty for a manual row.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public IReadOnlyList<string> RuleIds { get; }

        /// <summary>How far the kit checks the criterion from static HTML.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public WcagCoverageStatus status { get; }

        /// <summary>The W3C title of the criterion, for example <c>Non-text Content</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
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

        /// <summary>Copies the rule ids, rejecting a blank id.</summary>
        /// <param name="ruleIds">The rule ids. Not null.</param>
        /// <returns>The copy.</returns>
        /// <exception cref="ArgumentException">A rule id is blank.</exception>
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

        /// <summary>Rejects a blank text argument.</summary>
        /// <param name="value">The argument value.</param>
        /// <param name="message">The exception message.</param>
        /// <param name="paramName">The parameter name.</param>
        /// <exception cref="ArgumentException">The value is blank.</exception>
        private static void RequireText(string value, string message, string paramName)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException(message, paramName);
            }
        }

        /// <summary>Validates the row arguments in the order the constructor checks them.</summary>
        /// <param name="criterion">The success criterion.</param>
        /// <param name="title">The W3C title.</param>
        /// <param name="level">The conformance level.</param>
        /// <param name="status">How far the kit checks it.</param>
        /// <param name="ruleIds">The rules that test the criterion.</param>
        /// <param name="reason">Why the row has that status.</param>
        private static void ValidateArguments(
            string criterion,
            string title,
            A11yLevel level,
            WcagCoverageStatus status,
            IReadOnlyList<string> ruleIds,
            string reason)
        {
            RequireText(criterion, "A coverage row needs a success criterion.", nameof(criterion));
            RequireText(title, "A coverage row needs the title of the criterion.", nameof(title));
            if (level == A11yLevel.None)
            {
                throw new ArgumentException("A coverage row needs a conformance level of A or AA.", nameof(level));
            }
            if (status == WcagCoverageStatus.None)
            {
                throw new ArgumentException("A coverage row needs a status.", nameof(status));
            }
            ValidateRuleIds(status, ruleIds);
            RequireText(reason, "A coverage row needs the reason for its status.", nameof(reason));
        }

        /// <summary>Validates that the status and the rule id list agree.</summary>
        /// <param name="status">How far the kit checks it.</param>
        /// <param name="ruleIds">The rules that test the criterion.</param>
        private static void ValidateRuleIds(WcagCoverageStatus status, IReadOnlyList<string> ruleIds)
        {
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
