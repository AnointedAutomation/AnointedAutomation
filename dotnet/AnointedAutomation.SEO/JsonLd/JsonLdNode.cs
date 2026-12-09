// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace AnointedAutomation.SEO.JsonLd
{
    /// <summary>
    /// Base class for a schema.org JSON-LD node. It writes <c>@context</c> and <c>@type</c>, renders the node as raw
    /// JSON or inside a script tag, and validates it against the Google rich result requirements for its type.
    /// </summary>
    public abstract class JsonLdNode
    {
        /// <summary>Creates a node of a schema.org type.</summary>
        /// <param name="type">The schema.org type name, for example <c>Product</c>. Not null or empty.</param>
        /// <exception cref="ArgumentException"><paramref name="type"/> is null or whitespace.</exception>
        protected JsonLdNode(string type)
        {
            if (string.IsNullOrWhiteSpace(type))
            {
                throw new ArgumentException("A JSON-LD node needs a schema.org type.", nameof(type));
            }
            Type = type;
        }

        /// <summary>The schema.org type name, for example <c>Product</c>.</summary>
        public string Type { get; }

        /// <summary>Renders the node as raw JSON, including <c>@context</c> and <c>@type</c>.</summary>
        /// <returns>A single-line JSON object.</returns>
        public string ToJson()
        {
            JsonObject node = new JsonObject
            {
                ["@context"] = "https://schema.org",
                ["@type"] = Type
            };
            WriteProperties(node);
            return node.ToJsonString();
        }

        /// <summary>
        /// Renders the node inside a <c>&lt;script type="application/ld+json"&gt;</c> tag, with the JSON on its own
        /// line. The serializer escapes HTML characters, so a value can never close the tag early.
        /// </summary>
        /// <returns>The script tag markup.</returns>
        public string ToScriptTag()
        {
            return "<script type=\"application/ld+json\">\n" + ToJson() + "\n</script>";
        }

        /// <summary>Validates the node against the Google rich result requirements for its type.</summary>
        /// <returns>A report; errors mark required properties, warnings mark recommended ones.</returns>
        public SeoReport Validate()
        {
            SeoReport report = new SeoReport();
            ValidateCore(report);
            return report;
        }

        /// <summary>Writes the node's members, without <c>@context</c> and <c>@type</c>.</summary>
        /// <param name="properties">The JSON object to fill.</param>
        protected abstract void WriteProperties(JsonObject properties);

        /// <summary>Adds the type's findings to a report.</summary>
        /// <param name="report">The report to fill.</param>
        protected virtual void ValidateCore(SeoReport report)
        {
        }

        /// <summary>Writes this node as a nested member of another node: <c>@type</c> plus its properties.</summary>
        /// <param name="target">The JSON object to fill.</param>
        internal void WriteNested(JsonObject target)
        {
            target["@type"] = Type;
            WriteProperties(target);
        }
    }

    /// <summary>Shared checks used by the builders; not part of the public API.</summary>
    internal static class JsonLdRules
    {
        internal static bool IsAbsoluteHttpUrl(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }
            return Uri.TryCreate(value, UriKind.Absolute, out Uri? parsed)
                && (string.Equals(parsed.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal) || string.Equals(parsed.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal));
        }

        internal static void CheckUrl(SeoReport report, string code, string? value, string property, SeoSeverity severity)
        {
            if (string.IsNullOrWhiteSpace(value) || IsAbsoluteHttpUrl(value))
            {
                return;
            }
            report.Add(new SeoFinding(code, severity, property + " should be an absolute http(s) URL.", value));
        }

        internal static void CheckImageList(SeoReport report, string code, IReadOnlyList<string>? values, string property)
        {
            if (values == null)
            {
                return;
            }
            for (int i = 0; i < values.Count; i++)
            {
                CheckUrl(report, code, values[i], property + "[" + i + "]", SeoSeverity.Warning);
            }
        }

        internal static void Put(JsonObject target, string name, string? value)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                target[name] = value;
            }
        }

        internal static void PutList(JsonObject target, string name, IReadOnlyList<string>? values)
        {
            if (values == null || values.Count == 0)
            {
                return;
            }
            JsonArray array = new JsonArray();
            for (int i = 0; i < values.Count; i++)
            {
                array.Add(values[i]);
            }
            target[name] = array;
        }

        internal static void CheckIsoDate(SeoReport report, string code, DateTimeOffset? value, string property)
        {
            if (value == null)
            {
                return;
            }
            if (value.Value.Year < 1900 || value.Value.Year > 2200)
            {
                report.Add(new SeoFinding(code, SeoSeverity.Warning, property + " is outside the plausible range (1900-2200).", property));
            }
        }
    }
}
