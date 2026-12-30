// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using AnointedAutomation.AdGrantsCompliance;
using Xunit;

namespace AnointedAutomation.AdGrantsCompliance.Tests
{
    /// <summary>
    /// Reads the rule coverage matrix of the package README and holds it to the code: every built-in rule appears once,
    /// and every test and fixture the matrix names exists. The matrix is the one place a reader sees where a rule comes
    /// from and how it is tested, so a test keeps it true.
    /// </summary>
    public class CoverageMatrixTests
    {

        /// <summary>The finding confidence column.</summary>
        private const int ConfidenceColumn = 3;

        /// <summary>The first test column: the pass test.</summary>
        private const int FirstTestColumn = 4;
        /// <summary>The first matrix column: the rule id.</summary>
        private const int RuleColumn = 0;

        /// <summary>The policy source URL column.</summary>
        private const int SourceColumn = 1;

        /// <summary>The date the policy source was verified.</summary>
        private const int VerifiedColumn = 2;

        /// <summary>
        /// Proves that every test method the matrix names exists in this assembly and that every fixture it names in
        /// parentheses is both a folder under <c>Fixtures/Accounts</c> and a value the named test's [InlineData] holds,
        /// so the matrix cannot point at a renamed test, a missing folder or a scenario no test runs.
        /// </summary>
        [Fact]
        public void EveryListedTestExists()
        {
            HashSet<string> names = TestMethodNames();
            Dictionary<string, HashSet<string>> scenarios = InlineDataScenarios();
            List<string[]> rows = Rows();

            for (int j = 0; j < rows.Count; j++)
            {
                Assert.True(rows[j].Length > FirstTestColumn + 2, "A coverage row is too short: " + rows[j].Length);
                for (int column = FirstTestColumn; column < rows[j].Length; column++)
                {
                    string method;
                    string scenario;
                    TestCell(rows[j][column], out method, out scenario);

                    Assert.True(
                        names.Contains(method),
                        "The coverage matrix names the test '" + method + "', which no test class has.");

                    if (scenario.Length == 0)
                    {
                        continue;
                    }

                    HashSet<string>? values;
                    bool inlined = scenarios.TryGetValue(method, out values) && values.Contains(scenario);
                    Assert.True(
                        inlined,
                        "The coverage matrix names the fixture '" + scenario + "' for '" + method
                        + "', which no [InlineData] of that test has.");
                    Assert.True(
                        Directory.Exists(FixtureFolder(scenario)),
                        "The coverage matrix names the fixture '" + scenario
                        + "', which is not a folder under Fixtures/Accounts.");
                }
            }
        }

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
        /// Proves that each matrix row's policy source URL, verified date and confidence are the values the rule itself
        /// carries, so the table cannot drift from the registry that produces findings. Every finding cites the source
        /// and date shown here, so a stale or copied row would tell a reader the wrong page or day.
        /// </summary>
        [Fact]
        public void EveryRuleSourceAndConfidenceMatchRegistry()
        {
            IReadOnlyList<AdGrantsRule> rules = Rules();
            List<string[]> rows = Rows();

            for (int i = 0; i < rules.Count; i++)
            {
                AdGrantsRule rule = rules[i];
                int found = -1;
                for (int j = 0; j < rows.Count; j++)
                {
                    if (string.Equals(rows[j][RuleColumn], rule.Id, StringComparison.Ordinal))
                    {
                        found = j;
                        break;
                    }
                }

                Assert.True(found >= 0, "The coverage matrix has no row for the rule '" + rule.Id + "'.");

                string[] row = rows[found];
                Assert.True(
                    row.Length > ConfidenceColumn,
                    "The coverage row for '" + rule.Id + "' is too short: " + row.Length + ".");
                Assert.Equal(rule.Source.Url, row[SourceColumn]);
                Assert.Equal(
                    rule.Source.verifiedOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    row[VerifiedColumn]);
                Assert.Equal(rule.confidence.ToString(), row[ConfidenceColumn]);
            }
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

        /// <summary>The folder of one fixture account in the test output.</summary>
        /// <param name="scenario">The fixture folder name.</param>
        /// <returns>The absolute path.</returns>
        private static string FixtureFolder(string scenario)
        {
            return Path.Combine(AppContext.BaseDirectory, "Fixtures", "Accounts", scenario);
        }

        /// <summary>
        /// Collects the string values of every [InlineData] of every test method, so a fixture the matrix names must be
        /// one the named test really runs.
        /// </summary>
        /// <returns>The values by method name.</returns>
        private static Dictionary<string, HashSet<string>> InlineDataScenarios()
        {
            Dictionary<string, HashSet<string>> scenarios = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            Type[] types = typeof(CoverageMatrixTests).Assembly.GetTypes();
            for (int i = 0; i < types.Length; i++)
            {
                BindingFlags methodFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
                MethodInfo[] methods = types[i].GetMethods(methodFlags);
                for (int j = 0; j < methods.Length; j++)
                {
                    object[] attributes = methods[j].GetCustomAttributes(typeof(InlineDataAttribute), false);
                    if (attributes.Length == 0)
                    {
                        continue;
                    }

                    scenarios[methods[j].Name] = ScenarioValues(methods[j], attributes);
                }
            }

            return scenarios;
        }

        /// <summary>Reads the matrix rows of the README.</summary>
        /// <returns>One cell array per data row, trimmed and without the pipe cells or the markdown ticks.</returns>
        private static List<string[]> Rows()
        {
            string readme = File.ReadAllText(PackageFiles.ReadmePath());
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

        private static HashSet<string> ScenarioValues(MethodInfo method, object[] attributes)
        {
            HashSet<string> values = new HashSet<string>(StringComparer.Ordinal);
            for (int k = 0; k < attributes.Length; k++)
            {
                InlineDataAttribute inline = (InlineDataAttribute)attributes[k];
                foreach (object[] row in inline.GetData(method))
                {
                    for (int m = 0; m < row.Length; m++)
                    {
                        string? text = row[m] as string;
                        if (text != null)
                        {
                            values.Add(text);
                        }
                    }
                }
            }

            return values;
        }

        /// <summary>Reads a test cell into the method name and the fixture folder it names in parentheses, if any.</summary>
        /// <param name="cell">The cell text.</param>
        /// <param name="method">The method name.</param>
        /// <param name="scenario">The fixture folder, or an empty string when the cell names none.</param>
        private static void TestCell(string cell, out string method, out string scenario)
        {
            int open = cell.IndexOf('(');
            if (open < 0)
            {
                method = cell.Trim();
                scenario = string.Empty;
                return;
            }

            int close = cell.IndexOf(')');
            Assert.True(close > open, "A coverage cell has no closing bracket: " + cell);
            method = cell.Substring(0, open).Trim();
            scenario = cell.Substring(open + 1, close - open - 1).Trim();
        }

        /// <summary>Collects the name of every method this test assembly declares.</summary>
        /// <returns>The method names.</returns>
        private static HashSet<string> TestMethodNames()
        {
            HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
            Type[] types = typeof(CoverageMatrixTests).Assembly.GetTypes();
            for (int i = 0; i < types.Length; i++)
            {
                BindingFlags methodFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
                MethodInfo[] methods = types[i].GetMethods(methodFlags);
                for (int j = 0; j < methods.Length; j++)
                {
                    names.Add(methods[j].Name);
                }
            }

            return names;
        }
    }
}
