// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using AnointedAutomation.Concepts.Conscience;

namespace AnointedAutomation.Conscience.Cli
{
    /// <summary>
    /// A store of conscience judgments, keyed by owner, action and model, so the same action is never
    /// paid for twice across runs.
    /// </summary>
    public interface IJudgmentStore
    {
        /// <summary>
        /// Finds every stored judgment for the given owner, action key and model.
        /// </summary>
        /// <param name="owner">The owner who ordered the check. Not null.</param>
        /// <param name="actionKey">The stable key of the action. Not null.</param>
        /// <param name="model">The judging model that produced the verdict. Not null.</param>
        /// <returns>The stored judgments; empty when none match.</returns>
        IReadOnlyList<ConscienceResult> Find(string owner, string actionKey, string model);

        /// <summary>
        /// Stores one judgment.
        /// </summary>
        /// <param name="owner">The owner who ordered the check. Not null.</param>
        /// <param name="actionKey">The stable key of the action. Not null.</param>
        /// <param name="model">The judging model that produced the verdict. Not null.</param>
        /// <param name="result">The verdict to store. Not null.</param>
        void Add(string owner, string actionKey, string model, ConscienceResult result);
    }
}
