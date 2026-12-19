// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using System;
using AnointedAutomation.Concepts.Reasoning.Hybrid;

namespace AnointedAutomation.Concepts.Conscience
{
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
