// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using AnointedAutomation.AdGrantsCompliance;
using Xunit;

namespace AnointedAutomation.AdGrantsCompliance.Tests
{
    /// <summary>
    /// Reads the rule coverage matrix of the package README and holds it to the code: every built-in rule appears once,
    /// and every test the matrix names exists. The matrix is the one place a reader sees where a rule comes from and how
    /// it is tested, so a test keeps it true.
    /// </summary>
    public class CoverageMatrixTests
    {
        /// <summary>The first matrix column: the rule id.</summary>
        private const int RuleColumn = 0;

        /// <summary>The first test column: the pass test.</summary>
        private const int FirstTestColumn = 4;

        /// <summary>
        /// Proves that the matrix lists every built-in rule id exactly once and no id the linter does not run, so a new
        /// rule cannot ship without its row and a removed rule cannot leave a stale one.
        /// </summary>
        [Fact]
        public void EveryRuleIdListedOnce()
        {
            IReadOnlyList<AdGrantsRule> rules = Rules();
            List<string[]> rows = Rows();

            for (int i = 0; i < rules.Count; i++)
            {
                string id = rules[i].Id;
                int count = 0;
                for (int j = 0; j < rows.Count; j++)
                {
                    if (string.Equals(rows[j][RuleColumn], id, StringComparison.Ordinal))
                    {
                        count++;
                    }
                }

                Assert.Equal(1, count);
            }

            for (int j = 0; j < rows.Count; j++)
            {
                bool known = false;
                for (int i = 0; i < rules.Count; i++)
                {
                    if (string.Equals(rows[j][RuleColumn], rules[i].Id, StringComparison.Ordinal))
                    {
                        known = true;
                    }
                }

                Assert.True(known, "The coverage matrix names the rule '" + rows[j][RuleColumn] + "', which no rule has.");
            }
        }

        /// <summary>
        /// Proves that every test method the matrix names exists in this assembly, so the matrix cannot point at a test
        /// that was renamed or removed.
        /// </summary>
        [Fact]
        public void EveryListedTestExists()
        {
            HashSet<string> names = TestMethodNames();
            List<string[]> rows = Rows();

            for (int j = 0; j < rows.Count; j++)
            {
                Assert.True(rows[j].Length > FirstTestColumn + 2, "A coverage row is too short: " + rows[j].Length);
                for (int column = FirstTestColumn; column < rows[j].Length; column++)
                {
                    string method = TestMethodName(rows[j][column]);
                    Assert.True(
                        names.Contains(method),
                        "The coverage matrix names the test '" + method + "', which no test class has.");
                }
            }
        }

        /// <summary>Builds the linter the matrix describes.</summary>
        /// <returns>The rules, in run order.</returns>
        private static IReadOnlyList<AdGrantsRule> Rules()
        {
            ComplianceOptions options = new ComplianceOptions
            {
                accountCreated = new DateOnly(2020, 1, 1),
                clock = new FixedClock(2026, 12, 10),
            };

            return new ComplianceLinter(options).Rules;
        }

        /// <summary>Reads the matrix rows of the README.</summary>
        /// <returns>One cell array per data row, trimmed and without the pipe cells or the markdown ticks.</returns>
        private static List<string[]> Rows()
        {
            string readme = File.ReadAllText(ReadmePath());
            string[] lines = readme.Split('\n');
            List<string[]> rows = new List<string[]>();
            bool inSection = false;
            int dataRows = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].TrimEnd('\r');
                if (line.StartsWith("## ", StringComparison.Ordinal))
                {
                    inSection = string.Equals(line, "## Rule coverage", StringComparison.Ordinal);
                    continue;
                }

                if (!inSection || !line.StartsWith("|", StringComparison.Ordinal))
                {
                    continue;
                }

                // The first row names the columns and the second is the separator, so neither is a rule.
                dataRows++;
                if (dataRows <= 2)
                {
                    continue;
                }

                rows.Add(Cells(line));
            }

            Assert.NotEmpty(rows);
            return rows;
        }

        /// <summary>Splits one markdown table row into its cells.</summary>
        /// <param name="line">The row.</param>
        /// <returns>The trimmed cell text, with the surrounding code ticks removed.</returns>
        private static string[] Cells(string line)
        {
            string[] parts = line.Split('|');
            List<string> cells = new List<string>();
            for (int i = 1; i < parts.Length - 1; i++)
            {
                string cell = parts[i].Trim().Trim('`').Trim();
                cells.Add(cell);
            }

            return cells.ToArray();
        }

        /// <summary>Reads the method name from a test cell, which may name the fixture in parentheses.</summary>
        /// <param name="cell">The cell text.</param>
        /// <returns>The method name.</returns>
        private static string TestMethodName(string cell)
        {
            int bracket = cell.IndexOf('(');
            if (bracket < 0)
            {
                return cell.Trim();
            }

            return cell.Substring(0, bracket).Trim();
        }

        /// <summary>Collects the name of every method this test assembly declares.</summary>
        /// <returns>The method names.</returns>
        private static HashSet<string> TestMethodNames()
        {
            HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
            Type[] types = typeof(CoverageMatrixTests).Assembly.GetTypes();
            for (int i = 0; i < types.Length; i++)
            {
                MethodInfo[] methods = types[i].GetMethods(
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static
                    | BindingFlags.DeclaredOnly);
                for (int j = 0; j < methods.Length; j++)
                {
                    names.Add(methods[j].Name);
                }
            }

            return names;
        }

        /// <summary>The package README in the source tree, which the test run reads from the output folder.</summary>
        /// <returns>The absolute path.</returns>
        private static string ReadmePath()
        {
            string path = Path.GetFullPath(Path.Combine(
                AppContext.BaseDirectory,
                "..",
                "..",
                "..",
                "..",
                "AnointedAutomation.AdGrantsCompliance",
                "README.md"));
            Assert.True(File.Exists(path), "The package README was not found at " + path + ".");
            return path;
        }
    }

    /// <summary>
    /// Holds the package README to the policy pages it must cite and to the two rules the policy wording does not
    /// confirm, so a reader always finds the citations and the caveat.
    /// </summary>
    public class ReadmeTests
    {
        /// <summary>The two rule ids whose policy wording is not confirmed.</summary>
        private static readonly string[] UnconfirmedRules = new string[] { "quality-score", "structure.ads-per-ad-group" };

        /// <summary>
        /// Proves that the README cites all three policy pages with their URLs, so every rule source is one click away.
        /// </summary>
        [Fact]
        public void CitesThreePolicyUrls()
        {
            string readme = File.ReadAllText(ReadmePath());

            Assert.Equal(3, PolicySources.All.Count);
            for (int i = 0; i < PolicySources.All.Count; i++)
            {
                Assert.Contains(PolicySources.All[i].Url, readme, StringComparison.Ordinal);
            }
        }

        /// <summary>
        /// Proves that the README states the two unconfirmed rules in its open questions section, so a reader is never
        /// told the policy text says more than it does.
        /// </summary>
        [Fact]
        public void StatesUnconfirmedRules()
        {
            string readme = File.ReadAllText(ReadmePath());
            string section = Section(readme, "## Open questions in the policy text");

            for (int i = 0; i < UnconfirmedRules.Length; i++)
            {
                Assert.Contains(UnconfirmedRules[i], section, StringComparison.Ordinal);
            }
        }

        /// <summary>Reads one level two section of the README.</summary>
        /// <param name="readme">The README text.</param>
        /// <param name="heading">The heading line.</param>
        /// <returns>The section text, from the heading to the next heading of the same level.</returns>
        private static string Section(string readme, string heading)
        {
            int start = readme.IndexOf(heading, StringComparison.Ordinal);
            Assert.True(start >= 0, "The README has no section '" + heading + "'.");
            int next = readme.IndexOf("\n## ", start + heading.Length, StringComparison.Ordinal);
            if (next < 0)
            {
                return readme.Substring(start);
            }

            return readme.Substring(start, next - start);
        }

        /// <summary>The package README in the source tree, which the test run reads from the output folder.</summary>
        /// <returns>The absolute path.</returns>
        private static string ReadmePath()
        {
            string path = Path.GetFullPath(Path.Combine(
                AppContext.BaseDirectory,
                "..",
                "..",
                "..",
                "..",
                "AnointedAutomation.AdGrantsCompliance",
                "README.md"));
            Assert.True(File.Exists(path), "The package README was not found at " + path + ".");
            return path;
        }
    }
}
