// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Concepts.Reasoning.Hybrid;

namespace AnointedAutomation.Concepts.Conscience
{
    /// <summary>
    /// Where a judgment is kept, private to its owner, so the same action content never costs a second
    /// paid model call. The core ships only <see cref="InMemoryJudgmentStore"/>; a consumer that needs
    /// durability supplies its own store, as with <see cref="IInterpretationStore"/>.
    /// </summary>
    public interface IJudgmentStore
    {
        /// <summary>
        /// Stores one judgment, or returns the record already stored for the same owner, action key and
        /// model. The call is idempotent, so two concurrent checks of one action cannot fail each other.
        /// </summary>
        /// <param name="record">The record to store; not null.</param>
        /// <param name="cancellationToken">Cancels the write.</param>
        /// <returns>The stored record: <paramref name="record"/> when it was new, otherwise the first one.</returns>
        Task<JudgmentRecord> AddOrGet(JudgmentRecord record, CancellationToken cancellationToken);

        /// <summary>
        /// Finds the owner's judgment for an action key and model.
        /// </summary>
        /// <param name="owner">The owner; not null.</param>
        /// <param name="actionKey">The action key; not blank.</param>
        /// <param name="model">The model name; not blank.</param>
        /// <param name="cancellationToken">Cancels the read.</param>
        /// <returns>The record, or null when the owner has none.</returns>
        Task<JudgmentRecord?> Find(OwnerScope owner, string actionKey, string model, CancellationToken cancellationToken);
    }

    /// <summary>
    /// A thread-safe, process-local <see cref="IJudgmentStore"/>. Records are keyed per owner, action key
    /// and model, so a read never touches another owner's judgments.
    /// </summary>
    public sealed class InMemoryJudgmentStore : IJudgmentStore
    {
        private readonly object gate = new object();
        private readonly Dictionary<string, JudgmentRecord> byKey = new Dictionary<string, JudgmentRecord>(StringComparer.Ordinal);

        /// <inheritdoc/>
        /// <exception cref="ArgumentNullException">The record is null.</exception>
        public Task<JudgmentRecord> AddOrGet(JudgmentRecord record, CancellationToken cancellationToken)
        {
            if (record == null)
            {
                throw new ArgumentNullException(nameof(record));
            }

            cancellationToken.ThrowIfCancellationRequested();
            string key = KeyOf(record.Owner, record.ActionKey, record.Model);
            lock (gate)
            {
                JudgmentRecord? stored;
                if (byKey.TryGetValue(key, out stored))
                {
                    return Task.FromResult(stored);
                }

                byKey.Add(key, record);
                return Task.FromResult(record);
            }
        }

        /// <inheritdoc/>
        public Task<JudgmentRecord?> Find(OwnerScope owner, string actionKey, string model, CancellationToken cancellationToken)
        {
            if (owner == null)
            {
                throw new ArgumentNullException(nameof(owner));
            }

            if (string.IsNullOrWhiteSpace(actionKey))
            {
                throw new ArgumentException("An action key is required.", nameof(actionKey));
            }

            if (string.IsNullOrWhiteSpace(model))
            {
                throw new ArgumentException("A model name is required.", nameof(model));
            }

            cancellationToken.ThrowIfCancellationRequested();
            lock (gate)
            {
                JudgmentRecord? record;
                if (byKey.TryGetValue(KeyOf(owner, actionKey, model), out record))
                {
                    return Task.FromResult<JudgmentRecord?>(record);
                }

                return Task.FromResult<JudgmentRecord?>(null);
            }
        }

        /// <summary>
        /// Builds the store key, which names the owner so a read is private.
        /// </summary>
        /// <param name="owner">The owner.</param>
        /// <param name="actionKey">The action key.</param>
        /// <param name="model">The model name.</param>
        /// <returns>The key.</returns>
        private static string KeyOf(OwnerScope owner, string actionKey, string model)
        {
            return owner.OwnerId + "|" + actionKey + "|" + model;
        }
    }

    /// <summary>
    /// One stored judgment: the owner it is private to, the action key and model it was made for, the raw
    /// reply, the result and when it was made. Immutable.
    /// </summary>
    public sealed record JudgmentRecord
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="JudgmentRecord"/> record.
        /// </summary>
        /// <param name="owner">The owner; not null.</param>
        /// <param name="actionKey">The action key; not blank.</param>
        /// <param name="model">The model name; not blank.</param>
        /// <param name="reply">The raw reply; not blank.</param>
        /// <param name="result">The result; not null.</param>
        /// <param name="judgedAt">When the judgment was made.</param>
        /// <exception cref="ArgumentNullException">The owner or result is null.</exception>
        /// <exception cref="ArgumentException">A text is blank, or the time is the default value.</exception>
        public JudgmentRecord(
            OwnerScope owner,
            string actionKey,
            string model,
            string reply,
            ConscienceResult result,
            DateTimeOffset judgedAt)
        {
            if (owner == null)
            {
                throw new ArgumentNullException(nameof(owner));
            }

            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            if (string.IsNullOrWhiteSpace(actionKey))
            {
                throw new ArgumentException("A judgment record needs its action key.", nameof(actionKey));
            }

            if (string.IsNullOrWhiteSpace(model))
            {
                throw new ArgumentException("A judgment record needs its model.", nameof(model));
            }

            if (string.IsNullOrWhiteSpace(reply))
            {
                throw new ArgumentException("A judgment record needs the raw reply.", nameof(reply));
            }

            if (judgedAt == default(DateTimeOffset))
            {
                throw new ArgumentException("A judgment record needs its time.", nameof(judgedAt));
            }

            Owner = owner;
            ActionKey = actionKey;
            Model = model;
            Reply = reply;
            Result = result;
            JudgedAt = judgedAt;
        }

        /// <summary>Gets the owner the record is private to.</summary>
        public OwnerScope Owner { get; }

        /// <summary>Gets the action key.</summary>
        public string ActionKey { get; }

        /// <summary>Gets the model name.</summary>
        public string Model { get; }

        /// <summary>Gets the raw reply.</summary>
        public string Reply { get; }

        /// <summary>Gets the result.</summary>
        public ConscienceResult Result { get; }

        /// <summary>Gets when the judgment was made.</summary>
        public DateTimeOffset JudgedAt { get; }
    }
}
