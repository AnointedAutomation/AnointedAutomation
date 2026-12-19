// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.RulesEngine
{
    /// <summary>
    /// One named rule: an id and the condition to evaluate against a <see cref="FactSet"/>. The constructor checks
    /// that every expression id in the condition is unique, so the evaluated ids of a result are never ambiguous.
    /// </summary>
    public sealed class Rule
    {
        /// <summary>
        /// Creates a rule and checks the condition for duplicate expression ids.
        /// </summary>
        /// <param name="id">The rule id. Must not be null or empty.</param>
        /// <param name="condition">The condition to evaluate. Must not be null.</param>
        /// <exception cref="ArgumentNullException"><paramref name="id"/> or <paramref name="condition"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="id"/> is empty, or the condition uses the same
        /// expression id twice; the message names the duplicate.</exception>
        public Rule(string id, RuleExpression condition)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }

            if (id.Length == 0)
            {
                throw new ArgumentException("A rule id must not be empty.", nameof(id));
            }

            if (condition == null)
            {
                throw new ArgumentNullException(nameof(condition));
            }

            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            CollectExpressionIds(condition, seen, id, nameof(condition));

            Id = id;
            Condition = condition;
        }

        /// <summary>Gets the condition this rule evaluates.</summary>
        public RuleExpression Condition { get; }

        /// <summary>Gets the rule's id.</summary>
        public string Id { get; }

        /// <summary>
        /// Walks the condition and records every expression id, throwing when an id repeats.
        /// </summary>
        /// <param name="expression">The expression to record.</param>
        /// <param name="seen">The ids recorded so far.</param>
        /// <param name="ruleId">The rule's id, for the exception message.</param>
        /// <param name="parameterName">The public constructor parameter to name in the exception.</param>
        /// <exception cref="ArgumentException">The expression id is already in <paramref name="seen"/>.</exception>
        private static void CollectExpressionIds(
            RuleExpression expression,
            HashSet<string> seen,
            string ruleId,
            string parameterName)
        {
            if (!seen.Add(expression.Id))
            {
                throw new ArgumentException(
                    "The rule \"" + ruleId + "\" uses the expression id \"" + expression.Id + "\" more than once.",
                    parameterName);
            }

            AllOf? allOf = expression as AllOf;
            if (allOf != null)
            {
                for (int i = 0; i < allOf.Children.Count; i++)
                {
                    CollectExpressionIds(allOf.Children[i], seen, ruleId, parameterName);
                }

                return;
            }

            AnyOf? anyOf = expression as AnyOf;
            if (anyOf != null)
            {
                for (int i = 0; i < anyOf.Children.Count; i++)
                {
                    CollectExpressionIds(anyOf.Children[i], seen, ruleId, parameterName);
                }

                return;
            }

            Not? not = expression as Not;
            if (not != null)
            {
                CollectExpressionIds(not.Child, seen, ruleId, parameterName);
                return;
            }

            Comparison? comparison = expression as Comparison;
            if (comparison != null)
            {
                return;
            }

            NullCheck? nullCheck = expression as NullCheck;
            if (nullCheck != null)
            {
                return;
            }

            throw new ArgumentException(
                "The rule \"" + ruleId + "\" contains the unknown expression type " + expression.GetType().Name + ".",
                parameterName);
        }
    }
}
