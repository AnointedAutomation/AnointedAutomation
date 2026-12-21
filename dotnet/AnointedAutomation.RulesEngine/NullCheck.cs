// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.RulesEngine
{
    /// <summary>
    /// The only expression that tests for an explicit null: a fact that is present and null is true, a fact that is
    /// present and not null is false, and a fact that is absent is indeterminate with a missing-fact problem. No other
    /// expression reads a null fact as a value.
    /// </summary>
    public sealed class NullCheck : RuleExpression
    {
        /// <summary>
        /// Creates a null check of one fact.
        /// </summary>
        /// <param name="id">The expression id, unique within the rule that contains this check.</param>
        /// <param name="factName">The name of the fact to test. Must not be null.</param>
        /// <exception cref="ArgumentNullException"><paramref name="id"/> or <paramref name="factName"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
        public NullCheck(string id, string factName)
            : base(id)
        {
            if (factName == null)
            {
                throw new ArgumentNullException(nameof(factName));
            }

            FactName = factName;
        }

        /// <summary>Gets the name of the fact this check tests for an explicit null.</summary>
        public string FactName { get; }
    }
}
