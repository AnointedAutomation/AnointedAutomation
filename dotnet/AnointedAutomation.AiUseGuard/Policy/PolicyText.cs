// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.AiUseGuard.Policy
{
    /// <summary>
    /// The wording of an AI-use policy, one template per section. <see cref="PolicyTemplateGenerator"/> writes the
    /// headings and fills the tokens, so an organization can replace a sentence without a code change or translate the
    /// whole policy by passing its own table. <see cref="English"/> holds the shipped wording.
    /// </summary>
    /// <remarks>
    /// Each template is the body under its heading and may hold any of these tokens: <c>{{organizationName}}</c>,
    /// <c>{{effectiveDate}}</c>, <c>{{ownerRole}}</c>, <c>{{contactRole}}</c>, <c>{{reviewIntervalMonths}}</c>,
    /// <c>{{approvedTools}}</c>, <c>{{allowedClasses}}</c>, <c>{{forbiddenClasses}}</c> and
    /// <c>{{guardedCategories}}</c>. The four list tokens become Markdown bullets.
    /// </remarks>
    public sealed class PolicyText
    {
        private static readonly PolicyText ShippedEnglish = new PolicyText(
            "{{organizationName}} uses AI tools to save time on writing, planning and research. This policy says where we"
                + " may use AI, which data may go into a prompt, how a person checks the output, who discloses it and who"
                + " handles a mistake. It takes effect on {{effectiveDate}}.",
            "Every person who uses an AI tool for the work of {{organizationName}} follows this policy, including staff,"
                + " volunteers and contractors. These data classes may be entered into a prompt:\n\n{{allowedClasses}}",
            "Only the tools below are approved, on the account of the organization and never a personal one:\n\n{{approvedTools}}",
            "Never type or paste these data classes into a prompt:\n\n{{forbiddenClasses}}\n\nMasked automatically by the"
                + " AI use guard:\n\n{{guardedCategories}}",
            "A person reads every AI draft before it is sent, published or acted on. Check each fact, name, date and number"
                + " against the source. {{ownerRole}} decides when a draft needs a second reader.",
            "Say that a text was drafted with AI when it goes to a donor, a member, a board or a public page, and when a"
                + " person asks how it was made. Write to {{contactRole}} when you are not sure a disclosure is needed.",
            "If a value this policy forbids reaches a tool, tell {{contactRole}} the same day. Keep the conversation and do"
                + " not delete it, and record what was shared, with whom and when. {{ownerRole}} decides who is told, whether"
                + " the tool stays approved and what changes.",
            "Every person covered by this policy reads it before the first use of an AI tool and again at each review. A"
                + " new person reads it when they start. Training covers what may go into a prompt, what never does, how to"
                + " check output and how to report a mistake.",
            "{{ownerRole}} owns this policy and reviews it every {{reviewIntervalMonths}} months, or sooner when a tool, a"
                + " law or the work changes. {{ownerRole}} records each review, updates the approved tools and the data"
                + " classes, and tells every covered person what changed.",
            "This document is a starting template and is not legal advice. Review it with your own counsel before adoption.");

        /// <summary>Creates a text table.</summary>
        /// <param name="purpose">The body under "Purpose". Not null or blank.</param>
        /// <param name="scope">The body under "Scope". Not null or blank.</param>
        /// <param name="approvedTools">The body under "Approved tools". Not null or blank.</param>
        /// <param name="dataWeNeverEnter">The body under "Data we never enter". Not null or blank.</param>
        /// <param name="humanReview">The body under "Human review of AI output". Not null or blank.</param>
        /// <param name="disclosure">The body under "Disclosure". Not null or blank.</param>
        /// <param name="incidentResponse">The body under "Incident response". Not null or blank.</param>
        /// <param name="training">The body under "Training". Not null or blank.</param>
        /// <param name="reviewAndOwnership">The body under "Review and ownership". Not null or blank.</param>
        /// <param name="footer">The last line of the policy. Not null or blank.</param>
        /// <exception cref="ArgumentException">A template is blank.</exception>
        public PolicyText(
            string purpose,
            string scope,
            string approvedTools,
            string dataWeNeverEnter,
            string humanReview,
            string disclosure,
            string incidentResponse,
            string training,
            string reviewAndOwnership,
            string footer)
        {
            this.Purpose = Required(purpose, nameof(purpose));
            this.Scope = Required(scope, nameof(scope));
            this.ApprovedTools = Required(approvedTools, nameof(approvedTools));
            this.DataWeNeverEnter = Required(dataWeNeverEnter, nameof(dataWeNeverEnter));
            this.HumanReview = Required(humanReview, nameof(humanReview));
            this.Disclosure = Required(disclosure, nameof(disclosure));
            this.IncidentResponse = Required(incidentResponse, nameof(incidentResponse));
            this.Training = Required(training, nameof(training));
            this.ReviewAndOwnership = Required(reviewAndOwnership, nameof(reviewAndOwnership));
            this.Footer = Required(footer, nameof(footer));
        }

        /// <summary>The body under "Approved tools".</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string ApprovedTools { get; }

        /// <summary>The body under "Data we never enter".</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string DataWeNeverEnter { get; }

        /// <summary>The body under "Disclosure".</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public string Disclosure { get; }

        /// <summary>The shipped English wording, used when an organization has no table of its own.</summary>
        public static PolicyText English { get { return ShippedEnglish; } }

        /// <summary>The last line of the policy, which says it is a starting template and not legal advice.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        public string Footer { get; }

        /// <summary>The body under "Human review of AI output".</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string HumanReview { get; }

        /// <summary>The body under "Incident response".</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public string IncidentResponse { get; }

        /// <summary>The body under "Purpose".</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Purpose { get; }

        /// <summary>The body under "Review and ownership".</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public string ReviewAndOwnership { get; }

        /// <summary>The body under "Scope".</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Scope { get; }

        /// <summary>The body under "Training".</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public string Training { get; }

        /// <summary>Rejects a blank template, so a section never goes out empty.</summary>
        /// <param name="template">The template.</param>
        /// <param name="parameterName">The parameter the template came from.</param>
        /// <returns>The template.</returns>
        /// <exception cref="ArgumentException">The template is blank.</exception>
        private static string Required(string template, string parameterName)
        {
            if (string.IsNullOrWhiteSpace(template))
            {
                throw new ArgumentException("A policy text template may not be blank.", parameterName);
            }

            return template;
        }
    }
}
