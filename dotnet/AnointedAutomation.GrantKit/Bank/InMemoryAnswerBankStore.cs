// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.GrantKit.Bank
{
    /// <summary>
    /// A store that keeps the answers in memory for the life of the process. Useful for tests and for one run, where a
    /// caller saves the exported JSON itself.
    /// </summary>
    public sealed class InMemoryAnswerBankStore : IAnswerBankStore
    {
        private readonly Dictionary<string, Answer> _byId = new Dictionary<string, Answer>(StringComparer.Ordinal);

        /// <summary>Every answer, ordered by id with the ordinal rule, so the order never depends on insertion.</summary>
        /// <returns>Every answer, by id.</returns>
        public IReadOnlyList<Answer> All()
        {
            List<Answer> answers = new List<Answer>(_byId.Values);
            answers.Sort(CompareById);
            return answers.AsReadOnly();
        }

        /// <summary>Finds one answer by id.</summary>
        /// <param name="id">The answer id. Not blank.</param>
        /// <returns>The answer, or null when the store has none with that id.</returns>
        /// <exception cref="ArgumentException">The id is null or blank.</exception>
        public Answer? Find(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("An answer id is required.", nameof(id));
            }
            Answer? found;
            if (_byId.TryGetValue(id, out found))
            {
                return found;
            }
            return null;
        }

        /// <summary>Saves an answer, replacing the one with the same id.</summary>
        /// <param name="answer">The answer to save.</param>
        /// <exception cref="ArgumentNullException">The answer is null.</exception>
        public void Save(Answer answer)
        {
            if (answer == null)
            {
                throw new ArgumentNullException(nameof(answer));
            }
            _byId[answer.Id] = answer;
        }

        private static int CompareById(Answer left, Answer right)
        {
            return string.CompareOrdinal(left.Id, right.Id);
        }
    }
}
