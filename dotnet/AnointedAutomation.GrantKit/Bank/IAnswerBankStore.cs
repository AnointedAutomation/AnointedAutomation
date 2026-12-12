// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;

namespace AnointedAutomation.GrantKit.Bank
{
    /// <summary>
    /// Where the answer bank keeps its answers. The kit ships <see cref="InMemoryAnswerBankStore"/>; a caller that
    /// wants a database writes its own store, with its own asynchronous work inside these synchronous methods.
    /// </summary>
    public interface IAnswerBankStore
    {
        /// <summary>Finds one answer by id.</summary>
        /// <param name="id">The answer id. Not blank.</param>
        /// <returns>The answer, or null when the store has no answer with that id.</returns>
        Answer? Find(string id);

        /// <summary>Saves one answer, replacing a stored answer with the same id.</summary>
        /// <param name="answer">The answer to save. Not null.</param>
        void Save(Answer answer);

        /// <summary>Every stored answer, ordered by id in ordinal order.</summary>
        /// <returns>The answers.</returns>
        IReadOnlyList<Answer> All();
    }
}
