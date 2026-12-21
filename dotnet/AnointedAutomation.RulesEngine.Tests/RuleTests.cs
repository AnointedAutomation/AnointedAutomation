// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.RulesEngine.Tests
{
    /// <summary>
    /// Unit tests for the rule constructor: every expression id in a condition must be unique, so the evaluated ids of
    /// a result are never ambiguous.
    /// </summary>
    public sealed class RuleTests
    {
        /// <summary>
        /// Proves a rule refuses two expressions with the same id and names the duplicate, no matter how deep in the
        /// condition tree it hides.
        /// </summary>
        [Fact]
        public void Ctor_DuplicateExpressionIds_Throws()
        {
            RuleExpression[] children = new RuleExpression[]
            {
                new Comparison("dup", "age", ComparisonOperator.Equal, 30L),
                new NullCheck("dup", "country"),
            };

            ArgumentException exception = Assert.Throws<ArgumentException>(
                () => new Rule("rule", new AllOf("both", children)));

            Assert.Equal("condition", exception.ParamName);
            Assert.Contains("dup", exception.Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves a duplicate id nested under a Not inside an AnyOf is still caught by the rule constructor.
        /// </summary>
        [Fact]
        public void Ctor_DuplicateIdDeepInTheTree_Throws()
        {
            RuleExpression inner = new Not("negate", new Comparison("dup", "age", ComparisonOperator.Equal, 30L));
            RuleExpression[] children = new RuleExpression[]
            {
                new Comparison("dup", "country", ComparisonOperator.Equal, "US"),
                inner,
            };

            ArgumentException exception = Assert.Throws<ArgumentException>(
                () => new Rule("rule", new AnyOf("either", children)));

            Assert.Contains("dup", exception.Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves an empty rule id is refused at the public boundary instead of producing results with an empty id.
        /// </summary>
        [Fact]
        public void Ctor_EmptyId_Throws()
        {
            ArgumentException exception = Assert.Throws<ArgumentException>(
                () => new Rule(string.Empty, new Comparison("us", "country", ComparisonOperator.Equal, "US")));

            Assert.Equal("id", exception.ParamName);
            Assert.Contains("empty", exception.Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves a null condition is refused at the public boundary instead of failing during evaluation.
        /// </summary>
        [Fact]
        public void Ctor_NullCondition_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new Rule("rule", null!));
        }

        /// <summary>
        /// Proves distinct ids at every level of the same tree are accepted, so a well-formed rule builds.
        /// </summary>
        [Fact]
        public void Ctor_UniqueIds_Builds()
        {
            Rule rule = new Rule(
                "rule",
                new Not(
                    "negate",
                    new AnyOf(
                        "either",
                        new RuleExpression[]
                        {
                            new Comparison("us", "country", ComparisonOperator.Equal, "US"),
                            new NullCheck("check-age", "age"),
                        })));

            Assert.Equal("rule", rule.Id);
            Assert.Equal("negate", rule.Condition.Id);
        }
    }
}
