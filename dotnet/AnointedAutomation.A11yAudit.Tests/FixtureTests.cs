// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AnointedAutomation.A11yAudit;
using Xunit;

namespace AnointedAutomation.A11yAudit.Tests
{
    /// <summary>
    /// Covers #858: the shared fixtures at the repository root, the golden page results both stacks compare against, the
    /// determinism of the engine when the page order changes, and the WCAG 2.2 coverage table of the READMEs. The
    /// fixtures are copied next to the test assembly, so a test reads the same bytes the Node tests read.
    /// </summary>
    public class FixtureTests
    {

        /// <summary>The marker after the coverage table in a package README.</summary>
        private const string CoverageEnd = "<!-- coverage:end -->";

        /// <summary>The marker before the coverage table in a package README.</summary>
        private const string CoverageStart = "<!-- coverage:start -->";

        /// <summary>The golden page result of the fail page of one rule.</summary>
        private const string FailExpectedFile = "fail.expected.json";

        /// <summary>The fail page of one rule.</summary>
        private const string FailFile = "fail.html";
        /// <summary>The base URL every fixture page sits under; the page name is the path.</summary>
        private const string PageBaseUrl = "https://example.org/";

        /// <summary>The most pages a whole-page fixture set may have, as the issue fixed it.</summary>
        private const int PageCount = 10;

        /// <summary>The pass page of one rule.</summary>
        private const string PassFile = "pass.html";

        /// <summary>
        /// The first page of the small site a site rule is evaluated on. It offers a help link, so the site rule has a
        /// site to compare the fixture page with.
        /// </summary>
        private const string SiteMatePage = "<!DOCTYPE html>\n<html lang=\"en\">\n<head>\n<meta charset=\"utf-8\">\n<title>Home</title>\n</head>\n<body>\n<main>\n<h1>Home</h1>\n<a href=\"/help\">Help</a>\n</main>\n</body>\n</html>\n";

        /// <summary>
        /// Proves the coverage table lists every WCAG 2.2 A and AA success criterion, in order and with no duplicate:
        /// the list below is the W3C quick reference with 4.1.1 left out because WCAG 2.2 removed it.
        /// </summary>
        [Fact]
        public void Coverage_ListsEveryWcag22AandAACriterion()
        {
            IReadOnlyList<WcagCoverageRow> table = WcagCoverage.Rows;
            string[] expected = new string[table.Count];
            for (int i = 0; i < table.Count; i++)
            {
                expected[i] = table[i].Criterion;
            }

            IReadOnlyList<CoverageRow> rows = ReadCoverage();
            string[] actual = new string[rows.Count];
            for (int i = 0; i < rows.Count; i++)
            {
                actual[i] = rows[i].Criterion;
            }

            Assert.Equal(55, expected.Length);
            Assert.Equal(expected, actual);
        }

        /// <summary>
        /// Proves both package READMEs carry the coverage table the JSON describes, block for block, so the table a reader
        /// sees is the table the tests check and not a hand copy that drifted.
        /// </summary>
        [Fact]
        public void Coverage_ReadmeTableMatchesJson()
        {
            string rendered = RenderCoverage(ReadCoverage());
            string root = RepositoryRoot();

            string[] readmes = new string[]
            {
                Path.Combine(root, "dotnet", "AnointedAutomation.A11yAudit", "README.md"),
                Path.Combine(root, "js", "anointed-a11y-audit", "README.md")
            };

            Assert.Equal(2, readmes.Length);
            for (int i = 0; i < readmes.Length; i++)
            {
                Assert.Equal(rendered, ReadReadmeTable(readmes[i]));
            }
        }

        /// <summary>
        /// Proves the coverage table agrees with the registry: every listed rule id exists, every row has a valid status
        /// and level, a manual row names no rule, a checked or partly row names one, and every criterion of a registered
        /// rule appears, so the README cannot claim a rule the kit does not have.
        /// </summary>
        [Fact]
        public void Coverage_RegistryAndTableAgree()
        {
            IReadOnlyList<CoverageRow> rows = ReadCoverage();
            IReadOnlyList<A11yRule> rules = RuleRegistry.AllRules();

            Dictionary<string, A11yRule> byId = BuildRuleIndex(rules);

            HashSet<string> criteria = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < rows.Count; i++)
            {
                ValidateCoverageRow(rows[i], byId, criteria);
            }

            ValidateRegisteredRuleCriteria(rules, criteria);
        }

        /// <summary>
        /// Proves the registry and the fixture folders name the same rules, and that every rule folder has its pass page,
        /// fail page and golden result, so a rule cannot land without the pages that prove it.
        /// </summary>
        [Fact]
        public void EveryRegisteredRule_HasPassAndFailFixtures()
        {
            IReadOnlyList<A11yRule> rules = RuleRegistry.AllRules();
            string[] ids = new string[rules.Count];
            for (int i = 0; i < rules.Count; i++)
            {
                ids[i] = rules[i].Id;
            }
            Array.Sort(ids, StringComparer.Ordinal);

            string[] folders = Directory.GetDirectories(Path.Combine(FixtureRoot(), "rules"));
            string[] names = new string[folders.Length];
            for (int i = 0; i < folders.Length; i++)
            {
                names[i] = Path.GetFileName(folders[i]);
            }
            Array.Sort(names, StringComparer.Ordinal);

            Assert.Equal(ids, names);
            for (int i = 0; i < names.Length; i++)
            {
                string folder = Path.Combine(FixtureRoot(), "rules", names[i]);
                Assert.True(File.Exists(Path.Combine(folder, PassFile)), "The rule '" + names[i] + "' has no pass page.");
                Assert.True(File.Exists(Path.Combine(folder, FailFile)), "The rule '" + names[i] + "' has no fail page.");
                Assert.True(File.Exists(Path.Combine(folder, FailExpectedFile)), "The rule '" + names[i] + "' has no golden result.");
            }
        }

        /// <summary>Lists the whole-page fixture names, so one test case runs per page.</summary>
        /// <returns>One object array per page name.</returns>
        public static IEnumerable<object[]> PageNames()
        {
            string[] names = PageNameArray();
            List<object[]> rows = new List<object[]>(names.Length);
            for (int i = 0; i < names.Length; i++)
            {
                rows.Add(new object[] { names[i] });
            }

            return rows;
        }

        /// <summary>
        /// Proves each of the ten whole pages produces exactly its golden page result, so a change to a rule, the parser or
        /// the JSON shape shows up as a named fixture difference instead of a silent report change.
        /// </summary>
        /// <param name="name">The fixture page name, which is also its URL path.</param>
        [Theory]
        [MemberData(nameof(PageNames))]
        public void Page_MatchesGolden(string name)
        {
            string actual = PageJson(name);
            string expected = File.ReadAllText(
                    Path.Combine(FixtureRoot(), "pages", name + ".expected.json"), Encoding.UTF8)
                .Replace("\r\n", "\n", StringComparison.Ordinal);
            Assert.Equal(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(actual));
        }

        /// <summary>
        /// Proves a rule's fail page produces exactly the golden page result, so the fail half of every rule fixture and its
        /// review against WCAG stay in step with the engine.
        /// </summary>
        [Fact]
        public void RuleFail_MatchesExpected()
        {
            IReadOnlyList<A11yRule> rules = RuleRegistry.AllRules();
            Assert.Equal(rules.Count, Directory.GetDirectories(Path.Combine(FixtureRoot(), "rules")).Length);

            for (int i = 0; i < rules.Count; i++)
            {
                string folder = Path.Combine(FixtureRoot(), "rules", rules[i].Id);
                string url = PageBaseUrl + "rules/" + rules[i].Id + "/fail";
                string html = File.ReadAllText(Path.Combine(folder, FailFile), Encoding.UTF8);
                IReadOnlyList<A11yFinding> findings = Findings(rules[i].Id, html, url);

                string expectedText = File.ReadAllText(Path.Combine(folder, FailExpectedFile), Encoding.UTF8)
                    .Replace("\r\n", "\n", StringComparison.Ordinal);
                byte[] actual = Encoding.UTF8.GetBytes(SerializePage(url, html, findings));
                Assert.Equal(Encoding.UTF8.GetBytes(expectedText), actual);
            }
        }

        /// <summary>
        /// Proves a rule's pass page produces no finding for that rule: the test runs the engine on the pass page of
        /// every registered rule and asserts that the rule itself raises nothing there, so the pass half of every rule
        /// fixture is real.
        /// </summary>
        [Fact]
        public void RulePass_ProducesNoFindingForThatRule()
        {
            IReadOnlyList<A11yRule> rules = RuleRegistry.AllRules();
            Assert.Equal(rules.Count, Directory.GetDirectories(Path.Combine(FixtureRoot(), "rules")).Length);

            for (int i = 0; i < rules.Count; i++)
            {
                string url = PageBaseUrl + "rules/" + rules[i].Id + "/pass";
                string html = File.ReadAllText(
                    Path.Combine(FixtureRoot(), "rules", rules[i].Id, PassFile), Encoding.UTF8);
                IReadOnlyList<A11yFinding> findings = Findings(rules[i].Id, html, url);

                for (int f = 0; f < findings.Count; f++)
                {
                    Assert.False(
                        string.Equals(findings[f].RuleId, rules[i].Id, StringComparison.Ordinal),
                        "The rule '" + rules[i].Id + "' failed its own pass page: " + findings[f].Message);
                }
            }
        }

        /// <summary>
        /// Proves the engine gives the same bytes when the pages arrive in a different order: in crawl order, reversed and
        /// shuffled with the seed 20261210. The output is the pages sorted by URL, so the test checks that a finding does
        /// not depend on what ran before it.
        /// </summary>
        [Fact]
        public void ShuffledInput_ByteIdenticalOutput()
        {
            string[] names = PageNameArray();
            Assert.Equal(PageCount, names.Length);

            byte[] inOrder = Output(names);
            byte[] reversed = Output(Reverse(names));
            byte[] shuffled = Output(Shuffled(names, 20261210));

            Assert.Equal(inOrder, reversed);
            Assert.Equal(inOrder, shuffled);
        }

        /// <summary>Builds a lookup of registered rules by id.</summary>
        /// <param name="rules">The registered rules.</param>
        /// <returns>The rules keyed by id.</returns>
        private static Dictionary<string, A11yRule> BuildRuleIndex(IReadOnlyList<A11yRule> rules)
        {
            Dictionary<string, A11yRule> byId = new Dictionary<string, A11yRule>(StringComparer.Ordinal);
            for (int i = 0; i < rules.Count; i++)
            {
                byId.Add(rules[i].Id, rules[i]);
            }

            return byId;
        }

        /// <summary>Orders two page results by their URL, ordinal.</summary>
        /// <param name="left">The first result.</param>
        /// <param name="right">The second result.</param>
        /// <returns>A negative number, zero or a positive number.</returns>
        private static int CompareByUrl(KeyValuePair<string, string> left, KeyValuePair<string, string> right)
        {
            return string.CompareOrdinal(left.Key, right.Key);
        }

        /// <summary>
        /// Runs the fixture of one rule: a page rule on its own page, a site rule on the page plus the small site that
        /// offers a help link. The caller filters or compares the findings.
        /// </summary>
        /// <param name="ruleId">The rule the fixture belongs to.</param>
        /// <param name="html">The fixture page.</param>
        /// <param name="url">The page URL.</param>
        /// <returns>The findings the fixture produces.</returns>
        private static IReadOnlyList<A11yFinding> Findings(string ruleId, string html, string url)
        {
            if (!IsSiteRule(ruleId))
            {
                return A11yEngine.EvaluatePage(html, new PageContext(url, false));
            }

            List<(PageContext Context, string Html)> pages = new List<(PageContext Context, string Html)>
            {
                (new PageContext(PageBaseUrl + "site-mate", false), SiteMatePage),
                (new PageContext(url, false), html)
            };
            return A11yEngine.EvaluateSite(pages.AsReadOnly());
        }

        /// <summary>Finds the fixture folder in the test output, however the build lays it out.</summary>
        /// <returns>The folder that holds the pages and the coverage file.</returns>
        /// <exception cref="InvalidOperationException">The build did not copy the fixtures.</exception>
        private static string FixtureRoot()
        {
            string direct = Path.Combine(AppContext.BaseDirectory, "fixtures");
            if (Directory.Exists(Path.Combine(direct, "pages")))
            {
                return direct;
            }

            string nested = Path.Combine(direct, "a11y-audit");
            if (Directory.Exists(Path.Combine(nested, "pages")))
            {
                return nested;
            }

            throw new InvalidOperationException("The fixtures were not copied to the test output folder: " + direct);
        }

        /// <summary>Tells whether a level is a valid conformance level.</summary>
        /// <param name="level">The level to check.</param>
        /// <returns>True when the level is A or AA.</returns>
        private static bool IsLevelAOrAA(string level)
        {
            return string.Equals(level, "A", StringComparison.Ordinal)
                || string.Equals(level, "AA", StringComparison.Ordinal);
        }

        /// <summary>Tells whether a rule id belongs to the site rules, which need more than one page.</summary>
        /// <param name="ruleId">The rule id.</param>
        /// <returns>True for a site rule.</returns>
        private static bool IsSiteRule(string ruleId)
        {
            IReadOnlyList<ISiteRule> rules = RuleRegistry.SiteRules;
            for (int i = 0; i < rules.Count; i++)
            {
                if (string.Equals(rules[i].Rule.Id, ruleId, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Evaluates the pages in the given order and joins their page results, sorted by URL.</summary>
        /// <param name="names">The page names in the order to evaluate them.</param>
        /// <returns>The UTF-8 bytes of the joined page results.</returns>
        private static byte[] Output(string[] names)
        {
            List<KeyValuePair<string, string>> results = new List<KeyValuePair<string, string>>(names.Length);
            for (int i = 0; i < names.Length; i++)
            {
                results.Add(new KeyValuePair<string, string>(PageBaseUrl + names[i], PageJson(names[i])));
            }
            results.Sort(CompareByUrl);

            StringBuilder text = new StringBuilder();
            for (int i = 0; i < results.Count; i++)
            {
                text.Append(results[i].Value);
            }

            return Encoding.UTF8.GetBytes(text.ToString());
        }

        /// <summary>Evaluates one whole page and writes its page result.</summary>
        /// <param name="name">The page name, which is also its URL path.</param>
        /// <returns>The page result as JSON.</returns>
        private static string PageJson(string name)
        {
            string url = PageBaseUrl + name;
            string html = File.ReadAllText(Path.Combine(FixtureRoot(), "pages", name + ".html"), Encoding.UTF8);
            IReadOnlyList<A11yFinding> findings = A11yEngine.EvaluatePage(html, new PageContext(url, false));
            return SerializePage(url, html, findings);
        }

        /// <summary>Lists the whole-page fixture names in ordinal order.</summary>
        /// <returns>The page names.</returns>
        private static string[] PageNameArray()
        {
            string[] files = Directory.GetFiles(Path.Combine(FixtureRoot(), "pages"), "*.html");
            string[] names = new string[files.Length];
            for (int i = 0; i < files.Length; i++)
            {
                string? name = Path.GetFileNameWithoutExtension(files[i]);
                if (name == null)
                {
                    throw new InvalidOperationException("The fixture file '" + files[i] + "' has no name.");
                }
                names[i] = name;
            }

            Array.Sort(names, StringComparer.Ordinal);
            return names;
        }

        /// <summary>Reads the coverage rows from the shared JSON file.</summary>
        /// <returns>The rows in file order.</returns>
        /// <exception cref="InvalidOperationException">The file is not the expected array of rows.</exception>
        private static IReadOnlyList<CoverageRow> ReadCoverage()
        {
            string path = Path.Combine(FixtureRoot(), "coverage.json");
            using (JsonDocument document = JsonDocument.Parse(File.ReadAllText(path, Encoding.UTF8)))
            {
                JsonElement root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Array)
                {
                    throw new InvalidOperationException("coverage.json is not an array: " + path);
                }

                List<CoverageRow> rows = new List<CoverageRow>(root.GetArrayLength());
                foreach (JsonElement element in root.EnumerateArray())
                {
                    if (element.ValueKind != JsonValueKind.Object)
                    {
                        throw new InvalidOperationException("A coverage row is not an object: " + path);
                    }

                    rows.Add(new CoverageRow(
                        RequiredString(element, "criterion"),
                        RequiredString(element, "title"),
                        RequiredString(element, "level"),
                        RequiredString(element, "status"),
                        RequiredRules(element),
                        RequiredString(element, "reason")));
                }

                return rows.AsReadOnly();
            }
        }

        /// <summary>Reads the coverage table of one README, between its markers.</summary>
        /// <param name="path">The README path.</param>
        /// <returns>The table, without the blank lines around it.</returns>
        /// <exception cref="InvalidOperationException">A marker is missing.</exception>
        private static string ReadReadmeTable(string path)
        {
            string text = File.ReadAllText(path, Encoding.UTF8).Replace("\r\n", "\n", StringComparison.Ordinal);
            int start = text.IndexOf(CoverageStart, StringComparison.Ordinal);
            if (start < 0)
            {
                throw new InvalidOperationException("The README '" + path + "' has no " + CoverageStart + " marker.");
            }

            int end = text.IndexOf(CoverageEnd, start, StringComparison.Ordinal);
            if (end < 0)
            {
                throw new InvalidOperationException("The README '" + path + "' has no " + CoverageEnd + " marker.");
            }

            string block = text.Substring(start + CoverageStart.Length, end - start - CoverageStart.Length);
            return block.Replace("\r\n", "\n", StringComparison.Ordinal).Trim();
        }

        /// <summary>Writes the coverage table both READMEs carry.</summary>
        /// <param name="rows">The coverage rows.</param>
        /// <returns>The Markdown table, without a final newline.</returns>
        private static string RenderCoverage(IReadOnlyList<CoverageRow> rows)
        {
            StringBuilder table = new StringBuilder();
            table.Append("| Criterion | Level | Status | Rules | Reason |\n");
            table.Append("| --- | --- | --- | --- | --- |\n");
            for (int i = 0; i < rows.Count; i++)
            {
                table.Append("| ").Append(rows[i].Criterion)
                    .Append(" | ").Append(rows[i].Level)
                    .Append(" | ").Append(rows[i].Status)
                    .Append(" | ").Append(string.Join(", ", rows[i].Rules))
                    .Append(" | ").Append(rows[i].Reason)
                    .Append(" |\n");
            }

            return table.ToString().TrimEnd('\n');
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

        /// <summary>Reads the rule ids of a coverage row.</summary>
        /// <param name="element">The row.</param>
        /// <returns>The rule ids, empty for a manual row.</returns>
        /// <exception cref="InvalidOperationException">The property is missing, not an array, or holds a non-string.</exception>
        private static IReadOnlyList<string> RequiredRules(JsonElement element)
        {
            JsonElement value;
            if (!element.TryGetProperty("rules", out value) || value.ValueKind != JsonValueKind.Array)
            {
                throw new InvalidOperationException("A coverage row has no 'rules' array.");
            }

            List<string> rules = new List<string>(value.GetArrayLength());
            foreach (JsonElement rule in value.EnumerateArray())
            {
                string? id = rule.GetString();
                if (id == null)
                {
                    throw new InvalidOperationException("A coverage row has a null rule id.");
                }
                rules.Add(id);
            }

            return rules.AsReadOnly();
        }

        /// <summary>Reads one required string value of a coverage row.</summary>
        /// <param name="element">The row.</param>
        /// <param name="property">The property name.</param>
        /// <returns>The value.</returns>
        /// <exception cref="InvalidOperationException">The property is missing or not a string.</exception>
        private static string RequiredString(JsonElement element, string property)
        {
            JsonElement value;
            if (!element.TryGetProperty(property, out value))
            {
                throw new InvalidOperationException("A coverage row has no '" + property + "'.");
            }

            string? text = value.GetString();
            if (text == null)
            {
                throw new InvalidOperationException("A coverage row has a null '" + property + "'.");
            }

            return text;
        }

        /// <summary>Tells whether a registered rule tests a criterion.</summary>
        /// <param name="rule">The registered rule.</param>
        /// <param name="criterion">The criterion to check.</param>
        /// <returns>True when the rule lists the criterion.</returns>
        private static bool RuleTestsCriterion(A11yRule rule, string criterion)
        {
            for (int c = 0; c < rule.Criteria.Count; c++)
            {
                if (string.Equals(rule.Criteria[c], criterion, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Reverses the page names.</summary>
        /// <param name="values">The page names.</param>
        /// <returns>A new array in the opposite order.</returns>
        private static string[] Reverse(string[] values)
        {
            string[] reversed = new string[values.Length];
            for (int i = 0; i < values.Length; i++)
            {
                reversed[i] = values[values.Length - 1 - i];
            }

            return reversed;
        }

        /// <summary>
        /// Writes the shared page result: the URL and its findings, each finding with its keys in a fixed order. Both
        /// stacks write this shape, so a golden file checks them both.
        /// </summary>
        /// <param name="url">The page URL.</param>
        /// <param name="findings">The page findings.</param>
        /// <returns>The JSON, with a final newline.</returns>
        private static string SerializePage(string url, string html, IReadOnlyList<A11yFinding> findings)
        {
            JsonWriterOptions options = new JsonWriterOptions
            {
                Indented = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            };

            using (MemoryStream stream = new MemoryStream())
            {
                using (Utf8JsonWriter writer = new Utf8JsonWriter(stream, options))
                {
                    writer.WriteStartObject();
                    writer.WriteString("url", url);
                    writer.WriteNull("finalUrl");
                    writer.WriteNull("statusCode");
                    writer.WriteNull("contentType");
                    writer.WriteNumber("bytesRead", Encoding.UTF8.GetByteCount(html));
                    writer.WriteBoolean("truncated", false);
                    writer.WriteNull("failure");
                    writer.WriteStartArray("findings");
                    for (int i = 0; i < findings.Count; i++)
                    {
                        A11yFinding finding = findings[i];
                        writer.WriteStartObject();
                        writer.WriteString("ruleId", finding.RuleId);
                        writer.WriteString("status", finding.status == A11yStatus.NeedsReview ? "needsReview" : "failed");
                        writer.WriteString("impact", finding.impact.ToString().ToLowerInvariant());
                        writer.WriteString("pageUrl", finding.PageUrl);
                        writer.WriteString("path", finding.Path);
                        writer.WriteString("snippet", finding.Snippet);
                        writer.WriteString("message", finding.Message);
                        writer.WriteNumber("line", finding.line);
                        writer.WriteNumber("column", finding.column);
                        writer.WriteString("source", finding.source.ToString().ToLowerInvariant());
                        writer.WriteEndObject();
                    }
                    writer.WriteEndArray();
                    writer.WriteEndObject();
                }

                return Encoding.UTF8.GetString(stream.ToArray()) + "\n";
            }
        }

        /// <summary>Shuffles the page names with a fixed seed, so the test is the same on every run.</summary>
        /// <param name="values">The page names.</param>
        /// <param name="seed">The seed of the shuffle.</param>
        /// <returns>A new array in the shuffled order.</returns>
        private static string[] Shuffled(string[] values, int seed)
        {
            string[] shuffled = new string[values.Length];
            Array.Copy(values, shuffled, values.Length);

            Random random = new Random(seed);
            for (int i = shuffled.Length - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                string swap = shuffled[i];
                shuffled[i] = shuffled[j];
                shuffled[j] = swap;
            }

            return shuffled;
        }

        /// <summary>Validates one coverage row against the registered rules.</summary>
        /// <param name="row">The coverage row.</param>
        /// <param name="byId">The registered rules keyed by id.</param>
        /// <param name="criteria">The set of criteria seen so far.</param>
        private static void ValidateCoverageRow(CoverageRow row, Dictionary<string, A11yRule> byId, HashSet<string> criteria)
        {
            Assert.True(criteria.Add(row.Criterion), "The coverage table lists '" + row.Criterion + "' twice.");
            Assert.True(
                IsLevelAOrAA(row.Level),
                "The criterion '" + row.Criterion + "' has the level '" + row.Level + "'.");

            bool manual = string.Equals(row.Status, "manual", StringComparison.Ordinal);
            bool isChecked = string.Equals(row.Status, "checked", StringComparison.Ordinal);
            bool partly = string.Equals(row.Status, "partly", StringComparison.Ordinal);
            Assert.True(manual || isChecked || partly, "The criterion '" + row.Criterion + "' has the status '" + row.Status + "'.");

            if (manual)
            {
                Assert.Empty(row.Rules);
            }
            else
            {
                Assert.NotEmpty(row.Rules);
            }

            for (int r = 0; r < row.Rules.Count; r++)
            {
                ValidateRuleForCriterion(row, row.Rules[r], byId);
            }
        }

        /// <summary>Validates that every criterion of every registered rule appears in the table.</summary>
        /// <param name="rules">The registered rules.</param>
        /// <param name="criteria">The set of criteria from the table.</param>
        private static void ValidateRegisteredRuleCriteria(IReadOnlyList<A11yRule> rules, HashSet<string> criteria)
        {
            for (int i = 0; i < rules.Count; i++)
            {
                for (int c = 0; c < rules[i].Criteria.Count; c++)
                {
                    Assert.True(
                        criteria.Contains(rules[i].Criteria[c]),
                        "The rule '" + rules[i].Id + "' tests '" + rules[i].Criteria[c] + "', which the table does not list.");
                }
            }
        }

        /// <summary>Validates that a rule tests the criterion its row names.</summary>
        /// <param name="row">The coverage row.</param>
        /// <param name="ruleId">The rule id.</param>
        /// <param name="byId">The registered rules keyed by id.</param>
        private static void ValidateRuleForCriterion(CoverageRow row, string ruleId, Dictionary<string, A11yRule> byId)
        {
            if (!byId.TryGetValue(ruleId, out A11yRule? rule))
            {
                throw new InvalidOperationException(
                    "The criterion '" + row.Criterion + "' names the unknown rule '" + ruleId + "'.");
            }

            Assert.True(
                RuleTestsCriterion(rule, row.Criterion),
                "The rule '" + rule.Id + "' does not test '" + row.Criterion + "'.");
        }

        /// <summary>One row of the coverage table.</summary>
        private sealed class CoverageRow
        {
            /// <summary>Creates a coverage row.</summary>
            /// <param name="criterion">The WCAG success criterion, for example <c>1.1.1</c>.</param>
            /// <param name="title">The W3C title of the criterion.</param>
            /// <param name="level">The level, <c>A</c> or <c>AA</c>.</param>
            /// <param name="status">The status, <c>checked</c>, <c>partly</c> or <c>manual</c>.</param>
            /// <param name="rules">The rule ids that test the criterion; empty for a manual row.</param>
            /// <param name="reason">Why the criterion has that status.</param>
            internal CoverageRow(
                string criterion,
                string title,
                string level,
                string status,
                IReadOnlyList<string> rules,
                string reason)
            {
                Criterion = criterion;
                Title = title;
                Level = level;
                Status = status;
                Rules = rules;
                Reason = reason;
            }

            /// <summary>The WCAG success criterion, for example <c>1.1.1</c>.</summary>
            internal string Criterion { get; }

            /// <summary>The level, <c>A</c> or <c>AA</c>.</summary>
            internal string Level { get; }

            /// <summary>Why the criterion has that status.</summary>
            internal string Reason { get; }

            /// <summary>The rule ids that test the criterion; empty for a manual row.</summary>
            internal IReadOnlyList<string> Rules { get; }

            /// <summary>The status, <c>checked</c>, <c>partly</c> or <c>manual</c>.</summary>
            internal string Status { get; }

            /// <summary>The W3C title of the criterion.</summary>
            internal string Title { get; }
        }
    }
}
