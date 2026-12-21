// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using AnointedAutomation.Concepts.Reasoning.Language;

namespace AnointedAutomation.Concepts.Reasoning.Hybrid
{
    /// <summary>
    /// One language-engine answer kept in the <see cref="InterpretationLedger"/>, private to its owner.
    /// </summary>
    public sealed record InterpretationEntry
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="InterpretationEntry"/> record.
        /// </summary>
        /// <param name="id">The entry id.</param>
        /// <param name="owner">The user or chat the entry belongs to.</param>
        /// <param name="exchange">The query hash, query and language-derived answer.</param>
        /// <param name="interpretation">The full validated interpretation behind the answer.</param>
        /// <param name="provenance">Where the answer came from: always the language engine, unverified when recorded.</param>
        /// <param name="status">The review state.</param>
        /// <param name="reviewNote">The last reviewer's note; empty until reviewed, never null.</param>
        public InterpretationEntry(
            string id,
            OwnerScope owner,
            InterpretationExchange exchange,
            Interpretation interpretation,
            Provenance provenance,
            InterpretationStatus status,
            string reviewNote)
        {
            Id = ReasoningGuard.NotBlank(id, nameof(id));
            Owner = ReasoningGuard.NotNull(owner, nameof(owner));
            QueryKey = ReasoningGuard.NotBlank(exchange.QueryKey, nameof(exchange) + "." + nameof(exchange.QueryKey));
            Query = ReasoningGuard.NotNull(exchange.Query, nameof(exchange) + "." + nameof(exchange.Query));
            Answer = ReasoningGuard.NotNull(exchange.Answer, nameof(exchange) + "." + nameof(exchange.Answer));
            Interpretation = ReasoningGuard.NotNull(interpretation, nameof(interpretation));
            Provenance = ReasoningGuard.NotNull(provenance, nameof(provenance));
            if (provenance.Source != AnswerSource.Language)
            {
                throw new System.ArgumentException("Only language-derived answers belong in the ledger.", nameof(provenance));
            }

            Status = ReasoningGuard.DefinedAndSet(status, nameof(status));
            ReviewNote = ReasoningGuard.NotNull(reviewNote, nameof(reviewNote));
        }

        /// <summary>Gets the language-derived answer.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public Answer Answer { get; }

        /// <summary>Gets the entry id.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Id { get; }

        /// <summary>Gets the full interpretation.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public Interpretation Interpretation { get; }

        /// <summary>Gets the owner the entry is private to.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public OwnerScope Owner { get; }

        /// <summary>Gets the provenance recorded with the entry.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public Provenance Provenance { get; }

        /// <summary>Gets the query asked.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public Query Query { get; }

        /// <summary>Gets the query hash.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string QueryKey { get; }

        /// <summary>Gets the last reviewer's note.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public string ReviewNote { get; }

        /// <summary>Gets the review state.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public InterpretationStatus Status { get; }

        /// <summary>
        /// Returns a copy with a new status and note.
        /// </summary>
        /// <param name="status">The new status.</param>
        /// <param name="note">The reviewer's note.</param>
        /// <returns>The reviewed entry.</returns>
        public InterpretationEntry Reviewed(InterpretationStatus status, string note)
        {
            return new InterpretationEntry(Id, Owner, new InterpretationExchange { QueryKey = QueryKey, Query = Query, Answer = Answer }, Interpretation, Provenance, status, ReasoningGuard.NotBlank(note, nameof(note)));
        }

        /// <inheritdoc/>
        public override string ToString()
        {
            System.Text.StringBuilder builder = new System.Text.StringBuilder(nameof(InterpretationEntry));
            builder.Append(" { ");
            builder.Append("Id = ").Append(Id);
            builder.Append(", Owner = ").Append(Owner);
            builder.Append(", QueryKey = ").Append(QueryKey);
            builder.Append(", Query = ").Append(Query);
            builder.Append(", Answer = ").Append(Answer);
            builder.Append(", Interpretation = ").Append(Interpretation);
            builder.Append(", Provenance = ").Append(Provenance);
            builder.Append(", Status = ").Append(Status);
            builder.Append(", ReviewNote = ").Append(ReviewNote);
            return builder.Append(" }").ToString();
        }
    }
}
