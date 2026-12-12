// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using AnointedAutomation.AdGrantsCompliance.Rules;
using Xunit;

namespace AnointedAutomation.AdGrantsCompliance.Tests
{
    /// <summary>
    /// Holds the rule coverage matrix, the Rules table of the package README, to the rule registry the linter runs. The
    /// table names every rule with its severity, what it checks and the policy page it cites, so a person can read what
    /// the kit checks without opening the code.
    /// </summary>
    public sealed class RuleCoverageTests
    {
        /// <summary>
        /// Every rule the linter runs has a row in the matrix, and the matrix has no row for a rule that no longer exists,
        /// so a new rule cannot ship undocumented and a deleted one cannot linger in the README.
        /// </summary>
        [Fact]
        public void Coverage_Matrix_HoldsExactlyTheRulesOfTheLinter()
        {
            ComplianceLinter linter = new ComplianceLinter(new ComplianceOptions());
            string readme = Readme();

            for (int i = 0; i < linter.Rules.Count; i++)
            {
                AdGrantsRule rule = linter.Rules[i];
                Assert.True(Row(readme, rule.Id) != null, "The matrix has no row for the rule '" + rule.Id + "'.");
            }

            Assert.Equal(linter.Rules.Count, RowCount(readme));
        }

        /// <summary>
        /// Every row of the matrix cites the same policy page the rule cites, so the table cannot promise one page while
        /// the findings point at another.
        /// </summary>
        [Fact]
        public void Coverage_EveryRow_CitesThePolicyPageTheRuleCites()
        {
            ComplianceLinter linter = new ComplianceLinter(new ComplianceOptions());
            string readme = Readme();

            for (int i = 0; i < linter.Rules.Count; i++)
            {
                AdGrantsRule rule = linter.Rules[i];
                string? row = Row(readme, rule.Id);

                Assert.NotNull(row);
                Assert.Contains("(" + rule.Source.Url + ")", row, StringComparison.Ordinal);
            }
        }

        /// <summary>
        /// Every rule whose policy wording is unconfirmed says so in its row, so a reader knows before a gate fails that
        /// the page does not settle the rule.
        /// </summary>
        [Fact]
        public void Coverage_UnconfirmedRules_SaySoInTheMatrix()
        {
            ComplianceLinter linter = new ComplianceLinter(new ComplianceOptions());
            string readme = Readme();
            int unconfirmed = 0;

            for (int i = 0; i < linter.Rules.Count; i++)
            {
                AdGrantsRule rule = linter.Rules[i];
                if (rule.confidence != FindingConfidence.Unconfirmed)
                {
                    continue;
                }

                unconfirmed++;
                string? row = Row(readme, rule.Id);

                Assert.NotNull(row);
                Assert.Contains("unconfirmed", row, StringComparison.OrdinalIgnoreCase);
            }

            Assert.Equal(2, unconfirmed);
        }

        /// <summary>
        /// No two rules share an id, so a finding names exactly one rule and the matrix key is unique.
        /// </summary>
        [Fact]
        public void Coverage_RuleIds_AreUnique()
        {
            ComplianceLinter linter = new ComplianceLinter(new ComplianceOptions());
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);

            for (int i = 0; i < linter.Rules.Count; i++)
            {
                Assert.True(ids.Add(linter.Rules[i].Id), "The rule id '" + linter.Rules[i].Id + "' appears twice.");
            }
        }

        /// <summary>Reads the package README, which the test project copies next to the test assembly.</summary>
        /// <returns>The README text.</returns>
        /// <exception cref="FileNotFoundException">The README is not next to the test assembly.</exception>
        private static string Readme()
        {
            string path = Path.Combine(AppContext.BaseDirectory, "README.md");
            if (!File.Exists(path))
            {
                throw new FileNotFoundException("The package README is not next to the test assembly.", path);
            }

            return File.ReadAllText(path);
        }

        /// <summary>Finds the matrix row of one rule, which starts with the rule id in backticks.</summary>
        /// <param name="readme">The README text. Not null.</param>
        /// <param name="ruleId">The rule id. Not null.</param>
        /// <returns>The row, or null when the matrix has no row for the rule.</returns>
        private static string? Row(string readme, string ruleId)
        {
            string[] lines = readme.Split('\n');
            string marker = "| `" + ruleId + "` |";
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].StartsWith(marker, StringComparison.Ordinal))
                {
                    return lines[i];
                }
            }

            return null;
        }

        /// <summary>
        /// Counts the matrix rows, which are the lines of the README Rules section that open with a rule id in backticks.
        /// The other tables of the README, such as the export columns, are outside that section.
        /// </summary>
        /// <param name="readme">The README text. Not null.</param>
        /// <returns>The number of rows.</returns>
        private static int RowCount(string readme)
        {
            string[] lines = readme.Split('\n');
            bool inRules = false;
            int count = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].StartsWith("## ", StringComparison.Ordinal))
                {
                    inRules = string.Equals(lines[i].TrimEnd(), "## Rules", StringComparison.Ordinal);
                    continue;
                }

                if (inRules && lines[i].StartsWith("| `", StringComparison.Ordinal) && lines[i].EndsWith("|", StringComparison.Ordinal))
                {
                    count++;
                }
            }

            return count;
        }
    }
}
