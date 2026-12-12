// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace AnointedAutomation.AdGrantsCompliance.Reporting
{
    /// <summary>
    /// The findings a person has already seen, so a monthly check reports only what is new. A baseline is a JSON object
    /// that holds one <c>fingerprints</c> array; a fingerprint is the rule id and the subject of a finding, so a
    /// baseline keeps working when a message changes and a fixed problem leaves the report. Writing a baseline takes the
    /// error and warning findings of a report, sorted ordinally, so two runs write the same bytes.
    /// </summary>
    public sealed class Baseline
    {
        private readonly HashSet<string> _fingerprints;

        /// <summary>Creates a baseline from a fingerprint set.</summary>
        /// <param name="fingerprints">The fingerprints. Not null.</param>
        private Baseline(HashSet<string> fingerprints)
        {
            _fingerprints = fingerprints;
        }

        /// <summary>The number of fingerprints in the baseline.</summary>
        public int Count { get { return _fingerprints.Count; } }

        /// <summary>Reads a baseline from its JSON text.</summary>
        /// <param name="json">The baseline JSON. Not null or blank.</param>
        /// <returns>The baseline.</returns>
        /// <exception cref="ArgumentNullException">The text is null.</exception>
        /// <exception cref="ArgumentException">The text is blank, is not valid JSON, or has no <c>fingerprints</c> array.</exception>
        public static Baseline Parse(string json)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ArgumentException("A baseline needs JSON text.", nameof(json));
            }

            JsonDocument document;
            try
            {
                document = JsonDocument.Parse(json);
            }
            catch (JsonException exception)
            {
                throw new ArgumentException("A baseline file is not valid JSON: " + exception.Message, nameof(json), exception);
            }

            using (document)
            {
                JsonElement root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object)
                {
                    throw new ArgumentException("A baseline is a JSON object with a fingerprints array.", nameof(json));
                }

                JsonElement fingerprints;
                if (!root.TryGetProperty("fingerprints", out fingerprints)
                    || fingerprints.ValueKind != JsonValueKind.Array)
                {
                    throw new ArgumentException("A baseline needs a fingerprints array.", nameof(json));
                }

                HashSet<string> set = new HashSet<string>(StringComparer.Ordinal);
                foreach (JsonElement item in fingerprints.EnumerateArray())
                {
                    if (item.ValueKind != JsonValueKind.String)
                    {
                        throw new ArgumentException("Every fingerprint of a baseline is a string.", nameof(json));
                    }

                    string? value = item.GetString();
                    if (value == null)
                    {
                        throw new ArgumentException("Every fingerprint of a baseline is a string.", nameof(json));
                    }

                    set.Add(value);
                }

                return new Baseline(set);
            }
        }

        /// <summary>Writes the error and warning findings of a report as baseline JSON.</summary>
        /// <param name="report">The report. Not null.</param>
        /// <returns>The JSON text, with the fingerprints sorted ordinally and one trailing newline.</returns>
        /// <exception cref="ArgumentNullException">The report is null.</exception>
        public static string Write(ComplianceReport report)
        {
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }

            List<string> fingerprints = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < report.Findings.Count; i++)
            {
                AdGrantsFinding finding = report.Findings[i];
                if (finding.severity != AdGrantSeverity.Error && finding.severity != AdGrantSeverity.Warning)
                {
                    continue;
                }
                if (seen.Add(FingerprintOf(finding)))
                {
                    fingerprints.Add(FingerprintOf(finding));
                }
            }

            fingerprints.Sort(StringComparer.Ordinal);

            JsonWriterOptions options = new JsonWriterOptions
            {
                Indented = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
                NewLine = "\n",
            };
            using (MemoryStream stream = new MemoryStream())
            {
                using (Utf8JsonWriter writer = new Utf8JsonWriter(stream, options))
                {
                    writer.WriteStartObject();
                    writer.WriteStartArray("fingerprints");
                    for (int i = 0; i < fingerprints.Count; i++)
                    {
                        writer.WriteStringValue(fingerprints[i]);
                    }
                    writer.WriteEndArray();
                    writer.WriteEndObject();
                }

                return Encoding.UTF8.GetString(stream.ToArray()) + "\n";
            }
        }

        /// <summary>Removes the findings a baseline lists.</summary>
        /// <param name="report">The report. Not null.</param>
        /// <param name="suppressed">The number of findings the baseline removed.</param>
        /// <returns>The report without the known findings, in the same order.</returns>
        /// <exception cref="ArgumentNullException">The report is null.</exception>
        public ComplianceReport Apply(ComplianceReport report, out int suppressed)
        {
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }

            List<AdGrantsFinding> kept = new List<AdGrantsFinding>();
            int removed = 0;
            for (int i = 0; i < report.Findings.Count; i++)
            {
                AdGrantsFinding finding = report.Findings[i];
                if (_fingerprints.Contains(FingerprintOf(finding)))
                {
                    removed++;
                    continue;
                }

                kept.Add(finding);
            }

            suppressed = removed;
            return new ComplianceReport(kept.AsReadOnly());
        }

        /// <summary>
        /// Builds the fingerprint of a finding: its rule id and its subject, or <c>account</c> when it concerns the whole
        /// account. Two runs give the same fingerprint for the same problem.
        /// </summary>
        /// <param name="finding">The finding. Not null.</param>
        /// <returns>The fingerprint.</returns>
        /// <exception cref="ArgumentNullException">The finding is null.</exception>
        internal static string FingerprintOf(AdGrantsFinding finding)
        {
            if (finding == null)
            {
                throw new ArgumentNullException(nameof(finding));
            }

            string subject = "account";
            if (finding.Subject != null)
            {
                subject = finding.Subject;
            }

            return finding.RuleId + "|" + subject;
        }
    }
}
