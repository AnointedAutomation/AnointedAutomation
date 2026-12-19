// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Xunit;

namespace AnointedAutomation.RulesEngine.Tests
{
    /// <summary>
    /// Proves the README quick start compiles and runs as written, so the example a reader pastes is the code that
    /// executes.
    /// </summary>
    public sealed class ReadmeExampleTests
    {
        /// <summary>
        /// Proves the README quick start builds the adult-in-us rule, evaluates it to True and evaluates all three
        /// expressions in order.
        /// </summary>
        [Fact]
        public void ReadmeExample_Compiles_AndRuns()
        {
            // Keep in step with README.md "Quick start".
            Dictionary<string, object?> facts = new Dictionary<string, object?>
            {
                { "age", 30L },
                { "country", "US" },
                { "renewalDate", new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero) },
            };

            Rule rule = new Rule(
                "adult-in-us",
                new AllOf(
                    "both",
                    new RuleExpression[]
                    {
                        new Comparison("adult", "age", ComparisonOperator.GreaterThanOrEqual, 18L),
                        new Comparison("us", "country", ComparisonOperator.Equal, "US"),
                    }));

            RuleResult result = RuleEvaluator.Evaluate(rule, new FactSet(facts));

            Console.WriteLine(result.Decision);                     // True
            Console.WriteLine(result.EvaluatedExpressionIds.Count); // 3: both, adult, us

            Assert.Equal(RuleDecision.True, result.Decision);
            Assert.Equal(new string[] { "both", "adult", "us" }, result.EvaluatedExpressionIds);
            Assert.Empty(result.Problems);
        }
    }
}
