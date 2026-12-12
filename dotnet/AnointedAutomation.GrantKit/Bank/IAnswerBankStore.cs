// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;

namespace AnointedAutomation.GrantKit.Bank
{
    /// <summary>
    /// Where a bank keeps its answers. The bank only reads and saves whole <see cref="Answer"/> objects, so a caller
    /// can keep them in memory, in a file or in a database without the bank knowing which.
    /// </summary>
    public interface IAnswerBankStore
    {
        /// <summary>Every answer the store holds, in any order.</summary>
        /// <returns>Every answer.</returns>
        IReadOnlyList<Answer> All();

        /// <summary>Finds one answer by id.</summary>
        /// <param name="id">The answer id. Not blank.</param>
        /// <returns>The answer, or null when the store has none with that id.</returns>
        /// <exception cref="System.ArgumentException">The id is null or blank.</exception>
        Answer? Find(string id);

        /// <summary>Saves an answer, replacing the one with the same id.</summary>
        /// <param name="answer">The answer to save.</param>
        /// <exception cref="System.ArgumentNullException">The answer is null.</exception>
        void Save(Answer answer);
    }
}
