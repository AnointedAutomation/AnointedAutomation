// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Xunit;

namespace AnointedAutomation.RulesEngine.Tests
{
    /// <summary>
    /// Unit tests for the rule evaluator: equality and ordering over typed facts, AND/OR/NOT with short-circuit, the
    /// three-valued decision for missing, null and mistyped facts, null checks, int widening, exact decimal ordering
    /// and repeatability.
    /// </summary>
    public sealed class RuleEvaluatorTests
    {
        private const string Adult = "adult";
        private const string Amount = "amount";
        private const string Country = "country";
        private const string Either = "either";
        private const string MissingFact = "missing-fact";
        private const string Nickname = "nickname";
        private const string Salary = "salary";
        private const string SalaryCheck = "salary-check";

        /// <summary>
        /// Proves EvaluateAll returns one result per rule in input order over the same fact set.
        /// </summary>
        [Fact]
        public void EvaluateAll_KeepsInputOrder()
        {
            FactSet facts = new FactSet(new Dictionary<string, object?> { { Country, "US" } });
            Rule first = new Rule("first", new Comparison("us", Country, ComparisonOperator.Equal, "US"));
            Rule second = new Rule("second", new Comparison("ca", Country, ComparisonOperator.Equal, "CA"));

            IReadOnlyList<RuleResult> results = RuleEvaluator.EvaluateAll(new Rule[] { first, second }, facts);

            Assert.Equal(2, results.Count);
            Assert.Equal("first", results[0].RuleId);
            Assert.Equal(RuleDecision.True, results[0].Decision);
            Assert.Equal("second", results[1].RuleId);
            Assert.Equal(RuleDecision.False, results[1].Decision);
        }

        /// <summary>
        /// Proves an AND stops at the first false child: the second comparison never runs and its id never appears in
        /// the evaluated ids.
        /// </summary>
        [Fact]
        public void Evaluate_AndShortCircuits_SecondChildNotEvaluated()
        {
            FactSet facts = new FactSet(new Dictionary<string, object?>
            {
                { "age", 30L },
                { Country, "US" },
            });
            Rule rule = new Rule(
                "age-is-99",
                new AllOf(
                    "both",
                    new RuleExpression[]
                    {
                        new Comparison(Adult, "age", ComparisonOperator.Equal, 99L),
                        new Comparison("us", Country, ComparisonOperator.Equal, "US"),
                    }));

            RuleResult result = RuleEvaluator.Evaluate(rule, facts);

            Assert.Equal(RuleDecision.False, result.Decision);
            Assert.Contains(Adult, result.EvaluatedExpressionIds);
            Assert.DoesNotContain("us", result.EvaluatedExpressionIds);
        }

        /// <summary>
        /// Proves an indeterminate child does not end an AND: the conjunction keeps evaluating past it, finds no false
        /// child and ends indeterminate with the child's problem recorded.
        /// </summary>
        [Fact]
        public void Evaluate_AndWithIndeterminateChild_StaysIndeterminate()
        {
            FactSet facts = new FactSet(new Dictionary<string, object?> { { "age", 30L } });
            Rule rule = new Rule(
                "adult-with-country",
                new AllOf(
                    "both",
                    new RuleExpression[]
                    {
                        new Comparison("us", Country, ComparisonOperator.Equal, "US"),
                        new Comparison(Adult, "age", ComparisonOperator.GreaterThanOrEqual, 18L),
                    }));

            RuleResult result = RuleEvaluator.Evaluate(rule, facts);

            Assert.Equal(RuleDecision.Indeterminate, result.Decision);
            Assert.Equal(new string[] { "both", "us", Adult }, result.EvaluatedExpressionIds);
            Assert.Single(result.Problems);
            Assert.Equal(MissingFact, result.Problems[0].Code);
        }

        /// <summary>
        /// Proves decimal ordering is exact: 10.005 is greater than 10.004, a difference no binary floating point
        /// number can be trusted with.
        /// </summary>
        [Fact]
        public void Evaluate_DecimalOrdering_Exact()
        {
            FactSet facts = new FactSet(new Dictionary<string, object?> { { Amount, 10.005m } });
            Rule rule = new Rule(
                Amount,
                new Comparison("amount-over", Amount, ComparisonOperator.GreaterThan, 10.004m));

            RuleResult result = RuleEvaluator.Evaluate(rule, facts);

            Assert.Equal(RuleDecision.True, result.Decision);
            Assert.Empty(result.Problems);
        }
        /// <summary>
        /// Proves an AND of an ordering and an equality over present, correctly typed facts decides True and evaluates
        /// both comparisons (and the conjunction itself) in evaluation order.
        /// </summary>
        [Fact]
        public void Evaluate_EqualityAndOrdering_True()
        {
            FactSet facts = new FactSet(new Dictionary<string, object?>
            {
                { "age", 30L },
                { Country, "US" },
            });
            Rule rule = new Rule(
                "adult-us",
                new AllOf(
                    "both",
                    new RuleExpression[]
                    {
                        new Comparison(Adult, "age", ComparisonOperator.GreaterThanOrEqual, 18L),
                        new Comparison("us", Country, ComparisonOperator.Equal, "US"),
                    }));

            RuleResult result = RuleEvaluator.Evaluate(rule, facts);

            Assert.Equal(RuleDecision.True, result.Decision);
            Assert.Equal(new string[] { "both", Adult, "us" }, result.EvaluatedExpressionIds);
            Assert.Empty(result.Problems);
        }

        /// <summary>
        /// Proves an int fact is widened to long and compares against a long value: 30 >= 18 is true.
        /// </summary>
        [Fact]
        public void Evaluate_IntFactAgainstLongValue_Compares()
        {
            FactSet facts = new FactSet(new Dictionary<string, object?> { { "age", 30 } });
            Rule rule = new Rule(
                Adult,
                new Comparison(Adult, "age", ComparisonOperator.GreaterThanOrEqual, 18L));

            RuleResult result = RuleEvaluator.Evaluate(rule, facts);

            Assert.Equal(RuleDecision.True, result.Decision);
            Assert.Empty(result.Problems);
        }

        /// <summary>
        /// Proves a comparison against a fact the fact set does not have is Indeterminate with a missing-fact problem
        /// that names the expression id and the fact name.
        /// </summary>
        [Fact]
        public void Evaluate_MissingFact_IndeterminateWithMissingFactProblem()
        {
            FactSet facts = new FactSet(new Dictionary<string, object?> { { Country, "US" } });
            Rule rule = new Rule(
                Salary,
                new Comparison(SalaryCheck, Salary, ComparisonOperator.GreaterThan, 100000L));

            RuleResult result = RuleEvaluator.Evaluate(rule, facts);

            Assert.Equal(RuleDecision.Indeterminate, result.Decision);
            Assert.Single(result.Problems);
            RuleProblem problem = result.Problems[0];
            Assert.Equal(SalaryCheck, problem.ExpressionId);
            Assert.Equal(Salary, problem.FactName);
            Assert.Equal(MissingFact, problem.Code);
            Assert.Contains(Salary, problem.Message, StringComparison.Ordinal);
            Assert.Contains(SalaryCheck, result.EvaluatedExpressionIds);
        }

        /// <summary>
        /// Proves a nested NOT over an OR decides correctly: a disjunction of two false comparisons is false, and the
        /// negation of it is true, with every reached id evaluated in evaluation order.
        /// </summary>
        [Fact]
        public void Evaluate_NestedNotOverOr_CorrectDecision()
        {
            FactSet facts = new FactSet(new Dictionary<string, object?>
            {
                { "age", 10 },
                { Country, "CA" },
            });
            Rule rule = new Rule(
                "not-us-or-adult",
                new Not(
                    "negate",
                    new AnyOf(
                        Either,
                        new RuleExpression[]
                        {
                            new Comparison("us", Country, ComparisonOperator.Equal, "US"),
                            new Comparison(Adult, "age", ComparisonOperator.GreaterThanOrEqual, 18L),
                        })));

            RuleResult result = RuleEvaluator.Evaluate(rule, facts);

            Assert.Equal(RuleDecision.True, result.Decision);
            Assert.Equal(new string[] { "negate", Either, "us", Adult }, result.EvaluatedExpressionIds);
            Assert.Empty(result.Problems);
        }

        /// <summary>
        /// Proves Evaluate refuses a null rule and a null fact set instead of inventing a result.
        /// </summary>
        [Fact]
        public void Evaluate_NullArguments_Throw()
        {
            FactSet facts = new FactSet(new Dictionary<string, object?> { { "age", 30L } });
            Rule rule = new Rule(Adult, new Comparison(Adult, "age", ComparisonOperator.GreaterThan, 18L));

            Assert.Throws<ArgumentNullException>(() => RuleEvaluator.Evaluate(null!, facts));
            Assert.Throws<ArgumentNullException>(() => RuleEvaluator.Evaluate(rule, null!));
            Assert.Throws<ArgumentNullException>(() => RuleEvaluator.EvaluateAll(null!, facts));
        }

        /// <summary>
        /// Proves a null check is the way to test for an explicit null: present and null is true, present and not null
        /// is false, and a fact the fact set does not have is indeterminate with a missing-fact problem.
        /// </summary>
        [Fact]
        public void Evaluate_NullCheck_PresentNullTrue_PresentValueFalse_MissingIndeterminate()
        {
            FactSet facts = new FactSet(new Dictionary<string, object?>
            {
                { Nickname, null },
                { Country, "US" },
            });
            Rule presentNull = new Rule("r1", new NullCheck("check-nickname", Nickname));
            Rule presentValue = new Rule("r2", new NullCheck("check-country", Country));
            Rule missing = new Rule("r3", new NullCheck("check-age", "age"));

            RuleResult nullResult = RuleEvaluator.Evaluate(presentNull, facts);
            RuleResult valueResult = RuleEvaluator.Evaluate(presentValue, facts);
            RuleResult missingResult = RuleEvaluator.Evaluate(missing, facts);

            Assert.Equal(RuleDecision.True, nullResult.Decision);
            Assert.Empty(nullResult.Problems);
            Assert.Equal(RuleDecision.False, valueResult.Decision);
            Assert.Empty(valueResult.Problems);
            Assert.Equal(RuleDecision.Indeterminate, missingResult.Decision);
            Assert.Single(missingResult.Problems);
            Assert.Equal("check-age", missingResult.Problems[0].ExpressionId);
            Assert.Equal("age", missingResult.Problems[0].FactName);
            Assert.Equal(MissingFact, missingResult.Problems[0].Code);
        }

        /// <summary>
        /// Proves a comparison against a fact that is present with an explicit null value is Indeterminate with a
        /// null-fact problem, never a false and never a true.
        /// </summary>
        [Fact]
        public void Evaluate_NullFact_IndeterminateWithNullFactProblem()
        {
            FactSet facts = new FactSet(new Dictionary<string, object?> { { Nickname, null } });
            Rule rule = new Rule(
                Nickname,
                new Comparison("nickname-is-bob", Nickname, ComparisonOperator.Equal, "bob"));

            RuleResult result = RuleEvaluator.Evaluate(rule, facts);

            Assert.Equal(RuleDecision.Indeterminate, result.Decision);
            Assert.Single(result.Problems);
            RuleProblem problem = result.Problems[0];
            Assert.Equal("nickname-is-bob", problem.ExpressionId);
            Assert.Equal(Nickname, problem.FactName);
            Assert.Equal("null-fact", problem.Code);
        }

        /// <summary>
        /// Proves an OR stops at the first true child: the second comparison never runs and its id never appears in
        /// the evaluated ids.
        /// </summary>
        [Fact]
        public void Evaluate_OrShortCircuits_OnFirstTrue()
        {
            FactSet facts = new FactSet(new Dictionary<string, object?>
            {
                { "age", 30L },
                { Country, "US" },
            });
            Rule rule = new Rule(
                "us-or-99",
                new AnyOf(
                    Either,
                    new RuleExpression[]
                    {
                        new Comparison("us", Country, ComparisonOperator.Equal, "US"),
                        new Comparison(Adult, "age", ComparisonOperator.Equal, 99L),
                    }));

            RuleResult result = RuleEvaluator.Evaluate(rule, facts);

            Assert.Equal(RuleDecision.True, result.Decision);
            Assert.Contains("us", result.EvaluatedExpressionIds);
            Assert.DoesNotContain(Adult, result.EvaluatedExpressionIds);
        }

        /// <summary>
        /// Proves two runs over identical facts produce identical results: the same decision, the same evaluated ids
        /// in the same order and the same problems field for field.
        /// </summary>
        [Fact]
        public void Evaluate_SameFactsTwice_IdenticalResults()
        {
            FactSet facts = new FactSet(new Dictionary<string, object?>
            {
                { "age", 30L },
            });
            Rule rule = new Rule(
                "adult-or-country",
                new AllOf(
                    "both",
                    new RuleExpression[]
                    {
                        new Comparison(Adult, "age", ComparisonOperator.GreaterThanOrEqual, 18L),
                        new Comparison("us", Country, ComparisonOperator.Equal, "US"),
                    }));

            RuleResult first = RuleEvaluator.Evaluate(rule, facts);
            RuleResult second = RuleEvaluator.Evaluate(rule, facts);

            Assert.Equal(first.RuleId, second.RuleId);
            Assert.Equal(first.Decision, second.Decision);
            Assert.Equal(first.EvaluatedExpressionIds, second.EvaluatedExpressionIds);
            Assert.Equal(first.Problems.Count, second.Problems.Count);
            for (int i = 0; i < first.Problems.Count; i++)
            {
                Assert.Equal(first.Problems[i].ExpressionId, second.Problems[i].ExpressionId);
                Assert.Equal(first.Problems[i].FactName, second.Problems[i].FactName);
                Assert.Equal(first.Problems[i].Code, second.Problems[i].Code);
                Assert.Equal(first.Problems[i].Message, second.Problems[i].Message);
            }

            Assert.Equal(RuleDecision.Indeterminate, first.Decision);
            Assert.Single(first.Problems);
            Assert.Equal(MissingFact, first.Problems[0].Code);
        }

        /// <summary>
        /// Proves a fact of the wrong type is Indeterminate with a type-mismatch problem: the string fact "30" never
        /// equals or orders against the long value 30.
        /// </summary>
        [Fact]
        public void Evaluate_TypeMismatch_IndeterminateWithTypeMismatchProblem()
        {
            FactSet facts = new FactSet(new Dictionary<string, object?> { { "age", "30" } });
            Rule rule = new Rule(
                Adult,
                new Comparison(Adult, "age", ComparisonOperator.GreaterThanOrEqual, 30L));

            RuleResult result = RuleEvaluator.Evaluate(rule, facts);

            Assert.Equal(RuleDecision.Indeterminate, result.Decision);
            Assert.Single(result.Problems);
            RuleProblem problem = result.Problems[0];
            Assert.Equal(Adult, problem.ExpressionId);
            Assert.Equal("age", problem.FactName);
            Assert.Equal("type-mismatch", problem.Code);
            Assert.Contains("String", problem.Message, StringComparison.Ordinal);
            Assert.Contains("Int64", problem.Message, StringComparison.Ordinal);
        }
    }
}
