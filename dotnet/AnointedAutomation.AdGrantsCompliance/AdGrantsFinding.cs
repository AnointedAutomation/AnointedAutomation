// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.AdGrantsCompliance
{
    /// <summary>
    /// How much a finding matters. <see cref="None"/> is the undetermined value (the enum convention for value 0); a
    /// rule never produces it.
    /// </summary>
    public enum AdGrantSeverity
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>Worth knowing, nothing to fix.</summary>
        Info = 1,

        /// <summary>A likely policy problem, or one the policy wording does not fully confirm.</summary>
        Warning = 2,

        /// <summary>A policy breach that can suspend or deactivate the account.</summary>
        Error = 3
    }

    /// <summary>
    /// How well the policy page confirms a rule. <see cref="Unknown"/> is the undetermined value (the enum convention
    /// for value 0). A rule whose wording the current policy pages do not fully state is
    /// <see cref="Unconfirmed"/>, so a user is never told something false.
    /// </summary>
    public enum FindingConfidence
    {
        /// <summary>Not determined.</summary>
        Unknown = 0,

        /// <summary>The policy pages fetched on the verified date state the rule.</summary>
        Confirmed = 1,

        /// <summary>A second-hand source or a conflict in the policy pages mentions the rule.</summary>
        Unconfirmed = 2
    }

    /// <summary>
    /// One compliance result: the rule that produced it, how much it matters, how well the policy page confirms it, a
    /// readable message, the campaign or keyword it concerns, and the policy page with the date that page was checked.
    /// A finding is a typed result, never an exception.
    /// </summary>
    public sealed class AdGrantsFinding
    {
        /// <summary>Creates a finding.</summary>
        /// <param name="ruleId">Stable kebab-case rule id, for example <c>account-ctr</c>. Not null or blank.</param>
        /// <param name="severity">How much it matters. <see cref="AdGrantSeverity.None"/> is rejected.</param>
        /// <param name="message">Plain-language explanation and fix. Not null or blank.</param>
        /// <param name="source">The policy page the rule cites. Not null.</param>
        /// <param name="confidence">How well the policy page confirms the rule. <see cref="FindingConfidence.Unknown"/> is rejected.</param>
        /// <param name="subject">The campaign, ad group, keyword or month the finding concerns, when there is one.</param>
        /// <exception cref="ArgumentException">A string is null or blank, or an enum is its undetermined value.</exception>
        /// <exception cref="ArgumentNullException">The source is null.</exception>
        public AdGrantsFinding(
            string ruleId,
            AdGrantSeverity severity,
            string message,
            PolicySource source,
            FindingConfidence confidence,
            string? subject = null)
        {
            if (string.IsNullOrWhiteSpace(ruleId))
            {
                throw new ArgumentException("A finding needs a rule id.", nameof(ruleId));
            }
            if (severity == AdGrantSeverity.None)
            {
                throw new ArgumentException("A finding needs a severity.", nameof(severity));
            }
            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException("A finding needs a message.", nameof(message));
            }
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }
            if (confidence == FindingConfidence.Unknown)
            {
                throw new ArgumentException("A finding needs a confidence.", nameof(confidence));
            }

            this.RuleId = ruleId;
            this.severity = severity;
            this.Message = message;
            this.Source = source;
            this.confidence = confidence;
            this.Subject = string.IsNullOrWhiteSpace(subject) ? null : subject;
        }

        /// <summary>How well the policy page confirms the rule.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public FindingConfidence confidence { get; }

        /// <summary>Plain-language explanation and fix.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string Message { get; }

        /// <summary>Stable kebab-case rule id, for example <c>account-ctr</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string RuleId { get; }

        /// <summary>How much the finding matters.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public AdGrantSeverity severity { get; }

        /// <summary>The policy page the rule cites, with the date that page was checked.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public PolicySource Source { get; }

        /// <summary>The policy page URL, repeated here so a result carries its own citation.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public string SourceUrl { get { return this.Source.Url; } }

        /// <summary>The campaign, ad group, keyword or month the finding concerns, or null when it concerns the account.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public string? Subject { get; }

        /// <summary>The date the policy page was checked, repeated here so a result carries its own citation.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public DateOnly verifiedOn { get { return this.Source.verifiedOn; } }

        /// <summary>Renders the finding as <c>[Severity] ruleId: message (subject)</c>.</summary>
        /// <returns>The readable line.</returns>
        public override string ToString()
        {
            string suffix = this.Subject == null ? string.Empty : " (" + this.Subject + ")";
            return "[" + this.severity + "] " + this.RuleId + ": " + this.Message + suffix;
        }
    }
}
