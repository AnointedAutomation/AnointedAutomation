// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.RulesEngine
{
    /// <summary>
    /// Evaluates a <see cref="Rule"/> against a <see cref="FactSet"/>: pure, synchronous and in memory, with no I/O,
    /// no clock and no code execution beyond the expression tree. A comparison whose fact is missing, null or of
    /// another type is indeterminate with a problem, and the boolean operators short-circuit: the first child that
    /// decides the whole expression stops the evaluation, so skipped children never appear in the evaluated ids.
    /// </summary>
    public static class RuleEvaluator
    {
        /// <summary>
        /// Evaluates one rule against the supplied facts.
        /// </summary>
        /// <param name="rule">The rule to evaluate. Must not be null.</param>
        /// <param name="facts">The facts to evaluate against. Must not be null.</param>
        /// <returns>The rule's id, the three-valued decision, the evaluated expression ids in evaluation order and the
        /// problems found. The result is immutable.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="rule"/> or <paramref name="facts"/> is null.</exception>
        public static RuleResult Evaluate(Rule rule, FactSet facts)
        {
            if (rule == null)
            {
                throw new ArgumentNullException(nameof(rule));
            }

            if (facts == null)
            {
                throw new ArgumentNullException(nameof(facts));
            }

            List<string> evaluated = new List<string>();
            List<RuleProblem> problems = new List<RuleProblem>();
            RuleDecision decision = EvaluateExpression(rule.Condition, facts, evaluated, problems);

            return new RuleResult(rule.Id, decision, evaluated, problems);
        }

        /// <summary>
        /// Evaluates several rules against the same facts, in input order.
        /// </summary>
        /// <param name="rules">The rules to evaluate, in the order their results are returned. Must not be null.
        /// </param>
        /// <param name="facts">The facts to evaluate against. Must not be null.</param>
        /// <returns>One result per rule, in input order. The list is read-only.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="rules"/> or <paramref name="facts"/> is null, or
        /// <paramref name="rules"/> contains a null rule.</exception>
        public static IReadOnlyList<RuleResult> EvaluateAll(IReadOnlyList<Rule> rules, FactSet facts)
        {
            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            if (facts == null)
            {
                throw new ArgumentNullException(nameof(facts));
            }

            RuleResult[] results = new RuleResult[rules.Count];
            for (int i = 0; i < results.Length; i++)
            {
                results[i] = Evaluate(rules[i], facts);
            }

            return Array.AsReadOnly(results);
        }

        /// <summary>Compares a fact with a rule value of the same kind.</summary>
        /// <param name="fact">The fact value.</param>
        /// <param name="value">The value in the rule.</param>
        /// <returns>Negative, zero or positive as the fact is less than, equal to or greater than the value.</returns>
        private static int CompareOrdered(object fact, object value)
        {
            if (fact is string factString)
            {
                return string.CompareOrdinal(factString, (string)value);
            }

            return ((IComparable)fact).CompareTo(value);
        }

        /// <summary>
        /// Applies the comparison's operator to an already type-checked fact and value.
        /// </summary>
        /// <param name="comparison">The comparison to apply.</param>
        /// <param name="fact">The fact, normalized to the comparison value's type.</param>
        /// <returns>True or false; never indeterminate.</returns>
        private static RuleDecision Decide(Comparison comparison, object fact)
        {
            ComparisonOperator op = comparison.Operator;
            object value = comparison.Value;
            if (op == ComparisonOperator.Equal || op == ComparisonOperator.NotEqual)
            {
                return DecideEquality(op, fact, value);
            }

            return DecideOrdering(op, fact, value);
        }

        /// <summary>Evaluates an equality or inequality comparison.</summary>
        /// <param name="op">The comparison operator.</param>
        /// <param name="fact">The fact value.</param>
        /// <param name="value">The value in the rule.</param>
        /// <returns>The decision.</returns>
        private static RuleDecision DecideEquality(ComparisonOperator op, object fact, object value)
        {
            bool equal;
            if (fact is string factString)
            {
                equal = string.Equals(factString, (string)value, StringComparison.Ordinal);
            }
            else
            {
                equal = fact.Equals(value);
            }

            if (op == ComparisonOperator.Equal)
            {
                return equal ? RuleDecision.True : RuleDecision.False;
            }

            return equal ? RuleDecision.False : RuleDecision.True;
        }

        /// <summary>Evaluates an ordering comparison such as less than or greater than.</summary>
        /// <param name="op">The comparison operator.</param>
        /// <param name="fact">The fact value.</param>
        /// <param name="value">The value in the rule.</param>
        /// <returns>The decision.</returns>
        private static RuleDecision DecideOrdering(ComparisonOperator op, object fact, object value)
        {
            int order = CompareOrdered(fact, value);
            return op switch
            {
                ComparisonOperator.LessThan => ToDecision(order < 0),
                ComparisonOperator.LessThanOrEqual => ToDecision(order <= 0),
                ComparisonOperator.GreaterThan => ToDecision(order > 0),
                ComparisonOperator.GreaterThanOrEqual => ToDecision(order >= 0),
                _ => throw new InvalidOperationException(
                    "The comparison operator " + op + " is not one this evaluator knows."),
            };
        }

        /// <summary>
        /// Evaluates a conjunction, stopping at the first child that decides false.
        /// </summary>
        /// <param name="allOf">The conjunction to evaluate.</param>
        /// <param name="facts">The facts to read.</param>
        /// <param name="evaluated">The evaluated ids, in evaluation order.</param>
        /// <param name="problems">The problems, in the order they are found.</param>
        /// <returns>False as soon as a child is false; indeterminate when no child is false and one was
        /// indeterminate; otherwise true.</returns>
        private static RuleDecision EvaluateAllOf(
            AllOf allOf,
            FactSet facts,
            List<string> evaluated,
            List<RuleProblem> problems)
        {
            bool indeterminate = false;
            for (int i = 0; i < allOf.Children.Count; i++)
            {
                RuleDecision child = EvaluateExpression(allOf.Children[i], facts, evaluated, problems);
                if (child == RuleDecision.False)
                {
                    return RuleDecision.False;
                }

                if (child == RuleDecision.Indeterminate)
                {
                    indeterminate = true;
                }
            }

            return indeterminate ? RuleDecision.Indeterminate : RuleDecision.True;
        }

        /// <summary>
        /// Evaluates a disjunction, stopping at the first child that decides true.
        /// </summary>
        /// <param name="anyOf">The disjunction to evaluate.</param>
        /// <param name="facts">The facts to read.</param>
        /// <param name="evaluated">The evaluated ids, in evaluation order.</param>
        /// <param name="problems">The problems, in the order they are found.</param>
        /// <returns>True as soon as a child is true; indeterminate when no child is true and one was indeterminate;
        /// otherwise false.</returns>
        private static RuleDecision EvaluateAnyOf(
            AnyOf anyOf,
            FactSet facts,
            List<string> evaluated,
            List<RuleProblem> problems)
        {
            bool indeterminate = false;
            for (int i = 0; i < anyOf.Children.Count; i++)
            {
                RuleDecision child = EvaluateExpression(anyOf.Children[i], facts, evaluated, problems);
                if (child == RuleDecision.True)
                {
                    return RuleDecision.True;
                }

                if (child == RuleDecision.Indeterminate)
                {
                    indeterminate = true;
                }
            }

            return indeterminate ? RuleDecision.Indeterminate : RuleDecision.False;
        }

        /// <summary>
        /// Reads the comparison's fact and compares it with the comparison's value, or returns indeterminate with a
        /// problem when the fact is missing, null or of another type.
        /// </summary>
        /// <param name="comparison">The comparison to evaluate.</param>
        /// <param name="facts">The facts to read.</param>
        /// <param name="problems">The problems, in the order they are found.</param>
        /// <returns>The comparison's three-valued decision.</returns>
        private static RuleDecision EvaluateComparison(
            Comparison comparison,
            FactSet facts,
            List<RuleProblem> problems)
        {
            object? raw;
            if (!facts.TryGet(comparison.FactName, out raw))
            {
                problems.Add(MissingFact(comparison.Id, comparison.FactName));
                return RuleDecision.Indeterminate;
            }

            if (raw == null)
            {
                problems.Add(NullFact(comparison.Id, comparison.FactName));
                return RuleDecision.Indeterminate;
            }

            object fact = raw;
            Type factType = fact.GetType();
            if (factType == typeof(int))
            {
                fact = (long)(int)fact;
                factType = typeof(long);
            }

            Type valueType = comparison.Value.GetType();
            if (factType != valueType)
            {
                problems.Add(TypeMismatch(comparison.Id, comparison.FactName, factType, valueType));
                return RuleDecision.Indeterminate;
            }

            return Decide(comparison, fact);
        }

        /// <summary>
        /// Evaluates one expression, recording its id and any problem it finds in the lists the caller passed down.
        /// </summary>
        /// <param name="expression">The expression to evaluate.</param>
        /// <param name="facts">The facts to read.</param>
        /// <param name="evaluated">The evaluated ids, in evaluation order.</param>
        /// <param name="problems">The problems, in the order they are found.</param>
        /// <returns>The expression's three-valued decision.</returns>
        private static RuleDecision EvaluateExpression(
            RuleExpression expression,
            FactSet facts,
            List<string> evaluated,
            List<RuleProblem> problems)
        {
            evaluated.Add(expression.Id);

            Comparison? comparison = expression as Comparison;
            if (comparison != null)
            {
                return EvaluateComparison(comparison, facts, problems);
            }

            AllOf? allOf = expression as AllOf;
            if (allOf != null)
            {
                return EvaluateAllOf(allOf, facts, evaluated, problems);
            }

            AnyOf? anyOf = expression as AnyOf;
            if (anyOf != null)
            {
                return EvaluateAnyOf(anyOf, facts, evaluated, problems);
            }

            Not? not = expression as Not;
            if (not != null)
            {
                return EvaluateNot(not, facts, evaluated, problems);
            }

            NullCheck? nullCheck = expression as NullCheck;
            if (nullCheck != null)
            {
                return EvaluateNullCheck(nullCheck, facts, problems);
            }

            throw new InvalidOperationException(
                "The evaluator does not know the expression type " + expression.GetType().Name + ".");
        }

        /// <summary>
        /// Evaluates a negation, swapping true and false and keeping indeterminate.
        /// </summary>
        /// <param name="not">The negation to evaluate.</param>
        /// <param name="facts">The facts to read.</param>
        /// <param name="evaluated">The evaluated ids, in evaluation order.</param>
        /// <param name="problems">The problems, in the order they are found.</param>
        /// <returns>The negated child decision.</returns>
        private static RuleDecision EvaluateNot(
            Not not,
            FactSet facts,
            List<string> evaluated,
            List<RuleProblem> problems)
        {
            RuleDecision child = EvaluateExpression(not.Child, facts, evaluated, problems);
            if (child == RuleDecision.True)
            {
                return RuleDecision.False;
            }

            if (child == RuleDecision.False)
            {
                return RuleDecision.True;
            }

            return RuleDecision.Indeterminate;
        }

        /// <summary>
        /// Evaluates a null check: present and null is true, present and not null is false, absent is indeterminate
        /// with a missing-fact problem.
        /// </summary>
        /// <param name="nullCheck">The null check to evaluate.</param>
        /// <param name="facts">The facts to read.</param>
        /// <param name="problems">The problems, in the order they are found.</param>
        /// <returns>The check's three-valued decision.</returns>
        private static RuleDecision EvaluateNullCheck(
            NullCheck nullCheck,
            FactSet facts,
            List<RuleProblem> problems)
        {
            object? value;
            if (!facts.TryGet(nullCheck.FactName, out value))
            {
                problems.Add(MissingFact(nullCheck.Id, nullCheck.FactName));
                return RuleDecision.Indeterminate;
            }

            return value == null ? RuleDecision.True : RuleDecision.False;
        }

        /// <summary>
        /// Builds the problem for a fact the fact set does not have.
        /// </summary>
        /// <param name="expressionId">The expression that read the fact.</param>
        /// <param name="factName">The absent fact's name.</param>
        /// <returns>The missing-fact problem.</returns>
        private static RuleProblem MissingFact(string expressionId, string factName)
        {
            return new RuleProblem(
                expressionId,
                factName,
                "missing-fact",
                "The fact \"" + factName + "\" is not in the fact set.");
        }

        /// <summary>
        /// Builds the problem for a fact that is present with an explicit null value.
        /// </summary>
        /// <param name="expressionId">The expression that read the fact.</param>
        /// <param name="factName">The null fact's name.</param>
        /// <returns>The null-fact problem.</returns>
        private static RuleProblem NullFact(string expressionId, string factName)
        {
            return new RuleProblem(
                expressionId,
                factName,
                "null-fact",
                "The fact \"" + factName + "\" is present but null.");
        }

        /// <summary>Converts a boolean to a rule decision.</summary>
        /// <param name="value">The boolean.</param>
        /// <returns>True or False as a decision.</returns>
        private static RuleDecision ToDecision(bool value)
        {
            return value ? RuleDecision.True : RuleDecision.False;
        }

        /// <summary>
        /// Builds the problem for a fact whose type does not match the comparison value's type.
        /// </summary>
        /// <param name="expressionId">The expression that read the fact.</param>
        /// <param name="factName">The mismatched fact's name.</param>
        /// <param name="factType">The fact's runtime type.</param>
        /// <param name="valueType">The comparison value's runtime type.</param>
        /// <returns>The type-mismatch problem.</returns>
        private static RuleProblem TypeMismatch(
            string expressionId,
            string factName,
            Type factType,
            Type valueType)
        {
            return new RuleProblem(
                expressionId,
                factName,
                "type-mismatch",
                "The fact \"" + factName + "\" is of type " + factType.Name + ", but the comparison value is of type "
                + valueType.Name + ".");
        }
    }
}
