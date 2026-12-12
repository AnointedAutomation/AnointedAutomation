// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.A11yAudit.Axe
{
    /// <summary>
    /// Reads the JSON that axe-core writes and turns each violation node into a finding, so the rendered-only checks a
    /// person runs in a browser land in the same report as the native rules. The kit reads the JSON text only; it never
    /// ships axe-core, so this MIT package carries no MPL-2.0 file.
    /// </summary>
    public static class AxeReportImporter
    {
        /// <summary>The longest axe failure summary kept in a message.</summary>
        private const int MaxSummaryLength = 300;

        /// <summary>Imports the violations of an axe-core JSON report.</summary>
        /// <param name="json">The report text.</param>
        /// <param name="pageUrl">The absolute URL of the page the report was run on.</param>
        /// <returns>One finding per violation node, in report order. Empty when axe found nothing.</returns>
        /// <exception cref="ArgumentException">
        /// The JSON is blank, the page URL is blank, or the JSON is not an axe-core report.
        /// </exception>
        public static IReadOnlyList<A11yFinding> Import(string json, string pageUrl)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ArgumentException("An axe import needs the report text.", nameof(json));
            }
            if (string.IsNullOrWhiteSpace(pageUrl))
            {
                throw new ArgumentException("An axe import needs the page URL the report was run on.", nameof(pageUrl));
            }

            JsonDocument document;
            try
            {
                document = JsonDocument.Parse(json);
            }
            catch (JsonException exception)
            {
                LogMessage.Warning("AxeReportImporter.Import: the axe report for " + pageUrl + " is not JSON, so the import stops.", exception);
                throw new ArgumentException("The axe report is not valid JSON: " + exception.Message, nameof(json), exception);
            }

            using (document)
            {
                if (document.RootElement.ValueKind != JsonValueKind.Object
                    || !document.RootElement.TryGetProperty("violations", out JsonElement violations)
                    || violations.ValueKind != JsonValueKind.Array)
                {
                    throw new ArgumentException("The JSON is not an axe-core report: it has no violations array.", nameof(json));
                }

                List<A11yFinding> findings = new List<A11yFinding>();
                foreach (JsonElement violation in violations.EnumerateArray())
                {
                    string? id = ReadString(violation, "id");
                    if (string.IsNullOrWhiteSpace(id))
                    {
                        throw new ArgumentException("An axe violation has no rule id.", nameof(json));
                    }

                    A11yImpact impact = ParseImpact(ReadString(violation, "impact"));
                    string? help = ReadString(violation, "help");
                    if (string.IsNullOrWhiteSpace(help))
                    {
                        help = ReadString(violation, "description");
                    }
                    if (string.IsNullOrWhiteSpace(help))
                    {
                        throw new ArgumentException("The axe violation '" + id + "' has no help text.", nameof(json));
                    }

                    if (!violation.TryGetProperty("nodes", out JsonElement nodes) || nodes.ValueKind != JsonValueKind.Array)
                    {
                        continue;
                    }

                    foreach (JsonElement node in nodes.EnumerateArray())
                    {
                        string? path = ReadTarget(node);
                        if (string.IsNullOrWhiteSpace(path))
                        {
                            throw new ArgumentException("An axe node of '" + id + "' has no target element.", nameof(json));
                        }

                        string? snippet = ReadString(node, "html");
                        if (string.IsNullOrWhiteSpace(snippet))
                        {
                            snippet = "<" + id + ">";
                        }
                        string summary = FirstLine(ReadString(node, "failureSummary"));
                        string message = summary.Length == 0 ? help : help + " " + summary;

                        findings.Add(new A11yFinding(
                            id,
                            A11yStatus.Failed,
                            impact,
                            pageUrl,
                            path,
                            snippet,
                            message,
                            ReadPosition(node, "line", 1),
                            ReadPosition(node, "column", 1),
                            A11ySource.Axe));
                    }
                }

                return findings.AsReadOnly();
            }
        }

        /// <summary>
        /// Merges the imported findings into the native ones: a finding both stacks report on the same element becomes
        /// one finding with <see cref="A11ySource.Both"/>, so the report never lists one problem twice.
        /// </summary>
        /// <param name="native">The findings of the native rules of one page. Not null.</param>
        /// <param name="imported">The findings imported from axe for the same page. Not null.</param>
        /// <returns>The merged findings, native order first, then the imported ones.</returns>
        /// <exception cref="ArgumentNullException">A list is null.</exception>
        public static IReadOnlyList<A11yFinding> Merge(IReadOnlyList<A11yFinding> native, IReadOnlyList<A11yFinding> imported)
        {
            if (native == null)
            {
                throw new ArgumentNullException(nameof(native));
            }
            if (imported == null)
            {
                throw new ArgumentNullException(nameof(imported));
            }

            Dictionary<string, int> indexes = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < native.Count; i++)
            {
                indexes[Key(native[i])] = i;
            }

            List<A11yFinding> merged = new List<A11yFinding>(native);
            for (int i = 0; i < imported.Count; i++)
            {
                A11yFinding finding = imported[i];
                int index;
                if (!indexes.TryGetValue(Key(finding), out index))
                {
                    merged.Add(finding);
                    continue;
                }

                A11yFinding existing = merged[index];
                merged[index] = new A11yFinding(
                    existing.RuleId,
                    existing.status,
                    existing.impact,
                    existing.PageUrl,
                    existing.Path,
                    existing.Snippet,
                    existing.Message,
                    existing.line,
                    existing.column,
                    A11ySource.Both);
            }

            return merged.AsReadOnly();
        }

        /// <summary>The identity of one problem: the rule and the element it was found on.</summary>
        /// <param name="finding">The finding.</param>
        /// <returns>The key.</returns>
        private static string Key(A11yFinding finding)
        {
            return finding.RuleId + "|" + finding.Path;
        }

        /// <summary>Maps an axe impact to the kit's impact.</summary>
        /// <param name="impact">critical, serious, moderate or minor, or null.</param>
        /// <returns>The impact; an unknown or missing impact is <see cref="A11yImpact.Serious"/>.</returns>
        private static A11yImpact ParseImpact(string? impact)
        {
            if (impact == null)
            {
                return A11yImpact.Serious;
            }

            switch (impact.Trim().ToLowerInvariant())
            {
                case "critical":
                    return A11yImpact.Critical;
                case "serious":
                    return A11yImpact.Serious;
                case "moderate":
                    return A11yImpact.Moderate;
                case "minor":
                    return A11yImpact.Minor;
                default:
                    return A11yImpact.Serious;
            }
        }

        /// <summary>Reads the first target of a node, for example the selector axe found.</summary>
        /// <param name="node">The node object.</param>
        /// <returns>The target text, or null.</returns>
        private static string? ReadTarget(JsonElement node)
        {
            if (!node.TryGetProperty("target", out JsonElement target) || target.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            List<string> parts = new List<string>();
            foreach (JsonElement part in target.EnumerateArray())
            {
                if (part.ValueKind == JsonValueKind.String)
                {
                    string? text = part.GetString();
                    if (text != null)
                    {
                        parts.Add(text);
                    }
                }
            }

            return parts.Count == 0 ? null : string.Join(" > ", parts);
        }

        /// <summary>Reads a string property, or null when it is missing or not a string.</summary>
        /// <param name="element">The object to read.</param>
        /// <param name="name">The property name.</param>
        /// <returns>The value, or null.</returns>
        private static string? ReadString(JsonElement element, string name)
        {
            if (!element.TryGetProperty(name, out JsonElement value) || value.ValueKind != JsonValueKind.String)
            {
                return null;
            }

            return value.GetString();
        }

        /// <summary>Reads a 1-based position, falling back to the given value when axe did not send it.</summary>
        /// <param name="element">The object to read.</param>
        /// <param name="name">The property name.</param>
        /// <param name="fallback">The value to use when it is missing.</param>
        /// <returns>The position, at least 1.</returns>
        private static int ReadPosition(JsonElement element, string name, int fallback)
        {
            if (!element.TryGetProperty(name, out JsonElement value) || value.ValueKind != JsonValueKind.Number)
            {
                return fallback;
            }

            int number;
            return value.TryGetInt32(out number) && number >= 1 ? number : fallback;
        }

        /// <summary>Reads the first line of a failure summary, cut to a readable length.</summary>
        /// <param name="summary">The summary, or null.</param>
        /// <returns>The first line, or an empty string.</returns>
        private static string FirstLine(string? summary)
        {
            if (summary == null)
            {
                return string.Empty;
            }

            string text = summary.Trim();
            int lineBreak = text.IndexOfAny(new[] { '\r', '\n' });
            if (lineBreak >= 0)
            {
                text = text.Substring(0, lineBreak).Trim();
            }

            return text.Length <= MaxSummaryLength ? text : text.Substring(0, MaxSummaryLength);
        }
    }
}
