// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// One control in the GDPR readiness catalog: what it checks, the article it maps to and how to fix it.
    /// </summary>
    public sealed class GdprControlDefinition
    {
        /// <summary>
        /// The stable id of the control, which is also the rule id of its findings.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [Newtonsoft.Json.JsonProperty(Order = 0)]
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// True when the control reports <see cref="ControlStatus.NeedsHumanEvidence"/> and asks a person for a document
        /// or attestation that code cannot prove.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [Newtonsoft.Json.JsonProperty(Order = 4)]
        public bool NeedsHumanEvidence { get; set; }

        /// <summary>
        /// What the owner must change when the control fails.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [Newtonsoft.Json.JsonProperty(Order = 3)]
        public string Remediation { get; set; } = string.Empty;

        /// <summary>
        /// The GDPR article or requirement the control maps to.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [Newtonsoft.Json.JsonProperty(Order = 2)]
        public string Requirement { get; set; } = string.Empty;

        /// <summary>
        /// The human readable title of the control.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [Newtonsoft.Json.JsonProperty(Order = 1)]
        public string Title { get; set; } = string.Empty;
    }

    /// <summary>
    /// The catalog of every GDPR control the auditor can report, shared by the code, <c>controls.yaml</c> and
    /// <c>SKILL.md</c> so a control id can never mean one thing in the skill and another in the run.
    /// </summary>
    public static class GdprControlCatalog
    {
        /// <summary>
        /// Every control in catalog order: the automated data checks first, then the human evidence documents.
        /// </summary>
        public static IReadOnlyList<GdprControlDefinition> All { get; } = Build();

        /// <summary>
        /// Finds a control by its id.
        /// </summary>
        /// <param name="controlId">The id to look for.</param>
        /// <returns>The definition, or null when no control carries that id.</returns>
        public static GdprControlDefinition? Find(string controlId)
        {
            foreach (GdprControlDefinition definition in All)
            {
                if (string.Equals(definition.Id, controlId, StringComparison.Ordinal))
                {
                    return definition;
                }
            }

            return null;
        }

        /// <summary>
        /// Builds the catalog.
        /// </summary>
        /// <returns>Every control definition.</returns>
        private static List<GdprControlDefinition> Build()
        {
            return new List<GdprControlDefinition>
            {
                Control(
                    "GDPR-DATA-INVENTORY",
                    "Every personal data field the code handles is inventoried with a purpose and a retention period",
                    "Article 30 records of processing (the inventory fields) and Article 5(1)(e) storage limitation",
                    "Add a data-inventory.yaml under the root that names every personal data field with its purpose and retention period."),
                Control(
                    "GDPR-LAWFUL-BASIS",
                    "Every inventoried field declares a lawful basis, and consent-based processing records who consented, when and to which version",
                    "Article 6 lawful basis and Article 7 conditions for consent",
                    "Declare a lawful basis for every inventory entry; for consent, store the consent with its policy version and timestamp."),
                Control(
                    "GDPR-DSR-ACCESS",
                    "A data-subject access endpoint or handler exists",
                    "Article 15 right of access",
                    "Add an endpoint or handler that lets a data subject request a copy of their personal data."),
                Control(
                    "GDPR-DSR-RECTIFICATION",
                    "A rectification endpoint or handler exists",
                    "Article 16 right to rectification",
                    "Add an endpoint or handler that lets a data subject correct inaccurate personal data."),
                Control(
                    "GDPR-DSR-ERASURE",
                    "An erasure endpoint or handler exists",
                    "Article 17 right to erasure",
                    "Add an endpoint or handler that erases a data subject's personal data when no legal ground to keep it applies."),
                Control(
                    "GDPR-DSR-PORTABILITY",
                    "A portability endpoint or handler exists",
                    "Article 20 right to data portability",
                    "Add an endpoint or handler that exports a data subject's data in a structured, machine-readable format."),
                Control(
                    "GDPR-DSR-OBJECTION",
                    "An objection or restriction of processing endpoint or handler exists",
                    "Article 18 restriction and Article 21 objection",
                    "Add an endpoint or handler that lets a data subject object to or restrict processing of their data."),
                Control(
                    "GDPR-RETENTION-JOBS",
                    "A scheduled job deletes personal data when its retention period ends",
                    "Article 5(1)(e) storage limitation",
                    "Add a scheduled job that deletes or anonymises personal data once its retention period ends."),
                Control(
                    "GDPR-LOG-PII",
                    "Log calls never write raw personal data to logs",
                    "Article 5(1)(f) integrity and confidentiality and Article 32 security of processing",
                    "Log a pseudonymous identifier instead of a name, email address or other personal data."),
                Control(
                    "GDPR-TRANSFERS",
                    "Every third-party processor endpoint the code calls is covered by a documented transfer mechanism",
                    "Chapter V transfers of personal data to third countries",
                    "Record each processor and its transfer mechanism (an adequacy decision or the standard contractual clauses) in a transfer document."),
                Control(
                    "GDPR-BREACH-NOTIFICATION",
                    "A personal data breach hook notifies the supervisory authority within 72 hours",
                    "Article 33 notification of a personal data breach",
                    "Add breach notification code or configuration that reports a personal data breach within 72 hours."),
                Control(
                    "GDPR-PRIVACY-BY-DEFAULT",
                    "Privacy settings default to off, so the least data is processed without a choice",
                    "Article 25 data protection by design and by default",
                    "Default every marketing, tracking, analytics and sharing flag to false and require an explicit opt-in."),
                Control(
                    "GDPR-PRIVACY-NOTICE",
                    "A privacy notice exists and its wording is reviewed by a person",
                    "Articles 13 and 14 information to be provided to the data subject",
                    "Publish a privacy notice that states identity, purposes, lawful basis, recipients, transfers, retention, rights, complaint route and DPO contact."),
                Control(
                    "GDPR-ROPA",
                    "The Article 30 record of processing activities is held and kept current",
                    "Article 30 records of processing activities",
                    "Maintain the Article 30 record, or the documented exemption, and attach it as evidence.",
                    true),
                Control(
                    "GDPR-PROCESSOR-DPA",
                    "Every processor has a signed data processing agreement",
                    "Article 28 processor contracts",
                    "Sign a data processing agreement with every processor in the inventory and attach the signed copies.",
                    true),
                Control(
                    "GDPR-DPIA",
                    "A data protection impact assessment is held for high-risk processing",
                    "Article 35 data protection impact assessment",
                    "Complete a DPIA for each high-risk processing activity, or record why the activity is not high risk.",
                    true),
                Control(
                    "GDPR-DPO",
                    "The data protection officer appointment and contact details are recorded",
                    "Articles 37 to 39 data protection officer",
                    "Record the DPO decision and appointment, publish the DPO contact and report the DPO to the supervisory authority.",
                    true)
            };
        }

        /// <summary>
        /// Builds one control definition.
        /// </summary>
        /// <param name="id">The control id.</param>
        /// <param name="title">The title.</param>
        /// <param name="requirement">The GDPR article or requirement.</param>
        /// <param name="remediation">How to fix a failure.</param>
        /// <param name="needsHumanEvidence">Whether the control always needs a document or attestation.</param>
        /// <returns>The definition.</returns>
        private static GdprControlDefinition Control(
            string id,
            string title,
            string requirement,
            string remediation,
            bool needsHumanEvidence = false)
        {
            return new GdprControlDefinition
            {
                Id = id,
                Title = title,
                Requirement = requirement,
                Remediation = remediation,
                NeedsHumanEvidence = needsHumanEvidence
            };
        }
    }
}
