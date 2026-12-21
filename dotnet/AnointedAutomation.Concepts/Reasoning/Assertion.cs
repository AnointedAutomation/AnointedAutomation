// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

namespace AnointedAutomation.Concepts.Reasoning
{
    /// <summary>
    /// A subject-relation-object statement the engines evaluate, e.g. (Act, Violates, Justice).
    /// </summary>
    public sealed record Assertion
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Assertion"/> record.
        /// </summary>
        /// <param name="subject">What the statement is about.</param>
        /// <param name="relation">The claimed relation; <see cref="RelationKind.None"/> is rejected.</param>
        /// <param name="object">What the subject is related to.</param>
        public Assertion(ConceptRef subject, RelationKind relation, ConceptRef @object)
        {
            Subject = ReasoningGuard.NotNull(subject, nameof(subject));
            Relation = ReasoningGuard.DefinedAndSet(relation, nameof(relation));
            Object = ReasoningGuard.NotNull(@object, nameof(@object));
        }

        /// <summary>
        /// What the subject is related to.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public ConceptRef Object { get; }

        /// <summary>
        /// The claimed relation.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public RelationKind Relation { get; }

        /// <summary>
        /// What the statement is about.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public ConceptRef Subject { get; }

        /// <inheritdoc/>
        public override string ToString()
        {
            System.Text.StringBuilder builder = new System.Text.StringBuilder(nameof(Assertion));
            builder.Append(" { ");
            builder.Append("Subject = ").Append(Subject);
            builder.Append(", Relation = ").Append(Relation);
            builder.Append(", Object = ").Append(Object);
            return builder.Append(" }").ToString();
        }
    }
}
