// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Text.Json;

namespace AnointedAutomation.A11yAudit.Report
{
    /// <summary>
    /// Writes a run as JSON in the shape the npm kit writes, so a pipeline can compare the two stacks or store one run
    /// and diff it against the next. The keys and their order are fixed; the values are the enums as lower-case words.
    /// </summary>
    public static class A11yJsonReport
    {
        /// <summary>Writes a run as JSON.</summary>
        /// <param name="site">The run to write. Not null.</param>
        /// <returns>The JSON text.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="site"/> is null.</exception>
        public static string Write(A11ySiteResult site)
        {
            if (site == null)
            {
                throw new ArgumentNullException(nameof(site));
            }

            using (MemoryStream stream = new MemoryStream())
            {
                using (Utf8JsonWriter json = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
                {
                    json.WriteStartObject();
                    json.WriteString("siteUrl", site.SiteUrl);
                    json.WriteNumber("pagesAudited", site.pagesAudited);
                    json.WriteNumber("pagesFailed", site.pagesFailed);
                    json.WriteNumber("pagesSkippedByCap", site.pagesSkippedByCap);
                    json.WriteNumber("pagesSkippedByRobots", site.pagesSkippedByRobots);
                    json.WriteNumber("needsReviewCount", site.needsReviewCount);

                    json.WriteStartObject("failedByImpact");
                    json.WriteNumber("critical", Count(site, A11yImpact.Critical));
                    json.WriteNumber("serious", Count(site, A11yImpact.Serious));
                    json.WriteNumber("moderate", Count(site, A11yImpact.Moderate));
                    json.WriteNumber("minor", Count(site, A11yImpact.Minor));
                    json.WriteEndObject();

                    json.WriteStartArray("topRules");
                    for (int i = 0; i < site.TopRules.Count; i++)
                    {
                        json.WriteStartObject();
                        json.WriteString("ruleId", site.TopRules[i].RuleId);
                        json.WriteNumber("count", site.TopRules[i].count);
                        json.WriteEndObject();
                    }
                    json.WriteEndArray();

                    json.WriteStartArray("worstPages");
                    for (int i = 0; i < site.WorstPages.Count; i++)
                    {
                        json.WriteStartObject();
                        json.WriteString("url", site.WorstPages[i].Url);
                        json.WriteNumber("count", site.WorstPages[i].count);
                        json.WriteEndObject();
                    }
                    json.WriteEndArray();

                    json.WriteStartArray("pages");
                    for (int i = 0; i < site.Pages.Count; i++)
                    {
                        WritePage(json, site.Pages[i]);
                    }
                    json.WriteEndArray();

                    json.WriteStartArray("siteFindings");
                    for (int i = 0; i < site.SiteFindings.Count; i++)
                    {
                        WriteFinding(json, site.SiteFindings[i]);
                    }
                    json.WriteEndArray();

                    json.WriteEndObject();
                }

                return System.Text.Encoding.UTF8.GetString(stream.ToArray());
            }
        }

        /// <summary>Writes one page.</summary>
        /// <param name="json">The writer.</param>
        /// <param name="page">The page to write.</param>
        private static void WritePage(Utf8JsonWriter json, A11yPageResult page)
        {
            json.WriteStartObject();
            json.WriteString("url", page.Url);
            WriteNullableString(json, "finalUrl", page.FinalUrl);
            if (page.statusCode == null)
            {
                json.WriteNull("statusCode");
            }
            else
            {
                json.WriteNumber("statusCode", page.statusCode.Value);
            }
            WriteNullableString(json, "contentType", page.ContentType);
            json.WriteNumber("bytesRead", page.bytesRead);
            json.WriteBoolean("truncated", page.truncated);
            WriteNullableString(json, "failure", page.Failure);

            json.WriteStartArray("findings");
            for (int i = 0; i < page.Findings.Count; i++)
            {
                WriteFinding(json, page.Findings[i]);
            }
            json.WriteEndArray();

            json.WriteEndObject();
        }

        /// <summary>Writes one finding.</summary>
        /// <param name="json">The writer.</param>
        /// <param name="finding">The finding to write.</param>
        private static void WriteFinding(Utf8JsonWriter json, A11yFinding finding)
        {
            json.WriteStartObject();
            json.WriteString("ruleId", finding.RuleId);
            json.WriteString("status", finding.status == A11yStatus.NeedsReview ? "needsReview" : "failed");
            json.WriteString("impact", finding.impact.ToString().ToLowerInvariant());
            json.WriteString("pageUrl", finding.PageUrl);
            json.WriteString("path", finding.Path);
            json.WriteString("snippet", finding.Snippet);
            json.WriteString("message", finding.Message);
            json.WriteNumber("line", finding.line);
            json.WriteNumber("column", finding.column);
            json.WriteString("source", finding.source.ToString().ToLowerInvariant());
            json.WriteEndObject();
        }

        /// <summary>Writes a property that may be null.</summary>
        /// <param name="json">The writer.</param>
        /// <param name="name">The property name.</param>
        /// <param name="value">The value, or null.</param>
        private static void WriteNullableString(Utf8JsonWriter json, string name, string? value)
        {
            if (value == null)
            {
                json.WriteNull(name);
                return;
            }

            json.WriteString(name, value);
        }

        /// <summary>Counts the failed findings with one impact.</summary>
        /// <param name="site">The run to read.</param>
        /// <param name="impact">The impact to count.</param>
        /// <returns>The count, or 0 when there is none.</returns>
        private static int Count(A11ySiteResult site, A11yImpact impact)
        {
            int count;
            return site.FailedByImpact.TryGetValue(impact, out count) ? count : 0;
        }
    }
}
