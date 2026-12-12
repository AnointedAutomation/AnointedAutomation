// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using AnointedAutomation.A11yAudit;
using Xunit;

namespace AnointedAutomation.A11yAudit.Tests
{
    /// <summary>
    /// Covers #853: the WCAG 2.2 coverage table. The table is code, so a test keeps it in step with the registry, with the
    /// 55 level A and AA criteria and with the table both package READMEs carry.
    /// </summary>
    public class WcagCoverageTests
    {
        /// <summary>The list of every WCAG 2.2 level A and AA criterion, in quick-reference order, without 4.1.1.</summary>
        private static readonly string[] ExpectedCriteria = new string[]
        {
            "1.1.1", "1.2.1", "1.2.2", "1.2.3", "1.2.4", "1.2.5", "1.3.1", "1.3.2", "1.3.3", "1.3.4", "1.3.5",
            "1.4.1", "1.4.2", "1.4.3", "1.4.4", "1.4.5", "1.4.10", "1.4.11", "1.4.12", "1.4.13",
            "2.1.1", "2.1.2", "2.1.4", "2.2.1", "2.2.2", "2.3.1", "2.4.1", "2.4.2", "2.4.3", "2.4.4",
            "2.4.5", "2.4.6", "2.4.7", "2.4.11", "2.5.1", "2.5.2", "2.5.3", "2.5.4", "2.5.7", "2.5.8",
            "3.1.1", "3.1.2", "3.2.1", "3.2.2", "3.2.3", "3.2.4", "3.2.6", "3.3.1", "3.3.2", "3.3.3", "3.3.4",
            "3.3.7", "3.3.8", "4.1.2", "4.1.3"
        };

        /// <summary>
        /// Proves every registered rule appears in a coverage row, so a rule that tests a criterion is never missing from
        /// the table a reader uses to judge the kit.
        /// </summary>
        [Fact]
        public void EveryRegisteredRuleId_AppearsInARow()
        {
            IReadOnlyList<A11yRule> rules = RuleRegistry.AllRules();
            HashSet<string> listed = new HashSet<string>(StringComparer.Ordinal);
            IReadOnlyList<WcagCoverageRow> rows = WcagCoverage.Rows;
            for (int i = 0; i < rows.Count; i++)
            {
                for (int r = 0; r < rows[i].RuleIds.Count; r++)
                {
                    listed.Add(rows[i].RuleIds[r]);
                }
            }

            for (int i = 0; i < rules.Count; i++)
            {
                Assert.True(
                    listed.Contains(rules[i].Id),
                    "The rule '" + rules[i].Id + "' appears in no coverage row.");
            }
        }

        /// <summary>
        /// Proves every rule id of the table is registered and really tests the criterion of its row, so the table cannot
        /// claim a rule the kit does not have.
        /// </summary>
        [Fact]
        public void EveryRowRuleId_IsRegistered()
        {
            IReadOnlyList<WcagCoverageRow> rows = WcagCoverage.Rows;
            for (int i = 0; i < rows.Count; i++)
            {
                WcagCoverageRow row = rows[i];
                for (int r = 0; r < row.RuleIds.Count; r++)
                {
                    A11yRule rule = RuleRegistry.Find(row.RuleIds[r]);

                    bool testsCriterion = false;
                    for (int c = 0; c < rule.Criteria.Count; c++)
                    {
                        if (string.Equals(rule.Criteria[c], row.Criterion, StringComparison.Ordinal))
                        {
                            testsCriterion = true;
                        }
                    }

                    Assert.True(
                        testsCriterion,
                        "The rule '" + rule.Id + "' is listed for '" + row.Criterion + "' but does not test it.");
                }
            }
        }

        /// <summary>
        /// Proves the table holds all 55 WCAG 2.2 level A and AA criteria, once each, in order, without 4.1.1.
        /// </summary>
        [Fact]
        public void Rows_Are55UniqueAOrAACriteria()
        {
            IReadOnlyList<WcagCoverageRow> rows = WcagCoverage.Rows;

            Assert.Equal(55, ExpectedCriteria.Length);
            Assert.Equal(ExpectedCriteria.Length, rows.Count);

            int levelA = 0;
            for (int i = 0; i < rows.Count; i++)
            {
                Assert.Equal(ExpectedCriteria[i], rows[i].Criterion);
                Assert.True(rows[i].level == A11yLevel.A || rows[i].level == A11yLevel.AA);
                if (rows[i].level == A11yLevel.A)
                {
                    levelA++;
                }
            }

            Assert.Equal(31, levelA);
        }

        /// <summary>
        /// Proves the table of the package README is the rendering of the code table, so the README a reader sees cannot
        /// drift from the rows the tests check.
        /// </summary>
        [Fact]
        public void ReadmeSection_EqualsToMarkdown()
        {
            string path = Path.Combine(RepositoryRoot(), "dotnet", "AnointedAutomation.A11yAudit", "README.md");
            string text = File.ReadAllText(path, Encoding.UTF8).Replace("\r\n", "\n", StringComparison.Ordinal);
            string block = Between(text, "<!-- coverage:start -->", "<!-- coverage:end -->", path);

            Assert.Equal(WcagCoverage.ToMarkdown(), block);
        }

        /// <summary>
        /// Proves the shared coverage file both stacks read carries the same rows as the code table, including the reason.
        /// </summary>
        [Fact]
        public void CoverageFile_EqualsRows()
        {
            string path = Path.Combine(RepositoryRoot(), "fixtures", "a11y-audit", "coverage.json");
            string text = File.ReadAllText(path, Encoding.UTF8).Replace("\r\n", "\n", StringComparison.Ordinal);
            string rendered = Render(WcagCoverage.Rows);

            Assert.Equal(rendered, text);
        }

        /// <summary>Renders the coverage rows as the shared JSON file.</summary>
        /// <param name="rows">The rows.</param>
        /// <returns>The JSON text, indented and ending with one newline.</returns>
        internal static string Render(IReadOnlyList<WcagCoverageRow> rows)
        {
            StringBuilder json = new StringBuilder();
            json.Append("[\n");
            for (int i = 0; i < rows.Count; i++)
            {
                WcagCoverageRow row = rows[i];
                json.Append("  {\n");
                json.Append("    \"criterion\": \"").Append(row.Criterion).Append("\",\n");
                json.Append("    \"title\": \"").Append(row.Title).Append("\",\n");
                json.Append("    \"level\": \"").Append(row.LevelText()).Append("\",\n");
                json.Append("    \"status\": \"").Append(row.StatusText()).Append("\",\n");
                json.Append("    \"rules\": [");
                for (int r = 0; r < row.RuleIds.Count; r++)
                {
                    json.Append(r == 0 ? "\n" : ",\n");
                    json.Append("      \"").Append(row.RuleIds[r]).Append('"');
                }
                json.Append(row.RuleIds.Count == 0 ? "],\n" : "\n    ],\n");
                json.Append("    \"reason\": \"").Append(Escape(row.Reason)).Append("\"\n");
                json.Append(i == rows.Count - 1 ? "  }\n" : "  },\n");
            }
            json.Append("]\n");
            return json.ToString();
        }

        /// <summary>Escapes a string for the JSON file.</summary>
        /// <param name="value">The value.</param>
        /// <returns>The value with its quotes and backslashes escaped.</returns>
        private static string Escape(string value)
        {
            return value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal);
        }

        /// <summary>Reads the block between two markers of a README.</summary>
        /// <param name="text">The README text, with newlines normalized.</param>
        /// <param name="startMarker">The marker before the block.</param>
        /// <param name="endMarker">The marker after the block.</param>
        /// <param name="path">The README path, for the failure message.</param>
        /// <returns>The block, trimmed.</returns>
        /// <exception cref="InvalidOperationException">A marker is missing.</exception>
        private static string Between(string text, string startMarker, string endMarker, string path)
        {
            int start = text.IndexOf(startMarker, StringComparison.Ordinal);
            if (start < 0)
            {
                throw new InvalidOperationException("The README '" + path + "' has no " + startMarker + " marker.");
            }

            int end = text.IndexOf(endMarker, start, StringComparison.Ordinal);
            if (end < 0)
            {
                throw new InvalidOperationException("The README '" + path + "' has no " + endMarker + " marker.");
            }

            return text.Substring(start + startMarker.Length, end - start - startMarker.Length).Trim();
        }

        /// <summary>Finds the repository root from the path of this source file.</summary>
        /// <param name="sourceFile">The path the compiler recorded for this file.</param>
        /// <returns>The repository root.</returns>
        /// <exception cref="InvalidOperationException">The source path has no directory.</exception>
        private static string RepositoryRoot([CallerFilePath] string sourceFile = "")
        {
            string? directory = Path.GetDirectoryName(sourceFile);
            if (directory == null)
            {
                throw new InvalidOperationException("The test source file has no directory, so the repository root cannot be found.");
            }

            return Path.GetFullPath(Path.Combine(directory, "..", ".."));
        }
    }
}
