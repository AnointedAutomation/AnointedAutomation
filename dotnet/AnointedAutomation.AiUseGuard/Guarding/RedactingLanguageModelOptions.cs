// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.AiUseGuard.Audit;
using AnointedAutomation.AiUseGuard.Redaction;

namespace AnointedAutomation.AiUseGuard.Guarding
{
    /// <summary>
    /// Everything the decorator needs for one call: the engine and the policy that mask the prompt, the auditor that
    /// writes the entries, the provider of the correlation id and whether the reply gets its placeholders back. Every
    /// value is required and checked when the options are built, so the decorator never runs with a guessed default.
    /// </summary>
    public sealed class RedactingLanguageModelOptions
    {
        /// <summary>Creates an option set.</summary>
        /// <param name="engine">The engine that masks the prompt. Not null.</param>
        /// <param name="policy">The detectors and mask styles one run uses. Not null.</param>
        /// <param name="auditor">The auditor that writes one entry set per call. Not null.</param>
        /// <param name="correlationIdProvider">
        /// Supplies the correlation id of one call. Not null; an empty id is rejected at the call, because the guard
        /// never invents one.
        /// </param>
        /// <param name="restorePlaceholders">
        /// True to put the original values back into the reply, which needs the placeholder style; false to return the
        /// model's reply unchanged.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="engine"/>, <paramref name="policy"/>, <paramref name="auditor"/> or
        /// <paramref name="correlationIdProvider"/> is null.
        /// </exception>
        public RedactingLanguageModelOptions(
            RedactionEngine engine,
            RedactionPolicy policy,
            RedactionAuditor auditor,
            Func<string> correlationIdProvider,
            bool restorePlaceholders)
        {
            if (engine == null)
            {
                throw new ArgumentNullException(nameof(engine));
            }
            if (policy == null)
            {
                throw new ArgumentNullException(nameof(policy));
            }
            if (auditor == null)
            {
                throw new ArgumentNullException(nameof(auditor));
            }
            if (correlationIdProvider == null)
            {
                throw new ArgumentNullException(nameof(correlationIdProvider));
            }

            Engine = engine;
            Policy = policy;
            Auditor = auditor;
            CorrelationIdProvider = correlationIdProvider;
            this.restorePlaceholders = restorePlaceholders;
        }

        /// <summary>The auditor that writes one entry set per call.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public RedactionAuditor Auditor { get; }

        /// <summary>Supplies the correlation id of one call.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public Func<string> CorrelationIdProvider { get; }

        /// <summary>The engine that masks the prompt.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public RedactionEngine Engine { get; }

        /// <summary>The detectors and mask styles one run uses.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public RedactionPolicy Policy { get; }

        /// <summary>True when the reply gets its placeholders back as the original values.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public bool restorePlaceholders { get; }
    }
}
