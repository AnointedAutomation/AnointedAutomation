// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.GrantKit.Bank
{
    /// <summary>
    /// An answer bank store held in memory, ordered by id. It has no file or network access.
    /// </summary>
    public sealed class InMemoryAnswerBankStore : IAnswerBankStore
    {
        private readonly SortedDictionary<string, Answer> Answers =
            new SortedDictionary<string, Answer>(StringComparer.Ordinal);

        /// <summary>Finds one answer by id.</summary>
        /// <param name="id">The answer id. Not blank.</param>
        /// <returns>The answer, or null when there is none with that id.</returns>
        /// <exception cref="ArgumentException"><paramref name="id"/> is blank.</exception>
        public Answer? Find(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("An answer id must not be blank.", nameof(id));
            }
            Answer? found;
            if (Answers.TryGetValue(id, out found))
            {
                return found;
            }
            return null;
        }

        /// <summary>Saves one answer, replacing a stored answer with the same id.</summary>
        /// <param name="answer">The answer to save. Not null.</param>
        /// <exception cref="ArgumentNullException"><paramref name="answer"/> is null.</exception>
        public void Save(Answer answer)
        {
            if (answer == null)
            {
                throw new ArgumentNullException(nameof(answer));
            }
            Answers[answer.Id] = answer;
        }

        /// <summary>Every stored answer, ordered by id in ordinal order.</summary>
        /// <returns>The answers.</returns>
        public IReadOnlyList<Answer> All()
        {
            List<Answer> answers = new List<Answer>(Answers.Count);
            foreach (KeyValuePair<string, Answer> entry in Answers)
            {
                answers.Add(entry.Value);
            }
            return answers.AsReadOnly();
        }
    }
}
