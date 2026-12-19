// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.RulesEngine
{
    /// <summary>
    /// A disjunction: true when any child is true. The first child that decides true stops the evaluation, so the
    /// children after it are never read; a child that is indeterminate makes the whole expression indeterminate unless
    /// a later child decides true.
    /// </summary>
    public sealed class AnyOf : RuleExpression
    {
        /// <summary>
        /// Creates a disjunction over at least one child.
        /// </summary>
        /// <param name="id">The expression id, unique within the rule that contains this disjunction.</param>
        /// <param name="children">The children in evaluation order. At least one, none of them null.</param>
        /// <exception cref="ArgumentNullException"><paramref name="id"/> or <paramref name="children"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="id"/> is empty, <paramref name="children"/> is empty,
        /// or a child is null.</exception>
        public AnyOf(string id, IReadOnlyList<RuleExpression> children)
            : base(id)
        {
            if (children == null)
            {
                throw new ArgumentNullException(nameof(children));
            }

            if (children.Count == 0)
            {
                throw new ArgumentException("An AnyOf needs at least one child.", nameof(children));
            }

            List<RuleExpression> copy = new List<RuleExpression>(children.Count);
            for (int i = 0; i < children.Count; i++)
            {
                if (children[i] == null)
                {
                    throw new ArgumentException(
                        "Child " + i + " of the AnyOf with id \"" + id + "\" is null.",
                        nameof(children));
                }

                copy.Add(children[i]);
            }

            Children = copy.AsReadOnly();
        }

        /// <summary>Gets the children in the order they are evaluated.</summary>
        public IReadOnlyList<RuleExpression> Children { get; }
    }
}
