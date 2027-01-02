// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace AnointedAutomation.SEO.JsonLd
{

    /// <summary>Shared checks used by the builders; not part of the public API.</summary>
    internal static class JsonLdRules
    {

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

        internal static void CheckUrl(SeoReport report, string code, string? value, string property, SeoSeverity severity)
        {
            if (string.IsNullOrWhiteSpace(value) || IsAbsoluteHttpUrl(value))
            {
                return;
            }
            report.Add(new SeoFinding(code, severity, property + " should be an absolute http(s) URL.", value));
        }
        internal static bool IsAbsoluteHttpUrl(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }
            return Uri.TryCreate(value, UriKind.Absolute, out Uri? parsed)
                && (string.Equals(parsed.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal) || string.Equals(parsed.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal));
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
    }
}
