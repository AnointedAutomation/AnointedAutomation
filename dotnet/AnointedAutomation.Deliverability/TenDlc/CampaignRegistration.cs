// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;

namespace AnointedAutomation.Deliverability.TenDlc
{
    /// <summary>
    /// A US A2P 10DLC campaign registration draft: the brand, the use case, the description and sample messages, the
    /// opt-in and opt-out flow, the help text, the policy links and the content flags a registry or carrier asks for.
    /// Every property is init-only and the required ones must be given, so a draft never changes after it is built.
    /// A null optional text means "not supplied": a null <see cref="Ein"/> means the brand has no EIN, and a null
    /// <see cref="PrivacyPolicyText"/> means the caller did not supply the policy text to check.
    /// </summary>
    public sealed class CampaignRegistration
    {
        /// <summary>True when the messages carry age-gated content.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(16)]
        public required bool AgeGatedContent { get; init; }

        /// <summary>The brand's legal name, as registered with the registry.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public required string BrandLegalName { get; init; }

        /// <summary>The campaign description shown to reviewers.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public required string Description { get; init; }

        /// <summary>The brand's EIN, or null when the brand has none.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string? Ein { get; init; }

        /// <summary>The keywords a recipient can send to ask for help.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public required IReadOnlyList<string> HelpKeywords { get; init; }

        /// <summary>The help response text, or null when none is supplied.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        public string? HelpResponse { get; init; }

        /// <summary>The message frequency statement, or null when the registration states none.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        public string? MessageFrequency { get; init; }

        /// <summary>True when the messages contain links.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(14)]
        public required bool MessagesContainLinks { get; init; }

        /// <summary>True when the messages contain embedded phone numbers.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(15)]
        public required bool MessagesContainPhoneNumbers { get; init; }

        /// <summary>The sample opt-in text, URL or other written proof, or null when none is supplied.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public string? OptInEvidence { get; init; }

        /// <summary>How the recipients agreed to the messages.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public required OptInMethod OptInMethod { get; init; }

        /// <summary>The keywords a recipient can send to stop the messages.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public required IReadOnlyList<string> OptOutKeywords { get; init; }

        /// <summary>The privacy policy text, or null when the caller did not supply it for the SMS statement check.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(12)]
        public string? PrivacyPolicyText { get; init; }

        /// <summary>The privacy policy URL, or null when none is supplied.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(11)]
        public string? PrivacyPolicyUrl { get; init; }

        /// <summary>
        /// True when the campaign carries content a carrier prohibits in A2P messages: sex, hate, alcohol, firearms or
        /// tobacco.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(17)]
        public required bool ProhibitedContent { get; init; }

        /// <summary>The sample messages, in draft order. A registry asks for 2 to 5.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public required IReadOnlyList<string> SampleMessages { get; init; }

        /// <summary>The terms of service URL, or null when none is supplied.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(13)]
        public string? TermsUrl { get; init; }

        /// <summary>The declared campaign use case.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public required CampaignUseCase UseCase { get; init; }
    }
}
