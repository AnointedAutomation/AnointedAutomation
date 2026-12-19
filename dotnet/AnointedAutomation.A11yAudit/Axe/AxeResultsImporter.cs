// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.A11yAudit.Axe
{
    /// <summary>
    /// Reads the JSON an axe-core run wrote on the user's machine and merges its violations and incomplete items into a
    /// site result, so the checks that need a browser (color contrast, focus order) land in the same report as the native
    /// rules. This project contains no axe-core code and copies none of its rule text: it reads the JSON text only, the
    /// help of a known id is our own sentence, and the help of an unknown id is axe's, credited to axe-core.
    /// </summary>
    public static class AxeResultsImporter
    {

        /// <summary>The W3C Understanding prefix a criterion help URL sits under.</summary>
        private const string HelpUrlPrefix = "https" + "://www.w3.org/WAI/WCAG22/Understanding/";

        /// <summary>The label that names the result position in error messages.</summary>
        private const string ResultLabel = ": result ";

        /// <summary>The tags that name level AA.</summary>
        private static readonly string[] LevelAATags = new string[] { "wcag2aa", "wcag21aa", "wcag22aa" };

        /// <summary>The tags that name level A.</summary>
        private static readonly string[] LevelATags = new string[] { "wcag2a", "wcag21a", "wcag22a" };

        /// <summary>The tag shape of a WCAG criterion, for example <c>wcag143</c> or <c>wcag1410</c>.</summary>
        private static readonly Regex WcagTag = new Regex("^wcag\\d{3,4}$", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

        /// <summary>
        /// Merges imported axe findings into a site result, so one report holds both. A page is matched by its URL, after
        /// the fragment and a trailing slash are removed; an import for a page the audit did not read is added as a new
        /// page. An axe finding and a native finding on the same page are one finding when their WCAG criteria intersect
        /// and their element start tags are equal; the kept finding is the native one, with source
        /// <see cref="A11ySource.Both"/>. Native and both findings keep document order, then the axe-only findings follow
        /// in file order, so two merges of the same files give the same result.
        /// </summary>
        /// <param name="site">The audited site. Not null.</param>
        /// <param name="imports">The parsed axe results, in file order. Not null; use an empty list for none.</param>
        /// <returns>A new site result with the merged pages and the imported rules.</returns>
        /// <exception cref="ArgumentNullException">The site or the imports are null.</exception>
        public static A11ySiteResult Merge(A11ySiteResult site, IReadOnlyList<AxePageResults> imports)
        {
            if (site == null)
            {
                throw new ArgumentNullException(nameof(site));
            }
            if (imports == null)
            {
                throw new ArgumentNullException(nameof(imports));
            }

            Dictionary<string, IReadOnlyList<string>> nativeCriteria = NativeCriteria();
            List<A11yPageResult> pages = new List<A11yPageResult>(site.Pages);
            List<A11yRule> importedRules = new List<A11yRule>(site.ImportedRules);
            Dictionary<string, bool> importedIds = ImportedIds(importedRules);

            for (int i = 0; i < imports.Count; i++)
            {
                AxePageResults import = imports[i];
                Dictionary<string, IReadOnlyList<string>> axeCriteria = ImportRules(import.ImportedRules, importedRules, importedIds);
                MergePage(pages, import, axeCriteria, nativeCriteria);
            }

            return new A11ySiteResult(
                site.SiteUrl,
                pages.AsReadOnly(),
                site.SiteFindings,
                site.pagesSkippedByCap,
                site.pagesSkippedByRobots,
                importedRules.AsReadOnly());
        }

        /// <summary>Reads one axe-core result object or an array of them, one per page.</summary>
        /// <param name="json">The results text axe wrote. Not null or blank.</param>
        /// <param name="sourceName">
        /// The file name, or another name, the messages use so a reader knows which file to fix. Not null or blank.
        /// </param>
        /// <returns>One page result per page in the file, in file order.</returns>
        /// <exception cref="ArgumentException">The text or the name is blank.</exception>
        /// <exception cref="AxeImportException">
        /// The text is not JSON, or it is JSON but not a result object or an array of result objects with the fields this
        /// import needs. The message names the file and, for a JSON error, the line and byte.
        /// </exception>
        public static IReadOnlyList<AxePageResults> Parse(string json, string sourceName)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ArgumentException("An axe import needs the results text.", nameof(json));
            }
            if (string.IsNullOrWhiteSpace(sourceName))
            {
                throw new ArgumentException("An axe import needs the name of the file, for its messages.", nameof(sourceName));
            }

            JsonDocument document;
            try
            {
                document = JsonDocument.Parse(json, new JsonDocumentOptions
                {
                    AllowTrailingCommas = false,
                    CommentHandling = JsonCommentHandling.Disallow
                });
            }
            catch (JsonException exception)
            {
                long line = 1;
                long position = 1;
                if (exception.LineNumber != null)
                {
                    line = exception.LineNumber.Value + 1;
                }
                if (exception.BytePositionInLine != null)
                {
                    position = exception.BytePositionInLine.Value + 1;
                }

                LogMessage.Warning("The axe results in " + sourceName + " are not valid JSON (line " + line + ", byte " + position + ").", exception);

                throw new AxeImportException(
                    sourceName + ": the axe results are not valid JSON at line " + line + ", byte " + position + ": "
                    + exception.Message,
                    exception);
            }

            using (document)
            {
                JsonElement root = document.RootElement;
                List<AxePageResults> pages = new List<AxePageResults>();
                if (root.ValueKind == JsonValueKind.Object)
                {
                    pages.Add(ReadResult(root, 0, sourceName));
                }
                else if (root.ValueKind == JsonValueKind.Array)
                {
                    int index = 0;
                    foreach (JsonElement result in root.EnumerateArray())
                    {
                        pages.Add(ReadResult(result, index, sourceName));
                        index++;
                    }
                }
                else
                {
                    throw new AxeImportException(
                        sourceName + ": the axe results must be one result object or an array of result objects.");
                }

                return pages.AsReadOnly();
            }
        }

        private static void AddSelectorPart(JsonElement part, List<string> selectors)
        {
            if (part.ValueKind == JsonValueKind.String)
            {
                string? text = part.GetString();
                if (!string.IsNullOrWhiteSpace(text))
                {
                    selectors.Add(text.Trim());
                }
                return;
            }
            if (part.ValueKind != JsonValueKind.Array)
            {
                return;
            }
            List<string> inner = new List<string>();
            foreach (JsonElement deep in part.EnumerateArray())
            {
                AddSelectorText(deep, inner);
            }
            if (inner.Count > 0)
            {
                selectors.Add(string.Join(" > ", inner));
            }
        }

        private static void AddSelectorText(JsonElement element, List<string> selectors)
        {
            if (element.ValueKind != JsonValueKind.String)
            {
                return;
            }
            string? text = element.GetString();
            if (!string.IsNullOrWhiteSpace(text))
            {
                selectors.Add(text.Trim());
            }
        }

        /// <summary>Collapses every run of whitespace to one space and trims the ends.</summary>
        /// <param name="text">The text to collapse.</param>
        /// <returns>The collapsed text.</returns>
        private static string Collapse(string text)
        {
            StringBuilder builder = new StringBuilder(text.Length);
            bool space = false;
            for (int i = 0; i < text.Length; i++)
            {
                char character = text[i];
                if (char.IsWhiteSpace(character))
                {
                    space = true;
                    continue;
                }

                if (space && builder.Length > 0)
                {
                    builder.Append(' ');
                }
                space = false;
                builder.Append(character);
            }

            return builder.ToString();
        }

        private static bool ContainsTag(string[] tags, string value)
        {
            for (int i = 0; i < tags.Length; i++)
            {
                if (string.Equals(value, tags[i], StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Finds the native finding an axe finding duplicates: same criteria and same element start tag.</summary>
        /// <param name="findings">The findings of the page so far.</param>
        /// <param name="axeFinding">The axe finding to place.</param>
        /// <param name="axeCriteria">The criteria of the imported rules of this file, by rule id.</param>
        /// <param name="nativeCriteria">The criteria of the native rules, by rule id.</param>
        /// <returns>The index of the matching finding, or -1.</returns>
        private static int FindMatch(
            IReadOnlyList<A11yFinding> findings,
            A11yFinding axeFinding,
            Dictionary<string, IReadOnlyList<string>> axeCriteria,
            Dictionary<string, IReadOnlyList<string>> nativeCriteria)
        {
            IReadOnlyList<string>? imported;
            if (!axeCriteria.TryGetValue(axeFinding.RuleId, out imported) || imported == null)
            {
                imported = Array.Empty<string>();
            }

            for (int i = 0; i < findings.Count; i++)
            {
                A11yFinding native = findings[i];
                if (native.source != A11ySource.Native && native.source != A11ySource.Both)
                {
                    continue;
                }

                IReadOnlyList<string>? tested;
                if (!nativeCriteria.TryGetValue(native.RuleId, out tested) || tested == null)
                {
                    continue;
                }

                if (!Intersects(tested, imported))
                {
                    continue;
                }

                if (string.Equals(StartTag(native.Snippet), StartTag(axeFinding.Snippet), StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>Finds the page an import belongs to.</summary>
        /// <param name="pages">The pages of the site.</param>
        /// <param name="url">The URL axe ran on.</param>
        /// <returns>The page index, or -1 when the site has no such page.</returns>
        private static int FindPage(IReadOnlyList<A11yPageResult> pages, string url)
        {
            string key = PageKey(url);
            for (int i = 0; i < pages.Count; i++)
            {
                if (string.Equals(PageKey(pages[i].Url), key, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>Reads the first line of a failure summary.</summary>
        /// <param name="summary">The summary, or null.</param>
        /// <returns>The first line, or an empty string.</returns>
        private static string FirstLine(string? summary)
        {
            if (summary == null)
            {
                return string.Empty;
            }

            string text = summary.Trim();
            int lineBreak = text.IndexOfAny(new char[] { '\r', '\n' });
            if (lineBreak >= 0)
            {
                text = text.Substring(0, lineBreak).Trim();
            }

            return text;
        }

        /// <summary>Builds the help URL of an imported rule: its first criterion, else the page axe gave.</summary>
        /// <param name="rule">The axe rule.</param>
        /// <param name="criteria">The criteria of the rule.</param>
        /// <returns>The help URL.</returns>
        private static string HelpUrl(JsonElement rule, List<string> criteria)
        {
            if (criteria.Count > 0)
            {
                return HelpUrlPrefix + "#" + criteria[0];
            }

            string? axeHelpUrl = ReadString(rule, "helpUrl");
            if (!string.IsNullOrWhiteSpace(axeHelpUrl)
                && (axeHelpUrl.StartsWith("https://", StringComparison.Ordinal)
                    || axeHelpUrl.StartsWith("http://", StringComparison.Ordinal)))
            {
                return axeHelpUrl;
            }

            return HelpUrlPrefix + "#best-practice";
        }

        private static Dictionary<string, bool> ImportedIds(List<A11yRule> importedRules)
        {
            Dictionary<string, bool> ids = new Dictionary<string, bool>(StringComparer.Ordinal);
            for (int i = 0; i < importedRules.Count; i++)
            {
                ids[importedRules[i].Id] = true;
            }
            return ids;
        }

        private static Dictionary<string, IReadOnlyList<string>> ImportRules(
            IReadOnlyList<A11yRule> rules,
            List<A11yRule> importedRules,
            Dictionary<string, bool> importedIds)
        {
            Dictionary<string, IReadOnlyList<string>> criteria = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
            for (int i = 0; i < rules.Count; i++)
            {
                A11yRule rule = rules[i];
                criteria[rule.Id] = rule.Criteria;
                if (importedIds.TryAdd(rule.Id, true))
                {
                    importedRules.Add(rule);
                }
            }
            return criteria;
        }

        /// <summary>Tells whether two rules share a WCAG criterion.</summary>
        /// <param name="left">The first criteria list.</param>
        /// <param name="right">The second criteria list.</param>
        /// <returns>True when they share one criterion.</returns>
        private static bool Intersects(IReadOnlyList<string> left, IReadOnlyList<string> right)
        {
            for (int i = 0; i < left.Count; i++)
            {
                for (int j = 0; j < right.Count; j++)
                {
                    if (string.Equals(left[i], right[j], StringComparison.Ordinal))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool MergeFindings(
            List<A11yFinding> findings,
            IReadOnlyList<A11yFinding> imported,
            Dictionary<string, IReadOnlyList<string>> axeCriteria,
            Dictionary<string, IReadOnlyList<string>> nativeCriteria)
        {
            bool changed = false;
            for (int f = 0; f < imported.Count; f++)
            {
                A11yFinding axeFinding = imported[f];
                int match = FindMatch(findings, axeFinding, axeCriteria, nativeCriteria);
                if (match < 0)
                {
                    findings.Add(axeFinding);
                    changed = true;
                    continue;
                }
                if (findings[match].source != A11ySource.Both)
                {
                    findings[match] = WithSource(findings[match], A11ySource.Both);
                    changed = true;
                }
            }
            return changed;
        }

        private static void MergePage(
            List<A11yPageResult> pages,
            AxePageResults import,
            Dictionary<string, IReadOnlyList<string>> axeCriteria,
            Dictionary<string, IReadOnlyList<string>> nativeCriteria)
        {
            int pageIndex = FindPage(pages, import.Url);
            if (pageIndex < 0)
            {
                pages.Add(new A11yPageResult(
                    import.Url,
                    import.Url,
                    null,
                    null,
                    0,
                    false,
                    null,
                    import.Findings,
                    false));
                return;
            }

            A11yPageResult page = pages[pageIndex];
            List<A11yFinding> findings = new List<A11yFinding>(page.Findings);
            if (!MergeFindings(findings, import.Findings, axeCriteria, nativeCriteria))
            {
                return;
            }
            pages[pageIndex] = new A11yPageResult(
                page.Url,
                page.FinalUrl,
                page.statusCode,
                page.ContentType,
                page.bytesRead,
                page.truncated,
                page.Failure,
                findings,
                false);
        }

        private static Dictionary<string, IReadOnlyList<string>> NativeCriteria()
        {
            Dictionary<string, IReadOnlyList<string>> criteria = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
            IReadOnlyList<A11yRule> known = RuleRegistry.AllRules();
            for (int i = 0; i < known.Count; i++)
            {
                criteria[known[i].Id] = known[i].Criteria;
            }
            return criteria;
        }

        /// <summary>Removes the fragment and a trailing slash from a page URL, so two spellings match.</summary>
        /// <param name="url">The page URL.</param>
        /// <returns>The key of the page.</returns>
        private static string PageKey(string url)
        {
            string value = url.Trim();
            int fragment = value.IndexOf('#');
            if (fragment >= 0)
            {
                value = value.Substring(0, fragment);
            }
            if (value.EndsWith("/", StringComparison.Ordinal))
            {
                value = value.Substring(0, value.Length - 1);
            }

            return value;
        }

        /// <summary>Reads the WCAG criteria of an axe rule from its tags, in tag order and without a duplicate.</summary>
        /// <param name="rule">The axe rule.</param>
        /// <returns>The criteria, empty for a best-practice rule.</returns>
        private static List<string> ReadCriteria(JsonElement rule)
        {
            List<string> criteria = new List<string>();
            Dictionary<string, bool> seen = new Dictionary<string, bool>(StringComparer.Ordinal);
            JsonElement tags;
            if (!rule.TryGetProperty("tags", out tags) || tags.ValueKind != JsonValueKind.Array)
            {
                return criteria;
            }

            foreach (JsonElement tag in tags.EnumerateArray())
            {
                if (tag.ValueKind != JsonValueKind.String)
                {
                    continue;
                }

                string? value = tag.GetString();
                if (value == null || !WcagTag.IsMatch(value))
                {
                    continue;
                }

                string digits = value.Substring(4);
                string criterion = digits.Substring(0, 1) + "." + digits.Substring(1, 1) + "." + digits.Substring(2);
                if (!seen.ContainsKey(criterion))
                {
                    seen.Add(criterion, true);
                    criteria.Add(criterion);
                }
            }

            return criteria;
        }

        private static string ReadHelp(JsonElement rule, string id)
        {
            string help;
            if (AxeRuleTexts.TryGetHelp(id, out help))
            {
                return help;
            }
            string? axeHelp = ReadString(rule, "help");
            if (!string.IsNullOrWhiteSpace(axeHelp))
            {
                return axeHelp + " (from axe-core)";
            }
            return "The axe rule '" + id + "' reported a problem on this element.";
        }

        private static A11yImpact ReadImpact(JsonElement rule, string id, out bool noImpact)
        {
            A11yImpact impact;
            if (TryParseImpact(ReadString(rule, "impact"), out impact))
            {
                noImpact = false;
                return impact;
            }
            if (AxeRuleTexts.TryGetImpact(id, out impact))
            {
                noImpact = false;
                return impact;
            }
            noImpact = true;
            return A11yImpact.Minor;
        }

        /// <summary>Reads the conformance level of an axe rule from its tags.</summary>
        /// <param name="rule">The axe rule.</param>
        /// <returns>The level, or <see cref="A11yLevel.None"/> for a best-practice rule.</returns>
        private static A11yLevel ReadLevel(JsonElement rule)
        {
            JsonElement tags;
            if (!rule.TryGetProperty("tags", out tags) || tags.ValueKind != JsonValueKind.Array)
            {
                return A11yLevel.None;
            }

            bool levelA = false;
            foreach (JsonElement tag in tags.EnumerateArray())
            {
                string? value = ReadTagValue(tag);
                if (value == null)
                {
                    continue;
                }
                if (ContainsTag(LevelAATags, value))
                {
                    return A11yLevel.AA;
                }
                if (ContainsTag(LevelATags, value))
                {
                    levelA = true;
                }
            }
            return levelA ? A11yLevel.A : A11yLevel.None;
        }

        private static void ReadNode(
            JsonElement node,
            string id,
            A11yRule imported,
            A11yStatus status,
            bool noImpact,
            ImportState state)
        {
            if (node.ValueKind != JsonValueKind.Object)
            {
                throw new AxeImportException(state.SourceName + ResultLabel + state.Index + " holds a node that is not a JSON object.");
            }
            string? html = ReadString(node, "html");
            if (string.IsNullOrWhiteSpace(html))
            {
                throw new AxeImportException(
                    state.SourceName + ": the axe node of '" + id + "' in result " + state.Index + " has no 'html' string.");
            }
            string path = ReadTarget(node);
            if (path.Length == 0)
            {
                throw new AxeImportException(
                    state.SourceName + ": the axe node of '" + id + "' in result " + state.Index + " has no 'target' selector.");
            }
            string summary = FirstLine(ReadString(node, "failureSummary"));
            string message = summary.Length == 0 ? imported.Help : summary;
            if (noImpact)
            {
                message = message + " (axe gave no impact)";
            }
            state.Findings.Add(new A11yFinding(
                imported.Id,
                status,
                imported.impact,
                state.Url,
                path,
                html,
                message,
                1,
                1,
                A11ySource.Axe));
        }

        private static void ReadNodes(
            JsonElement rule,
            string id,
            A11yRule imported,
            A11yStatus status,
            bool noImpact,
            ImportState state)
        {
            JsonElement nodes;
            if (!rule.TryGetProperty("nodes", out nodes) || nodes.ValueKind != JsonValueKind.Array)
            {
                return;
            }
            foreach (JsonElement node in nodes.EnumerateArray())
            {
                ReadNode(node, id, imported, status, noImpact, state);
            }
        }

        /// <summary>Reads one result object of the file.</summary>
        /// <param name="result">The result object.</param>
        /// <param name="index">Its position in the file, for the messages.</param>
        /// <param name="sourceName">The file name, for the messages.</param>
        /// <returns>The page result.</returns>
        /// <exception cref="AxeImportException">A required field is missing or has the wrong shape.</exception>
        private static AxePageResults ReadResult(JsonElement result, int index, string sourceName)
        {
            if (result.ValueKind != JsonValueKind.Object)
            {
                throw new AxeImportException(sourceName + ResultLabel + index + " is not a JSON object.");
            }

            string? url = ReadString(result, "url");
            if (string.IsNullOrWhiteSpace(url))
            {
                throw new AxeImportException(sourceName + ResultLabel + index + " has no 'url' string.");
            }

            Uri? parsed = null;
            if (!Uri.TryCreate(url, UriKind.Absolute, out parsed)
                || (!string.Equals(parsed.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal)
                    && !string.Equals(parsed.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal)))
            {
                throw new AxeImportException(
                    sourceName + ResultLabel + index + " has the URL '" + url + "', which is not an absolute http or https URL.");
            }

            JsonElement violations = RequireArray(result, "violations", index, sourceName);
            JsonElement incomplete = RequireArray(result, "incomplete", index, sourceName);
            ImportState state = new ImportState(url, index, sourceName);
            ReadRules(violations, A11yStatus.Failed, state);
            ReadRules(incomplete, A11yStatus.NeedsReview, state);

            return new AxePageResults(url, state.Findings.AsReadOnly(), state.Rules.AsReadOnly());
        }

        private static A11yRule ReadRule(JsonElement rule, string id, ImportState state, out bool noImpact)
        {
            List<string> criteria = ReadCriteria(rule);
            A11yLevel level = ReadLevel(rule);
            A11yImpact impact = ReadImpact(rule, id, out noImpact);
            string help = ReadHelp(rule, id);
            string ruleId = "axe/" + id;
            A11yRule? existing;
            if (state.RulesById.TryGetValue(ruleId, out existing))
            {
                return existing;
            }
            A11yRule imported = new A11yRule(
                ruleId,
                criteria.AsReadOnly(),
                level,
                impact,
                help,
                HelpUrl(rule, criteria),
                true);
            state.RulesById.Add(ruleId, imported);
            state.Rules.Add(imported);
            return imported;
        }

        private static void ReadRules(JsonElement rules, A11yStatus status, ImportState state)
        {
            foreach (JsonElement rule in rules.EnumerateArray())
            {
                if (rule.ValueKind != JsonValueKind.Object)
                {
                    throw new AxeImportException(state.SourceName + ResultLabel + state.Index + " holds a rule that is not a JSON object.");
                }
                string? id = ReadString(rule, "id");
                if (string.IsNullOrWhiteSpace(id))
                {
                    throw new AxeImportException(state.SourceName + ResultLabel + state.Index + " has a rule with no 'id' string.");
                }
                A11yRule imported = ReadRule(rule, id, state, out bool noImpact);
                ReadNodes(rule, id, imported, status, noImpact, state);
            }
        }

        /// <summary>Reads a string property, or null when it is missing or not a string.</summary>
        /// <param name="element">The object to read.</param>
        /// <param name="name">The property name.</param>
        /// <returns>The value, or null.</returns>
        private static string? ReadString(JsonElement element, string name)
        {
            JsonElement value;
            if (!element.TryGetProperty(name, out value) || value.ValueKind != JsonValueKind.String)
            {
                return null;
            }

            return value.GetString();
        }

        private static string? ReadTagValue(JsonElement tag)
        {
            return tag.ValueKind == JsonValueKind.String ? tag.GetString() : null;
        }

        /// <summary>Reads the selector path of a node, joining an iframe step with <c>&gt;&gt;&gt;</c>.</summary>
        /// <param name="node">The node object.</param>
        /// <returns>The path, or an empty string when the node has no selector.</returns>
        private static string ReadTarget(JsonElement node)
        {
            JsonElement target;
            if (!node.TryGetProperty("target", out target) || target.ValueKind != JsonValueKind.Array)
            {
                return string.Empty;
            }
            List<string> selectors = new List<string>();
            foreach (JsonElement part in target.EnumerateArray())
            {
                AddSelectorPart(part, selectors);
            }
            return string.Join(" >>> ", selectors);
        }

        /// <summary>Reads one array a result must have.</summary>
        /// <param name="result">The result object.</param>
        /// <param name="name">The property name.</param>
        /// <param name="index">The result position, for the messages.</param>
        /// <param name="sourceName">The file name, for the messages.</param>
        /// <returns>The array.</returns>
        /// <exception cref="AxeImportException">The property is missing or is not an array.</exception>
        private static JsonElement RequireArray(JsonElement result, string name, int index, string sourceName)
        {
            JsonElement value;
            if (!result.TryGetProperty(name, out value) || value.ValueKind != JsonValueKind.Array)
            {
                throw new AxeImportException(sourceName + ResultLabel + index + " has no '" + name + "' array.");
            }

            return value;
        }

        /// <summary>The start tag of a snippet, decoded and with its whitespace collapsed, so two stacks compare one element.</summary>
        /// <param name="snippet">The escaped HTML snippet.</param>
        /// <returns>The start tag.</returns>
        private static string StartTag(string snippet)
        {
            string decoded = WebUtility.HtmlDecode(snippet);
            int end = decoded.IndexOf('>');
            string tag = end < 0 ? decoded : decoded.Substring(0, end + 1);
            return Collapse(tag);
        }

        /// <summary>Maps an axe impact name to the kit's impact.</summary>
        /// <param name="impact">critical, serious, moderate or minor, or null.</param>
        /// <param name="mapped">The mapped impact, or <see cref="A11yImpact.None"/> when the text is not one of them.</param>
        /// <returns>True when the text named an impact.</returns>
        private static bool TryParseImpact(string? impact, out A11yImpact mapped)
        {
            if (impact == null)
            {
                mapped = A11yImpact.None;
                return false;
            }

            string value = impact.Trim();
            if (string.Equals(value, "critical", StringComparison.OrdinalIgnoreCase))
            {
                mapped = A11yImpact.Critical;
                return true;
            }
            if (string.Equals(value, "serious", StringComparison.OrdinalIgnoreCase))
            {
                mapped = A11yImpact.Serious;
                return true;
            }
            if (string.Equals(value, "moderate", StringComparison.OrdinalIgnoreCase))
            {
                mapped = A11yImpact.Moderate;
                return true;
            }
            if (string.Equals(value, "minor", StringComparison.OrdinalIgnoreCase))
            {
                mapped = A11yImpact.Minor;
                return true;
            }

            mapped = A11yImpact.None;
            return false;
        }

        /// <summary>Copies a finding with another source.</summary>
        /// <param name="finding">The finding to copy.</param>
        /// <param name="source">The source of the copy.</param>
        /// <returns>The copy.</returns>
        private static A11yFinding WithSource(A11yFinding finding, A11ySource source)
        {
            return new A11yFinding(
                finding.RuleId,
                finding.status,
                finding.impact,
                finding.PageUrl,
                finding.Path,
                WebUtility.HtmlDecode(finding.Snippet),
                finding.Message,
                finding.line,
                finding.column,
                source,
                finding.ElementText,
                finding.HeadingText);
        }

        /// <summary>The state of one result while its rules and nodes are read.</summary>
        private sealed class ImportState
        {

            /// <summary>Creates the state.</summary>
            /// <param name="url">The page URL axe ran on.</param>
            /// <param name="index">The result position, for the messages.</param>
            /// <param name="sourceName">The file name, for the messages.</param>
            internal ImportState(string url, int index, string sourceName)
            {
                Url = url;
                Index = index;
                SourceName = sourceName;
            }

            /// <summary>The findings read so far.</summary>
            internal List<A11yFinding> Findings { get; } = new List<A11yFinding>();

            /// <summary>The result position, for the messages.</summary>
            internal int Index { get; }

            /// <summary>The registered rules read so far.</summary>
            internal List<A11yRule> Rules { get; } = new List<A11yRule>();

            /// <summary>The registered rules by id.</summary>
            internal Dictionary<string, A11yRule> RulesById { get; } = new Dictionary<string, A11yRule>(StringComparer.Ordinal);

            /// <summary>The file name, for the messages.</summary>
            internal string SourceName { get; }

            /// <summary>The page URL axe ran on.</summary>
            internal string Url { get; }
}
}
}
