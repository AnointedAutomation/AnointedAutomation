// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.RulesEngine
{
    /// <summary>
    /// One node of a rule's condition: a comparison, a boolean combination, a negation or a null check. An expression
    /// is data the caller builds, never code the library executes, so evaluation is deterministic and offline.
    /// </summary>
    public abstract class RuleExpression
    {
        /// <summary>
        /// Gives the expression its caller-assigned id.
        /// </summary>
        /// <param name="id">The id, unique within the rule that contains this expression. Must not be null or empty.</param>
        /// <exception cref="ArgumentNullException"><paramref name="id"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
        private protected RuleExpression(string id)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }

            if (id.Length == 0)
            {
                throw new ArgumentException("An expression id must not be empty.", nameof(id));
            }

            Id = id;
        }

        /// <summary>
        /// Gets the caller-assigned id of this expression, unique within the rule that contains it.
        /// </summary>
        public string Id { get; }
    }
}
