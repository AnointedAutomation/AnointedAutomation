// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance
{
    /// <summary>
    /// One Google Ad Grants policy rule: a stable id, a title, a default severity, the policy page it cites, how well
    /// that page confirms it, and the findings it produces for a snapshot. A rule reads state only; it has no network and
    /// no shared state, and a rule that needs the current date takes the clock in its constructor, so the same snapshot
    /// and the same clock always give the same findings.
    /// </summary>
    public abstract class AdGrantsRule
    {
        /// <summary>Creates a rule.</summary>
        /// <param name="id">Stable kebab-case id, for example <c>account-ctr</c>. Not null or blank.</param>
        /// <param name="title">The rule in words. Not null or blank.</param>
        /// <param name="severity">How much a finding of this rule matters. <see cref="AdGrantSeverity.None"/> is rejected.</param>
        /// <param name="source">The policy page the rule cites. Not null.</param>
        /// <param name="confidence">How well the page confirms the rule. <see cref="FindingConfidence.Unknown"/> is rejected.</param>
        /// <param name="policySummary">What the policy says, in one sentence for a report. Not null or blank.</param>
        /// <param name="whyItMatters">Why the rule matters to the account, in one sentence for a report. Not null or blank.</param>
        /// <exception cref="ArgumentException">A string is null or blank, or an enum is its undetermined value.</exception>
        /// <exception cref="ArgumentNullException">The source is null.</exception>
        protected AdGrantsRule(
            string id,
            string title,
            AdGrantSeverity severity,
            PolicySource source,
            FindingConfidence confidence,
            string policySummary,
            string whyItMatters)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("A rule needs an id.", nameof(id));
            }
            if (string.IsNullOrWhiteSpace(title))
            {
                throw new ArgumentException("A rule needs a title.", nameof(title));
            }
            if (severity == AdGrantSeverity.None)
            {
                throw new ArgumentException("A rule needs a severity.", nameof(severity));
            }
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }
            if (confidence == FindingConfidence.Unknown)
            {
                throw new ArgumentException("A rule needs a confidence.", nameof(confidence));
            }
            if (string.IsNullOrWhiteSpace(policySummary))
            {
                throw new ArgumentException("A rule needs what its policy says.", nameof(policySummary));
            }
            if (string.IsNullOrWhiteSpace(whyItMatters))
            {
                throw new ArgumentException("A rule needs why it matters.", nameof(whyItMatters));
            }

            this.Id = id;
            this.Title = title;
            this.severity = severity;
            this.Source = source;
            this.confidence = confidence;
            this.PolicySummary = policySummary;
            this.WhyItMatters = whyItMatters;
        }

        /// <summary>How well the policy page confirms the rule.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public FindingConfidence confidence { get; }

        /// <summary>Stable kebab-case id, for example <c>account-ctr</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Id { get; }

        /// <summary>What the policy says, in one sentence, for the Markdown report.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public string PolicySummary { get; }

        /// <summary>How much a finding of this rule matters.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public AdGrantSeverity severity { get; }

        /// <summary>The policy page the rule cites.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public PolicySource Source { get; }

        /// <summary>The rule in words.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Title { get; }

        /// <summary>Why the rule matters to the account, in one sentence, for the Markdown report.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public string WhyItMatters { get; }

        /// <summary>Runs the rule over a snapshot.</summary>
        /// <param name="snapshot">The exported account. Not null.</param>
        /// <returns>The findings, in export order. An empty list when the account follows the rule.</returns>
        /// <exception cref="ArgumentNullException">The snapshot is null.</exception>
        public abstract IReadOnlyList<AdGrantsFinding> Evaluate(AccountSnapshot snapshot);

        /// <summary>Creates a finding of this rule.</summary>
        /// <param name="severity">How much this finding matters; often the rule's own severity.</param>
        /// <param name="message">Plain-language explanation and fix. Not null or blank.</param>
        /// <param name="subject">The campaign, ad group, keyword or month it concerns, when there is one.</param>
        /// <returns>The finding, with this rule's source, confidence and id.</returns>
        protected AdGrantsFinding Finding(AdGrantSeverity severity, string message, string? subject)
        {
            return new AdGrantsFinding(this.Id, severity, message, this.Source, this.confidence, subject);
        }

        /// <summary>Rejects a null snapshot.</summary>
        /// <param name="snapshot">The snapshot to check.</param>
        /// <exception cref="ArgumentNullException">The snapshot is null.</exception>
        protected static void RequireSnapshot(AccountSnapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }
        }
    }
}
