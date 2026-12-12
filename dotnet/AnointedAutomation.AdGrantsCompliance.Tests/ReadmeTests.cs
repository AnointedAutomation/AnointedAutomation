// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using AnointedAutomation.AdGrantsCompliance;
using Xunit;

namespace AnointedAutomation.AdGrantsCompliance.Tests
{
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
            string readme = File.ReadAllText(PackageFiles.ReadmePath());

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
            string readme = File.ReadAllText(PackageFiles.ReadmePath());
            string section = Section(readme, "## Open questions in the policy text");

            for (int i = 0; i < UnconfirmedRules.Length; i++)
            {
                Assert.Contains(UnconfirmedRules[i], section, StringComparison.Ordinal);
            }
        }

        /// <summary>
        /// Proves that every Verified cell of the rules table and of the coverage matrix equals the date its rule's
        /// policy page was checked in <see cref="PolicySources.VerifiedOn"/>, so a re-verified page cannot leave a row
        /// quoting the old date.
        /// </summary>
        [Fact]
        public void VerifiedDatesMatchPolicySources()
        {
            string readme = File.ReadAllText(PackageFiles.ReadmePath());
            ComplianceOptions options = new ComplianceOptions
            {
                accountCreated = new DateOnly(2020, 1, 1),
                clock = new FixedClock(2026, 12, 10),
            };
            IReadOnlyList<AdGrantsRule> rules = new ComplianceLinter(options).Rules;

            CheckVerifiedDates(readme, "## Rules", rules, "rules table");
            CheckVerifiedDates(readme, "## Rule coverage", rules, "coverage matrix");
        }

        /// <summary>
        /// Checks that one README table lists every rule once and that each row's Verified cell holds that rule's
        /// source date.
        /// </summary>
        /// <param name="readme">The README text.</param>
        /// <param name="heading">The heading of the section that holds the table.</param>
        /// <param name="rules">The built-in rules.</param>
        /// <param name="name">What the table is called in a failure message.</param>
        private static void CheckVerifiedDates(
            string readme,
            string heading,
            IReadOnlyList<AdGrantsRule> rules,
            string name)
        {
            List<string[]> rows = Table(readme, heading);
            Assert.True(rows.Count > 0, "The README has no table under '" + heading + "'.");

            int ruleColumn = Column(rows[0], "Rule id");
            int verifiedColumn = Column(rows[0], "Verified");
            Assert.Equal(rules.Count + 1, rows.Count);

            for (int i = 0; i < rules.Count; i++)
            {
                AdGrantsRule rule = rules[i];
                string expected = rule.Source.verifiedOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                bool found = false;
                for (int j = 1; j < rows.Count; j++)
                {
                    if (!string.Equals(rows[j][ruleColumn], rule.Id, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    found = true;
                    Assert.Equal(expected, rows[j][verifiedColumn]);
                }

                Assert.True(found, "The README " + name + " has no row for the rule '" + rule.Id + "'.");
            }
        }

        /// <summary>Reads the one table of a level two section, with its header row and without the separator.</summary>
        /// <param name="readme">The README text.</param>
        /// <param name="heading">The heading line.</param>
        /// <returns>The header row, then one cell array per data row.</returns>
        private static List<string[]> Table(string readme, string heading)
        {
            string[] lines = readme.Split('\n');
            List<string[]> rows = new List<string[]>();
            bool inSection = false;
            int tableRows = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].TrimEnd('\r');
                if (line.StartsWith("## ", StringComparison.Ordinal))
                {
                    inSection = string.Equals(line, heading, StringComparison.Ordinal);
                    tableRows = 0;
                    continue;
                }

                if (!inSection || !line.StartsWith("|", StringComparison.Ordinal))
                {
                    continue;
                }

                tableRows++;
                if (tableRows == 2)
                {
                    // The second row names nothing: it is the markdown separator.
                    continue;
                }

                rows.Add(Cells(line));
            }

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
                cells.Add(parts[i].Trim().Trim('`').Trim());
            }

            return cells.ToArray();
        }

        /// <summary>Finds a column by its header text.</summary>
        /// <param name="header">The header row.</param>
        /// <param name="name">The header text.</param>
        /// <returns>The column index.</returns>
        private static int Column(string[] header, string name)
        {
            int found = -1;
            for (int i = 0; i < header.Length; i++)
            {
                if (string.Equals(header[i], name, StringComparison.Ordinal))
                {
                    found = i;
                }
            }

            Assert.True(found >= 0, "A README table has no column '" + name + "'.");
            return found;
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
    }
}
