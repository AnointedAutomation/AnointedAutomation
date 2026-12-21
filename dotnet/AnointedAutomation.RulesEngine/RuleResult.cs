// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace AnointedAutomation.RulesEngine
{
    /// <summary>
    /// The outcome of evaluating one rule: the rule's id, the three-valued decision, the ids of the expressions that
    /// were actually evaluated in evaluation order, and the problems that made the decision indeterminate. The result is
    /// immutable; the same rule over the same facts always produces an equal result.
    /// </summary>
    public sealed class RuleResult
    {
        /// <summary>
        /// Creates a result from the evaluation's own lists, which it copies so later changes cannot reach the result.
        /// </summary>
        /// <param name="ruleId">The rule's id.</param>
        /// <param name="decision">The three-valued decision.</param>
        /// <param name="evaluatedExpressionIds">The evaluated expression ids in evaluation order.</param>
        /// <param name="problems">The problems in the order they were found.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        internal RuleResult(
            string ruleId,
            RuleDecision decision,
            IReadOnlyList<string> evaluatedExpressionIds,
            IReadOnlyList<RuleProblem> problems)
        {
            if (ruleId == null)
            {
                throw new ArgumentNullException(nameof(ruleId));
            }

            if (evaluatedExpressionIds == null)
            {
                throw new ArgumentNullException(nameof(evaluatedExpressionIds));
            }

            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            string[] idsCopy = new string[evaluatedExpressionIds.Count];
            for (int i = 0; i < idsCopy.Length; i++)
            {
                idsCopy[i] = evaluatedExpressionIds[i];
            }

            RuleProblem[] problemsCopy = new RuleProblem[problems.Count];
            for (int i = 0; i < problemsCopy.Length; i++)
            {
                problemsCopy[i] = problems[i];
            }

            RuleId = ruleId;
            Decision = decision;
            EvaluatedExpressionIds = new ReadOnlyCollection<string>(idsCopy);
            Problems = new ReadOnlyCollection<RuleProblem>(problemsCopy);
        }

        /// <summary>Gets the three-valued decision for the supplied facts.</summary>
        public RuleDecision Decision { get; }

        /// <summary>
        /// Gets the ids of the expressions that were evaluated, in evaluation order. Children skipped by a
        /// short-circuit are absent.
        /// </summary>
        public IReadOnlyList<string> EvaluatedExpressionIds { get; }

        /// <summary>Gets the problems found while evaluating, in the order they were found.</summary>
        public IReadOnlyList<RuleProblem> Problems { get; }

        /// <summary>Gets the id of the rule that was evaluated.</summary>
        public string RuleId { get; }
    }
}
