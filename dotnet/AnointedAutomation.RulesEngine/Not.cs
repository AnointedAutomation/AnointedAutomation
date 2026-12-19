// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.RulesEngine
{
    /// <summary>
    /// A negation: true when the child is false, false when the child is true, and indeterminate when the child is
    /// indeterminate, because an unknown fact is never coerced to false.
    /// </summary>
    public sealed class Not : RuleExpression
    {
        /// <summary>
        /// Creates a negation of one child.
        /// </summary>
        /// <param name="id">The expression id, unique within the rule that contains this negation.</param>
        /// <param name="child">The expression to negate. Must not be null.</param>
        /// <exception cref="ArgumentNullException"><paramref name="id"/> or <paramref name="child"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
        public Not(string id, RuleExpression child)
            : base(id)
        {
            if (child == null)
            {
                throw new ArgumentNullException(nameof(child));
            }

            Child = child;
        }

        /// <summary>Gets the expression this negation inverts.</summary>
        public RuleExpression Child { get; }
    }
}
