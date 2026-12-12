// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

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
}
