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
    /// A thread-safe, process-local <see cref="IJudgmentStore"/>. Records are keyed per owner, action key
    /// and model, so a read never touches another owner's judgments.
    /// </summary>
    public sealed class InMemoryJudgmentStore : IJudgmentStore
    {
        private readonly Dictionary<string, JudgmentRecord> byKey = new Dictionary<string, JudgmentRecord>(StringComparer.Ordinal);
        private readonly System.Threading.Lock gate = new System.Threading.Lock();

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
}
