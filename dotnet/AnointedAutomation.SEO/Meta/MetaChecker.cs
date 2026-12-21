// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using AnointedAutomation.SEO.Redirects;

namespace AnointedAutomation.SEO.Meta
{
    /// <summary>
    /// Thresholds and requirements for <see cref="MetaChecker"/>. The length defaults follow Google's common guidance:
    /// about 60 characters for a title and 155 for a description.
    /// </summary>
    [System.Runtime.Serialization.DataContract]
    public sealed class MetaCheckOptions
    {

        /// <summary>Longest recommended description. Default 155.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [System.Runtime.Serialization.DataMember(Order = 2)]
        public int descriptionMaxLength { get; set; } = 155;

        /// <summary>Shortest recommended description. Default 70.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [System.Runtime.Serialization.DataMember(Order = 3)]
        public int descriptionMinLength { get; set; } = 70;

        /// <summary>Require <c>og:title</c>, <c>og:description</c> and <c>og:image</c>. Default true.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [System.Runtime.Serialization.DataMember(Order = 4)]
        public bool requireOpenGraph { get; set; } = true;

        /// <summary>Report a missing Twitter card as a warning instead of info. Default false.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [System.Runtime.Serialization.DataMember(Order = 5)]
        public bool requireTwitterCard { get; set; }
        /// <summary>Longest recommended title. Default 60.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [System.Runtime.Serialization.DataMember(Order = 0)]
        public int titleMaxLength { get; set; } = 60;

        /// <summary>Shortest recommended title. Default 30.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [System.Runtime.Serialization.DataMember(Order = 1)]
        public int titleMinLength { get; set; } = 30;
    }

    /// <summary>
    /// One page handed to <see cref="MetaChecker.CheckPages"/>, so duplicates and hreflang reciprocity can be checked
    /// across a set.
    /// </summary>
    public sealed class MetaPage
    {
        /// <summary>Creates a page.</summary>
        /// <param name="url">The page URL. Not null or empty.</param>
        /// <param name="html">The page markup.</param>
        /// <exception cref="ArgumentException"><paramref name="url"/> is null or whitespace.</exception>
        public MetaPage(string url, string? html)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                throw new ArgumentException("A page needs a URL.", nameof(url));
            }
            Url = url;
            Html = html == null ? string.Empty : html;
        }

        /// <summary>The page markup.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Html { get; }

        /// <summary>The page URL.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Url { get; }
    }

    /// <summary>
    /// Checks title, description, canonical, robots, Open Graph, Twitter card and hreflang, alone or across a page set
    /// (which adds duplicate title/description detection and hreflang reciprocity). Every result is a
    /// <see cref="SeoFinding"/> in a <see cref="SeoReport"/>, so it can be scored and merged into an audit.
    /// </summary>
    public sealed class MetaChecker
    {
        private static readonly string[] OpenGraphRequired = { "og:title", "og:description", "og:image" };

        /// <summary>Tags a head should declare only once: a second value makes what search engines and social previews read ambiguous.</summary>
        private static readonly SingleValueTag[] SingleValueTags =
        {
            new SingleValueTag("meta.description.multiple", "meta description", "name", "description"),
            new SingleValueTag("meta.og.title.multiple", "og:title", "property", "og:title"),
            new SingleValueTag("meta.og.description.multiple", "og:description", "property", "og:description"),
            new SingleValueTag("meta.og.image.multiple", "og:image", "property", "og:image"),
            new SingleValueTag("meta.twitter.card.multiple", "twitter:card", "name", "twitter:card")
        };

        private static readonly Regex WhitespacePattern = new Regex("\\s+", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

        /// <summary>Creates a checker.</summary>
        /// <param name="options">The thresholds; null uses the defaults.</param>
        public MetaChecker(MetaCheckOptions? options = null)
        {
            Options = options == null ? new MetaCheckOptions() : options;
        }

        /// <summary>The thresholds this checker applies.</summary>
        public MetaCheckOptions Options { get; }

        /// <summary>Checks one document.</summary>
        /// <param name="html">The document markup.</param>
        /// <param name="page">The page URL, used for the canonical comparison and in findings.</param>
        /// <returns>The findings.</returns>
        public SeoReport Check(string? html, string? page = null)
        {
            return CheckHead(MetaHead.Parse(html), page);
        }

        /// <summary>
        /// Checks a page set: each page on its own, then duplicate titles and descriptions, hreflang self-reference and
        /// reciprocity between pages in the set.
        /// </summary>
        /// <param name="pages">The pages to check.</param>
        /// <returns>The combined findings.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="pages"/> is null.</exception>
        public SeoReport CheckPages(IEnumerable<MetaPage> pages)
        {
            if (pages == null)
            {
                throw new ArgumentNullException(nameof(pages));
            }

            SeoReport report = new SeoReport();
            List<MetaPage> list = new List<MetaPage>(pages);
            Dictionary<string, MetaHead> heads = new Dictionary<string, MetaHead>(StringComparer.Ordinal);
            Dictionary<string, List<string>> titles = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            Dictionary<string, List<string>> descriptions = new Dictionary<string, List<string>>(StringComparer.Ordinal);

            for (int i = 0; i < list.Count; i++)
            {
                MetaPage page = list[i];
                MetaHead head = MetaHead.Parse(page.Html);
                report.AddRange(CheckHead(head, page.Url));
                heads[NormalizePage(page.Url)] = head;

                if (head.Title != null)
                {
                    AddToGroup(titles, GroupKey(head.Title), page.Url);
                }
                if (head.Description != null)
                {
                    AddToGroup(descriptions, GroupKey(head.Description), page.Url);
                }
            }

            AddDuplicates(report, titles, "meta.title.duplicate", "Title");
            AddDuplicates(report, descriptions, "meta.description.duplicate", "Description");
            CheckHreflang(report, list, heads);
            return report;
        }

        /// <summary>
        /// Fetches a URL and checks the response markup. Kept separate from <see cref="Check"/> so tests never need the
        /// network: pass a client with a stub handler.
        /// </summary>
        /// <param name="url">The absolute URL to fetch.</param>
        /// <param name="client">The HTTP client to use.</param>
        /// <param name="options">The thresholds; null uses the defaults.</param>
        /// <returns>The findings.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="client"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="url"/> is not an absolute URL.</exception>
        public static async Task<SeoReport> CheckUrlAsync(string url, HttpClient client, MetaCheckOptions? options = null)
        {
            if (client == null)
            {
                throw new ArgumentNullException(nameof(client));
            }
            if (!IsAbsoluteHttpUrl(url))
            {
                throw new ArgumentException("An absolute URL is required.", nameof(url));
            }
            Uri uri = new Uri(url);
            using HttpResponseMessage response = await client.GetAsync(uri).ConfigureAwait(false);
            string html = response.Content == null ? string.Empty : await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            SeoReport report = new MetaChecker(options).Check(html, url);
            if (!response.IsSuccessStatusCode)
            {
                report.Add(new SeoFinding(
                    "meta.http.status",
                    SeoSeverity.Error,
                    "The page answered " + (int)response.StatusCode + " " + response.ReasonPhrase + ".",
                    url));
            }
            if (response.Headers.TryGetValues("X-Robots-Tag", out System.Collections.Generic.IEnumerable<string>? tags))
            {
                CheckXRibots(report, tags, url);
            }
            return report;
        }

        /// <summary>Renders a report as JSON: passed, score, counts and the findings with code, severity, message and page.</summary>
        /// <param name="report">The report to render.</param>
        /// <returns>The JSON document.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="report"/> is null.</exception>
        public static string ToJson(SeoReport report)
        {
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }
            StringBuilder builder = new StringBuilder(256);
            builder.Append("{\"passed\":").Append(report.Passed ? "true" : "false");
            builder.Append(",\"score\":").Append(report.Score);
            builder.Append(",\"errors\":").Append(report.ErrorCount);
            builder.Append(",\"warnings\":").Append(report.WarningCount);
            builder.Append(",\"info\":").Append(report.InfoCount);
            builder.Append(",\"findings\":[");
            for (int i = 0; i < report.Findings.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }
                SeoFinding finding = report.Findings[i];
                builder.Append("{\"code\":\"").Append(Escape(finding.Code));
                builder.Append("\",\"severity\":\"").Append(SeverityName(finding.Severity));
                builder.Append("\",\"message\":\"").Append(Escape(finding.Message)).Append('"');
                if (finding.Page != null)
                {
                    builder.Append(",\"page\":\"").Append(Escape(finding.Page)).Append('"');
                }
                builder.Append('}');
            }
            builder.Append("]}");
            return builder.ToString();
        }

        internal static void CheckXRibots(SeoReport report, System.Collections.Generic.IEnumerable<string> tags, string page)
        {
            foreach (string tag in tags)
            {
                if (string.IsNullOrWhiteSpace(tag))
                {
                    continue;
                }
                string value = tag.Trim();
                bool none = value.IndexOf("none", StringComparison.OrdinalIgnoreCase) >= 0;
                if (none || value.IndexOf("noindex", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    report.Add(new SeoFinding("meta.xrobots.noindex", SeoSeverity.Info, "The X-Robots-Tag header asks search engines not to index this page.", page));
                }
                if (none || value.IndexOf("nofollow", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    report.Add(new SeoFinding("meta.xrobots.nofollow", SeoSeverity.Warning, "The X-Robots-Tag header tells crawlers not to follow this page's links.", page));
                }
            }
        }

        private static void AddDuplicates(SeoReport report, Dictionary<string, List<string>> groups, string code, string label)
        {
            foreach (List<string> urls in groups.Values.Where(values => values.Count >= 2))
            {
                for (int i = 0; i < urls.Count; i++)
                {
                    report.Add(new SeoFinding(
                        code,
                        SeoSeverity.Warning,
                        label + " is shared by " + urls.Count + " pages: " + string.Join(", ", urls) + ".",
                        urls[i]));
                }
            }
        }

        private static void AddToGroup(Dictionary<string, List<string>> groups, string key, string url)
        {
            if (!groups.TryGetValue(key, out List<string>? urls))
            {
                urls = new List<string>();
                groups.Add(key, urls);
            }
            urls.Add(url);
        }

        private static void CheckAlternates(SeoReport report, MetaHead head, string? page)
        {
            if (head.Alternates.Count == 0 || page == null)
            {
                return;
            }
            string pageKey = NormalizePage(page);
            bool selfReferenced = false;
            for (int i = 0; i < head.Alternates.Count; i++)
            {
                HreflangLink alternate = head.Alternates[i];
                if (!IsValidHreflang(alternate.Hreflang))
                {
                    report.Add(new SeoFinding("meta.hreflang.invalid", SeoSeverity.Warning, "hreflang \"" + alternate.Hreflang + "\" is not a language tag.", page));
                }
                if (string.Equals(NormalizePage(alternate.Href), pageKey, StringComparison.Ordinal))
                {
                    selfReferenced = true;
                }
            }
            if (!selfReferenced)
            {
                report.Add(new SeoFinding("meta.hreflang.no-self", SeoSeverity.Warning, "The hreflang set has no self-referencing entry for this page.", page));
            }
        }

        private static void CheckCanonical(SeoReport report, MetaHead head, string? page)
        {
            if (head.Canonicals.Count == 0)
            {
                report.Add(new SeoFinding("meta.canonical.missing", SeoSeverity.Warning, "The document declares no canonical URL.", page));
                return;
            }
            if (head.Canonicals.Count > 1)
            {
                report.Add(new SeoFinding("meta.canonical.conflict", SeoSeverity.Error, "The document declares " + head.Canonicals.Count + " canonical URLs; search engines ignore all of them.", page));
            }

            string canonical = head.Canonicals[0];
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < head.Canonicals.Count; i++)
            {
                string value = head.Canonicals[i];
                if (!IsAbsoluteHttpUrl(value))
                {
                    report.Add(new SeoFinding("meta.canonical.relative", SeoSeverity.Warning, "Canonical \"" + value + "\" is not an absolute URL.", page));
                }
                if (!seen.Add(value))
                {
                    report.Add(new SeoFinding("meta.canonical.conflict", SeoSeverity.Error, "Canonical \"" + value + "\" is declared more than once.", page));
                }
            }

            if (page != null && IsAbsoluteHttpUrl(canonical)
                && !string.Equals(NormalizePage(page), NormalizePage(new Uri(canonical).AbsoluteUri), StringComparison.Ordinal))
            {
                report.Add(new SeoFinding("meta.canonical.other", SeoSeverity.Info, "Canonical points at " + canonical + ", not at this page.", page));
            }
        }

        private void CheckDescription(SeoReport report, MetaHead head, string? page)
        {
            if (head.Description == null)
            {
                report.Add(new SeoFinding("meta.description.missing", SeoSeverity.Warning, "The document has no meta description.", page));
            }
            else if (head.Description.Length > Options.descriptionMaxLength)
            {
                report.Add(new SeoFinding("meta.description.long", SeoSeverity.Warning, "Description is " + head.Description.Length + " characters; snippets truncate around " + Options.descriptionMaxLength + ".", page));
            }
            else if (head.Description.Length < Options.descriptionMinLength)
            {
                report.Add(new SeoFinding("meta.description.short", SeoSeverity.Warning, "Description is only " + head.Description.Length + " characters.", page));
            }
        }

        private static void CheckDuplicates(SeoReport report, string? page, string code, string label, IReadOnlyList<string> values)
        {
            if (values.Count < 2)
            {
                return;
            }
            HashSet<string> distinct = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < values.Count; i++)
            {
                distinct.Add(GroupKey(values[i]));
            }
            string detail = distinct.Count > 1
                ? "with different content; only one is used, so which value wins is unpredictable."
                : "with the same content; only one is used, so remove the duplicate.";
            report.Add(new SeoFinding(
                code,
                SeoSeverity.Warning,
                "The document declares " + values.Count + " " + label + " tags " + detail,
                page));
        }

        /// <summary>
        /// Reports a tag the head declares more than once. Search engines and social previews read one value, so a second
        /// one makes the page's title, description or preview image a coin toss.
        /// </summary>
        private static void CheckDuplicateTags(SeoReport report, MetaHead head, string? page)
        {
            CheckDuplicates(report, page, "meta.title.multiple", "<title>", head.Titles);
            for (int i = 0; i < SingleValueTags.Length; i++)
            {
                SingleValueTag tag = SingleValueTags[i];
                CheckDuplicates(report, page, tag.Code, tag.Label, TagContents(head, tag.Attribute, tag.Key));
            }
        }

        private SeoReport CheckHead(MetaHead head, string? page)
        {
            SeoReport report = new SeoReport();
            CheckTitle(report, head, page);
            CheckDescription(report, head, page);
            CheckCanonical(report, head, page);
            CheckRobots(report, head, page);
            CheckOpenGraph(report, head, page);
            CheckDuplicateTags(report, head, page);
            CheckLanguage(report, head, page);
            CheckAlternates(report, head, page);
            return report;
        }

        private static void CheckHreflang(SeoReport report, List<MetaPage> pages, Dictionary<string, MetaHead> heads)
        {
            for (int i = 0; i < pages.Count; i++)
            {
                string pageKey = NormalizePage(pages[i].Url);
                MetaHead head = MetaHead.Parse(pages[i].Html);
                for (int j = 0; j < head.Alternates.Count; j++)
                {
                    HreflangLink alternate = head.Alternates[j];
                    if (string.Equals(alternate.Hreflang, "x-default", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    string targetKey = NormalizePage(alternate.Href);
                    if (!heads.TryGetValue(targetKey, out MetaHead? target) || string.Equals(targetKey, pageKey, StringComparison.Ordinal))
                    {
                        continue;
                    }
                    if (!HasReturnAlternate(target, pageKey))
                    {
                        report.Add(new SeoFinding(
                            "meta.hreflang.not-reciprocal",
                            SeoSeverity.Warning,
                            "hreflang " + alternate.Hreflang + " points at " + alternate.Href + ", which does not point back.",
                            pages[i].Url));
                    }
                }
            }
        }

        private static void CheckLanguage(SeoReport report, MetaHead head, string? page)
        {
            if (head.Lang == null)
            {
                report.Add(new SeoFinding("meta.lang.missing", SeoSeverity.Warning, "The <html> element has no lang attribute.", page));
            }
        }

        private void CheckOpenGraph(SeoReport report, MetaHead head, string? page)
        {
            List<string> missing = new List<string>();
            for (int i = 0; i < OpenGraphRequired.Length; i++)
            {
                string property = OpenGraphRequired[i];
                if (string.IsNullOrWhiteSpace(head.OpenGraph(property)))
                {
                    missing.Add(property);
                }
            }
            if (missing.Count > 0)
            {
                report.Add(new SeoFinding(
                    "meta.og.incomplete",
                    Options.requireOpenGraph ? SeoSeverity.Warning : SeoSeverity.Info,
                    "Missing Open Graph tags: " + string.Join(", ", missing) + ".",
                    page));
            }

            if (string.IsNullOrWhiteSpace(head.Twitter("card")))
            {
                report.Add(new SeoFinding(
                    "meta.twitter.missing",
                    Options.requireTwitterCard ? SeoSeverity.Warning : SeoSeverity.Info,
                    "The document has no twitter:card, so shared links fall back to Open Graph.",
                    page));
            }
        }

        private static void CheckRobots(SeoReport report, MetaHead head, string? page)
        {
            if (head.Robots == null)
            {
                return;
            }
            if (head.NoIndex)
            {
                report.Add(new SeoFinding("meta.robots.noindex", SeoSeverity.Info, "robots asks search engines not to index this page.", page));
            }
            if (head.Robots.IndexOf("nofollow", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                report.Add(new SeoFinding("meta.robots.nofollow", SeoSeverity.Warning, "robots tells crawlers not to follow this page's links.", page));
            }
        }

        private void CheckTitle(SeoReport report, MetaHead head, string? page)
        {
            if (head.Title == null)
            {
                report.Add(new SeoFinding("meta.title.missing", SeoSeverity.Error, "The document has no <title>.", page));
            }
            else if (head.Title.Length > Options.titleMaxLength)
            {
                report.Add(new SeoFinding("meta.title.long", SeoSeverity.Warning, "Title is " + head.Title.Length + " characters; search results truncate around " + Options.titleMaxLength + ".", page));
            }
            else if (head.Title.Length < Options.titleMinLength)
            {
                report.Add(new SeoFinding("meta.title.short", SeoSeverity.Warning, "Title is only " + head.Title.Length + " characters; it says little about the page.", page));
            }
        }

        private static string Escape(string value)
        {
            StringBuilder builder = new StringBuilder(value.Length + 8);
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                switch (c)
                {
                    case '"':
                        builder.Append("\\\"");
                        break;
                    case '\\':
                        builder.Append("\\\\");
                        break;
                    case '\n':
                        builder.Append("\\n");
                        break;
                    case '\r':
                        builder.Append("\\r");
                        break;
                    case '\t':
                        builder.Append("\\t");
                        break;
                    default:
                        if (c < ' ')
                        {
                            builder.Append("\\u").Append(((int)c).ToString("x4", System.Globalization.CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            builder.Append(c);
                        }
                        break;
                }
            }
            return builder.ToString();
        }

        private static string GroupKey(string value)
        {
            string collapsed = WhitespacePattern.Replace(value, " ").Trim();
            return collapsed.ToLowerInvariant();
        }

        private static bool HasReturnAlternate(MetaHead target, string pageKey)
        {
            for (int i = 0; i < target.Alternates.Count; i++)
            {
                if (string.Equals(NormalizePage(target.Alternates[i].Href), pageKey, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsAbsoluteHttpUrl(string value)
        {
            return Uri.TryCreate(value, UriKind.Absolute, out Uri? uri)
                && (string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal) || string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal));
        }

        private static bool IsAlpha(string value, int minLength, int maxLength)
        {
            if (value.Length < minLength || value.Length > maxLength)
            {
                return false;
            }
            for (int i = 0; i < value.Length; i++)
            {
                if (!char.IsLetter(value[i]))
                {
                    return false;
                }
            }
            return true;
        }

        private static bool IsDigits(string value, int length)
        {
            if (value.Length != length)
            {
                return false;
            }
            for (int i = 0; i < value.Length; i++)
            {
                if (!char.IsDigit(value[i]))
                {
                    return false;
                }
            }
            return true;
        }

        private static bool IsValidHreflang(string value)
        {
            if (string.Equals(value, "x-default", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            string[] parts = value.Split('-');
            if (parts.Length == 0 || parts.Length > 3 || !IsAlpha(parts[0], 2, 3))
            {
                return false;
            }
            for (int i = 1; i < parts.Length; i++)
            {
                string part = parts[i];
                if (IsAlpha(part, 4, 4) || IsAlpha(part, 2, 2) || IsDigits(part, 3))
                {
                    continue;
                }
                return false;
            }
            return true;
        }

        private static string NormalizePage(string url)
        {
            // Normalize refuses only a blank value, so a blank page key is kept as is instead of relying on a catch.
            if (string.IsNullOrWhiteSpace(url))
            {
                return url.Trim();
            }
            return CanonicalUrl.Normalize(url);
        }

        private static string SeverityName(SeoSeverity severity)
        {
            switch (severity)
            {
                case SeoSeverity.Error:
                    return "error";
                case SeoSeverity.Warning:
                    return "warning";
                case SeoSeverity.Info:
                    return "info";
                default:
                    return "none";
            }
        }

        private static List<string> TagContents(MetaHead head, string attribute, string key)
        {
            List<string> values = new List<string>();
            for (int i = 0; i < head.Tags.Count; i++)
            {
                MetaTag tag = head.Tags[i];
                string? value = string.Equals(attribute, "name", StringComparison.Ordinal) ? tag.Name : tag.Property;
                if (value != null && string.Equals(value, key, StringComparison.OrdinalIgnoreCase) && tag.Content.Trim().Length > 0)
                {
                    values.Add(tag.Content);
                }
            }
            return values;
        }

        private sealed class SingleValueTag
        {
            public SingleValueTag(string code, string label, string attribute, string key)
            {
                Code = code;
                Label = label;
                Attribute = attribute;
                Key = key;
            }

            [System.Text.Json.Serialization.JsonPropertyOrder(2)]
            public string Attribute { get; }

            [System.Text.Json.Serialization.JsonPropertyOrder(0)]
            public string Code { get; }

            [System.Text.Json.Serialization.JsonPropertyOrder(3)]
            public string Key { get; }

            [System.Text.Json.Serialization.JsonPropertyOrder(1)]
            public string Label { get; }
        }
    }
}
