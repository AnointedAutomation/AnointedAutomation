// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using AnointedAutomation.SEO.Robots;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.SEO.Audit
{
    /// <summary>The agent files the URL audit asks for, so one soft-404 rule covers all of them.</summary>
    internal enum AgentFileKind
    {
        /// <summary>Not specified.</summary>
        None = 0,

        /// <summary>The robots policy.</summary>
        Robots,

        /// <summary>The XML sitemap.</summary>
        Sitemap,

        /// <summary>The curated llms.txt index.</summary>
        Llms,

        /// <summary>The machine readable llms.json file.</summary>
        LlmsJson
    }

    /// <summary>
    /// The agent-file rules both audits share: robots policy, llms.txt, llms.json and JSON-LD. Keeping one owner means
    /// the online and offline audits cannot drift into accepting different malformed files.
    /// </summary>
    internal static class AgentFileChecks
    {
        private static readonly Regex JsonLdPattern = new Regex(
            "<script[^>]*type\\s*=\\s*[\"']application/ld\\+json[\"'][^>]*>(?<json>.*?)</script>",
            RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>Reports an agent file that answered with the site's HTML page instead of the file.</summary>
        /// <param name="report">The report to add the finding to.</param>
        /// <param name="kind">Which agent file was requested.</param>
        /// <param name="path">The requested path, for example <c>/robots.txt</c>.</param>
        internal static void AddSoftNotFound(SeoReport report, AgentFileKind kind, string path)
        {
            string file;
            string code;
            SeoSeverity severity;
            switch (kind)
            {
                case AgentFileKind.Robots:
                    file = "robots.txt";
                    code = "audit.robots.soft-404";
                    severity = SeoSeverity.Warning;
                    break;
                case AgentFileKind.Sitemap:
                    file = "sitemap.xml";
                    code = "audit.sitemap.soft-404";
                    severity = SeoSeverity.Warning;
                    break;
                case AgentFileKind.Llms:
                    file = "llms.txt";
                    code = "audit.llms.soft-404";
                    severity = SeoSeverity.Info;
                    break;
                case AgentFileKind.LlmsJson:
                    file = "llms.json";
                    code = "audit.llms-json.soft-404";
                    severity = SeoSeverity.Info;
                    break;
                default:
                    throw new ArgumentException("A soft 404 needs a known agent file kind.", nameof(kind));
            }
            report.Add(new SeoFinding(code, severity, "The server answered with an HTML page instead of " + file + ", so the file is missing behind a catch-all route.", path));
        }

        /// <summary>Parses every JSON-LD block in a document and checks its shape.</summary>
        /// <param name="html">The page markup.</param>
        /// <param name="page">The page URL or path.</param>
        /// <param name="report">The report to add findings to.</param>
        internal static void CheckJsonLd(string html, string page, SeoReport report)
        {
            IReadOnlyList<Match> matches = new List<Match>(JsonLdPattern.ReadMatches(html));
            if (matches.Count == 0)
            {
                report.Add(new SeoFinding("jsonld.missing", SeoSeverity.Info, "The page carries no JSON-LD structured data.", page));
                return;
            }
            for (int i = 0; i < matches.Count; i++)
            {
                string json = matches[i].Groups["json"].Value.Trim();
                try
                {
                    using JsonDocument document = JsonDocument.Parse(json);
                    if (!JsonLdBlock.IsValid(document.RootElement))
                    {
                        report.Add(new SeoFinding("jsonld.block.invalid", SeoSeverity.Warning, "A JSON-LD block has no @context or @type.", page));
                    }
                }
                catch (JsonException exception)
                {
                    LogMessage.Warning("A JSON-LD block on " + page + " is not valid JSON.", exception);
                    report.Add(new SeoFinding("jsonld.block.invalid", SeoSeverity.Error, "A JSON-LD block is not valid JSON: " + exception.Message, page));
                }
            }
        }

        /// <summary>Checks the llms.txt title rule.</summary>
        /// <param name="text">The llms.txt body.</param>
        /// <param name="path">The report path.</param>
        /// <param name="report">The report to add findings to.</param>
        internal static void CheckLlms(string text, string path, SeoReport report)
        {
            if (!text.TrimStart().StartsWith("# ", StringComparison.Ordinal))
            {
                report.Add(new SeoFinding("llms.title.missing", SeoSeverity.Warning, "llms.txt does not start with an H1 title.", path));
            }
        }

        /// <summary>Checks that llms.json is a JSON object, not merely a document that starts with a brace.</summary>
        /// <param name="text">The llms.json body.</param>
        /// <param name="path">The report path.</param>
        /// <param name="report">The report to add findings to.</param>
        internal static void CheckLlmsJson(string text, string path, SeoReport report)
        {
            try
            {
                using JsonDocument document = JsonDocument.Parse(text);
                if (document.RootElement.ValueKind != JsonValueKind.Object)
                {
                    report.Add(new SeoFinding("llms.json.invalid", SeoSeverity.Warning, "llms.json is not a JSON object.", path));
                }
            }
            catch (JsonException exception)
            {
                LogMessage.Warning("The llms.json at " + path + " is not valid JSON.", exception);
                report.Add(new SeoFinding("llms.json.invalid", SeoSeverity.Warning, "llms.json is not valid JSON: " + exception.Message, path));
            }
        }

        /// <summary>Checks the robots.txt findings both audits report.</summary>
        /// <param name="text">The robots.txt body.</param>
        /// <param name="path">The report path, for example <c>/robots.txt</c>.</param>
        /// <param name="report">The report to add findings to.</param>
        internal static void CheckRobots(string text, string path, SeoReport report)
        {
            if (text.IndexOf("Sitemap:", StringComparison.OrdinalIgnoreCase) < 0)
            {
                report.Add(new SeoFinding("robots.sitemap.missing", SeoSeverity.Info, "robots.txt names no Sitemap, so the sitemap is only found by convention.", path));
            }

            bool hasAiPolicy = text.IndexOf("Content-Signal", StringComparison.OrdinalIgnoreCase) >= 0;
            if (!hasAiPolicy)
            {
                for (int i = 0; i < CrawlerBots.Ai.Count; i++)
                {
                    if (text.IndexOf(CrawlerBots.Ai[i].Name, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        hasAiPolicy = true;
                        break;
                    }
                }
            }
            if (!hasAiPolicy)
            {
                report.Add(new SeoFinding("robots.ai-policy.missing", SeoSeverity.Info, "robots.txt states no AI crawler policy (named bots or Content Signals).", path));
            }
        }

        /// <summary>Checks that a sitemap is well-formed XML with a urlset or sitemapindex root.</summary>
        /// <param name="text">The sitemap body.</param>
        /// <param name="path">The report path.</param>
        /// <param name="report">The report to add findings to.</param>
        internal static void CheckSitemap(string text, string path, SeoReport report)
        {
            try
            {
                using (System.IO.MemoryStream stream = new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(text)))
                {
                    XDocument document = XDocument.Load(stream);
                    string root = document.Root == null ? string.Empty : document.Root.Name.LocalName;
                    if (!string.Equals(root, "urlset", StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(root, "sitemapindex", StringComparison.OrdinalIgnoreCase))
                    {
                        report.Add(new SeoFinding("sitemap.root.invalid", SeoSeverity.Error, "The sitemap is neither a urlset nor a sitemapindex.", path));
                    }
                }
            }
            catch (XmlException exception)
            {
                LogMessage.Warning("The sitemap " + path + " is not valid XML.", exception);
                report.Add(new SeoFinding("sitemap.invalid", SeoSeverity.Error, "The sitemap is not valid XML: " + exception.Message, path));
            }
        }

        /// <summary>
        /// True when an answer is really the site's HTML page rather than the requested agent file: the content type
        /// announces HTML, or the body opens with an HTML doctype or an <c>&lt;html&gt;</c> tag. A real robots.txt,
        /// sitemap or llms file does neither, so a catch-all route cannot pass for one.
        /// </summary>
        /// <param name="contentType">The response content type, when there was one.</param>
        /// <param name="body">The response body.</param>
        /// <returns>True when the answer is an HTML document.</returns>
        internal static bool IsHtmlResponse(string? contentType, string body)
        {
            if (contentType != null
                && (contentType.IndexOf("text/html", StringComparison.OrdinalIgnoreCase) >= 0
                    || contentType.IndexOf("application/xhtml+xml", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                return true;
            }
            string start = body.TrimStart('\uFEFF', ' ', '\t', '\r', '\n');
            if (start.StartsWith("<!doctype html", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            return start.StartsWith("<html", StringComparison.OrdinalIgnoreCase)
                && (start.Length == 5 || char.IsWhiteSpace(start[5]) || start[5] == '>');
        }

        /// <summary>
        /// The finding both audits report when a file is larger than its read cap. The file is not validated, because a
        /// body cut at the cap would fail to parse and be misreported as invalid.
        /// </summary>
        /// <param name="path">The report path.</param>
        /// <param name="maxBytes">The cap the file went over.</param>
        /// <returns>A Warning finding.</returns>
        internal static SeoFinding OverCap(string path, long maxBytes)
        {
            return new SeoFinding(
                "audit.file.over_cap",
                SeoSeverity.Warning,
                path + " is larger than the " + maxBytes.ToString(System.Globalization.CultureInfo.InvariantCulture) + " byte read cap, so it was not validated.",
                path);
        }
    }
}
