// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using System.Collections.Generic;
using AnointedAutomation.Concepts.Epistemics;

namespace AnointedAutomation.Concepts.Reasoning
{
    /// <summary>
    /// Why an <see cref="Answer"/> holds: the derivation steps, the scripture it rests on, the facts
    /// it used, and a plain-words explanation. Lists may be empty (an Unknown answer may have no
    /// derivation) but are never null; the explanation is always required.
    /// </summary>
    public sealed record Justification
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Justification"/> record.
        /// </summary>
        /// <param name="steps">The ordered derivation steps.</param>
        /// <param name="scripture">The scripture the answer rests on.</param>
        /// <param name="factsUsed">The assertions used as facts.</param>
        /// <param name="explanation">The plain-words explanation.</param>
        public Justification(
            IReadOnlyList<ProofStep> steps,
            IReadOnlyList<ScriptureReference> scripture,
            IReadOnlyList<Assertion> factsUsed,
            string explanation)
        {
            Steps = ReasoningGuard.CopyOf(steps, nameof(steps));
            Scripture = ReasoningGuard.CopyOf(scripture, nameof(scripture));
            FactsUsed = ReasoningGuard.CopyOf(factsUsed, nameof(factsUsed));
            Explanation = ReasoningGuard.NotBlank(explanation, nameof(explanation));
        }

        /// <summary>
        /// The plain-words explanation.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string Explanation { get; }

        /// <summary>
        /// The assertions used as facts.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public IReadOnlyList<Assertion> FactsUsed { get; }

        /// <summary>
        /// The scripture the answer rests on.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<ScriptureReference> Scripture { get; }

        /// <summary>
        /// The ordered derivation steps.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public IReadOnlyList<ProofStep> Steps { get; }

        /// <inheritdoc/>
        public override string ToString()
        {
            System.Text.StringBuilder builder = new System.Text.StringBuilder(nameof(Justification));
            builder.Append(" { ");
            builder.Append("Steps = ").Append(Steps);
            builder.Append(", Scripture = ").Append(Scripture);
            builder.Append(", FactsUsed = ").Append(FactsUsed);
            builder.Append(", Explanation = ").Append(Explanation);
            return builder.Append(" }").ToString();
        }
    }
}
