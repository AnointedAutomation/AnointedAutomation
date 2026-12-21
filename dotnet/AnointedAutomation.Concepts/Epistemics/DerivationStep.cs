// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

namespace AnointedAutomation.Concepts.Epistemics
{
    /// <summary>
    /// One step in how a verdict was reached: which authority (foundational claim or peer claim)
    /// touched which proposition, and what happened, including recorded domain skips so the
    /// engine's neutrality is auditable.
    /// </summary>
    public class DerivationStep
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="DerivationStep"/> class.
        /// </summary>
        /// <param name="authority">Name of the foundational or peer claim involved.</param>
        /// <param name="propositionName">The proposition the step turned on.</param>
        /// <param name="outcome">What happened, in plain words.</param>
        public DerivationStep(string authority, string propositionName, string outcome)
        {
            if (string.IsNullOrWhiteSpace(authority))
            {
                throw new System.ArgumentException("A step requires an authority.", nameof(authority));
            }

            if (string.IsNullOrWhiteSpace(propositionName))
            {
                throw new System.ArgumentException("A step requires a proposition.", nameof(propositionName));
            }

            if (string.IsNullOrWhiteSpace(outcome))
            {
                throw new System.ArgumentException("A step requires an outcome.", nameof(outcome));
            }

            Authority = authority;
            PropositionName = propositionName;
            Outcome = outcome;
        }

        /// <summary>
        /// Name of the foundational or peer claim involved.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Authority
        {
            get;
        }

        /// <summary>
        /// What happened, in plain words.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string Outcome
        {
            get;
        }

        /// <summary>
        /// The proposition the step turned on.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string PropositionName
        {
            get;
        }
    }
}
