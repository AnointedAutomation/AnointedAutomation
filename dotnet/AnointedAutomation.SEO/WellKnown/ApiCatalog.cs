// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using AnointedAutomation.Logging;

namespace AnointedAutomation.SEO.WellKnown
{

    /// <summary>
    /// A <c>/.well-known/api-catalog</c> Linkset document (RFC 9727 section 4, RFC 9264 JSON form), built by
    /// <see cref="ApiCatalogBuilder"/>.
    /// </summary>
    public sealed class ApiCatalog
    {
        /// <summary>The JSON settings: compact output, with a URL left as typed.</summary>
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };

        private readonly List<ApiEntry> _entries;

        /// <summary>Creates the catalog. The builder is the public way in, so the member rules hold.</summary>
        /// <param name="entries">The APIs, in order.</param>
        internal ApiCatalog(IEnumerable<ApiEntry> entries)
        {
            _entries = new List<ApiEntry>(entries);
        }

        /// <summary>The anchors of the catalog, in order.</summary>
        public IReadOnlyList<string> Anchors
        {
            get
            {
                List<string> anchors = new List<string>(_entries.Count);
                for (int i = 0; i < _entries.Count; i++)
                {
                    anchors.Add(_entries[i].anchor);
                }

                return anchors;
            }
        }

        /// <summary>Number of APIs in the catalog.</summary>
        public int Count { get { return _entries.Count; } }

        /// <summary>
        /// Renders the Linkset JSON: one linkset entry per API, with <c>anchor</c> and <c>item</c> always, then
        /// <c>service-desc</c>, <c>service-doc</c> and <c>status</c> when they were given, and no whitespace.
        /// </summary>
        /// <returns>The JSON document.</returns>
        public string ToJson()
        {
            JsonArray linkset = new JsonArray();
            for (int i = 0; i < _entries.Count; i++)
            {
                ApiEntry entry = _entries[i];
                JsonObject link = new JsonObject();
                link["anchor"] = entry.anchor;
                link["item"] = HrefArray(entry.anchor);
                AddHref(link, "service-desc", entry.serviceDesc);
                AddHref(link, "service-doc", entry.serviceDoc);
                AddHref(link, "status", entry.status);
                linkset.Add(link);
            }

            JsonObject root = new JsonObject();
            root["linkset"] = linkset;
            return root.ToJsonString(JsonOptions);
        }

        /// <summary>
        /// Checks a served api-catalog document: it must be JSON, hold a <c>linkset</c> array, hold at least one API and
        /// use https for every link. It never throws.
        /// </summary>
        /// <param name="json">The document text.</param>
        /// <returns>The findings as a report.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="json"/> is null.</exception>
        public static SeoReport Validate(string json)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }

            SeoReport report = new SeoReport();
            JsonParse parse = ParseJson(json);
            if (parse.document == null)
            {
                report.Add(new SeoFinding(
                    "wellknown.api-catalog.invalid-json",
                    SeoSeverity.Error,
                    "The api-catalog is not valid JSON: " + parse.message,
                    WellKnownPaths.ApiCatalog));
                return report;
            }

            using (JsonDocument document = parse.document)
            {
                JsonElement root = document.RootElement;
                JsonElement linkset;
                if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("linkset", out linkset)
                    || linkset.ValueKind != JsonValueKind.Array)
                {
                    report.Add(new SeoFinding(
                        "wellknown.api-catalog.missing-linkset",
                        SeoSeverity.Error,
                        "An api-catalog needs a linkset array (RFC 9727 section 4).",
                        WellKnownPaths.ApiCatalog));
                    return report;
                }

                if (linkset.GetArrayLength() == 0)
                {
                    report.Add(new SeoFinding(
                        "wellknown.api-catalog.empty",
                        SeoSeverity.Error,
                        "An api-catalog needs at least one API (RFC 9727 section 4).",
                        WellKnownPaths.ApiCatalog));
                    return report;
                }

                foreach (JsonElement link in linkset.EnumerateArray())
                {
                    CheckAnchor(report, link);
                    CheckLinks(report, link, "service-desc");
                    CheckLinks(report, link, "service-doc");
                    CheckLinks(report, link, "status");
                    CheckLinks(report, link, "item");
                }
            }

            return report;
        }

        /// <summary>Adds an optional <c>{"href": value}</c> member.</summary>
        /// <param name="link">The linkset entry.</param>
        /// <param name="member">The member name.</param>
        /// <param name="href">The link, or null to leave the member out.</param>
        private static void AddHref(JsonObject link, string member, string? href)
        {
            if (href != null)
            {
                link[member] = HrefArray(href);
            }
        }

        /// <summary>Checks the anchor of one linkset entry, which RFC 9727 section 4 makes an https URL.</summary>
        /// <param name="report">The report to fill.</param>
        /// <param name="link">The linkset entry.</param>
        private static void CheckAnchor(SeoReport report, JsonElement link)
        {
            JsonElement anchor;
            if (link.ValueKind == JsonValueKind.Object && link.TryGetProperty("anchor", out anchor)
                && anchor.ValueKind == JsonValueKind.String)
            {
                string? value = anchor.GetString();
                if (value != null && !value.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    report.Add(InsecureHref("anchor", value));
                }
            }
        }

        /// <summary>Checks one optional member of a linkset entry, whose href values must be https.</summary>
        /// <param name="report">The report to fill.</param>
        /// <param name="link">The linkset entry.</param>
        /// <param name="member">The member name.</param>
        private static void CheckLinks(SeoReport report, JsonElement link, string member)
        {
            JsonElement links;
            if (link.ValueKind != JsonValueKind.Object || !link.TryGetProperty(member, out links)
                || links.ValueKind != JsonValueKind.Array)
            {
                return;
            }

            foreach (JsonElement entry in links.EnumerateArray())
            {
                JsonElement href;
                if (entry.ValueKind == JsonValueKind.Object && entry.TryGetProperty("href", out href)
                    && href.ValueKind == JsonValueKind.String)
                {
                    string? value = href.GetString();
                    if (value != null && !value.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                    {
                        report.Add(InsecureHref(member, value));
                    }
                }
            }
        }

        /// <summary>Makes one <c>{"href": value}</c> member for the JSON document.</summary>
        /// <param name="href">The link.</param>
        /// <returns>The array holding the one link.</returns>
        private static JsonArray HrefArray(string href)
        {
            JsonArray array = new JsonArray();
            JsonObject item = new JsonObject();
            item["href"] = href;
            array.Add(item);
            return array;
        }

        /// <summary>Makes the finding for a link that is not https.</summary>
        /// <param name="member">The member name.</param>
        /// <param name="value">The link.</param>
        /// <returns>The finding.</returns>
        private static SeoFinding InsecureHref(string member, string value)
        {
            return new SeoFinding(
                "wellknown.api-catalog.insecure-href",
                SeoSeverity.Error,
                "An api-catalog " + member + " href must be https, but it is '" + value + "'.",
                WellKnownPaths.ApiCatalog);
        }

        /// <summary>
        /// Reads a document without throwing: a parser failure travels in the result, so the caller reports it as a
        /// finding, as a reader of someone else's file must keep going.
        /// </summary>
        /// <param name="json">The document text.</param>
        /// <returns>The outcome: the document, or the parser's message.</returns>
        private static JsonParse ParseJson(string json)
        {
            JsonParse parse = new JsonParse();
            try
            {
                parse.document = JsonDocument.Parse(json);
            }
            catch (JsonException exception)
            {
                LogMessage.Warning("The api-catalog document is not valid JSON, so it is reported as a finding.", exception);
                parse.message = exception.Message;
            }

            return parse;
        }
    }
}
