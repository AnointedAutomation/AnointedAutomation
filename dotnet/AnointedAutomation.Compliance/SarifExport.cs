// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// Writes a <see cref="ComplianceRun"/> as a SARIF 2.1.0 log, so its findings can be uploaded to code scanning.
    /// The driver version is omitted when the run carries none, and a finding with no rule id or an undefined severity
    /// is refused by the validation that runs before anything is written.
    /// </summary>
    public static class SarifExport
    {
        /// <summary>
        /// The schema every SARIF 2.1.0 log names.
        /// </summary>
        private const string SchemaUrl = "https://json.schemastore.org/sarif-2.1.0.json";

        /// <summary>
        /// The driver name reported in the log.
        /// </summary>
        private const string DriverName = "AnointedAutomation.Compliance";

        /// <summary>
        /// The information address reported in the log.
        /// </summary>
        private const string InformationUri = "https://github.com/AnointedAutomation/AnointedAutomation";

        /// <summary>
        /// Validates a run and writes it as a SARIF 2.1.0 log.
        /// </summary>
        /// <param name="run">The run to write.</param>
        /// <returns>The SARIF 2.1.0 log as indented JSON.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="run"/> is null.</exception>
        /// <exception cref="InvalidOperationException">
        /// The run is not consistent, or a finding has no rule id, or a finding carries a severity that
        /// <see cref="FindingSeverity"/> does not define (all reported by the run validation before anything is
        /// written; <see cref="MapLevel"/> keeps a guard for the last that validation makes unreachable).
        /// </exception>
        public static string ToSarif(ComplianceRun run)
        {
            if (run == null)
            {
                throw new ArgumentNullException(nameof(run));
            }

            run.Validate();

            JArray rules = new JArray();
            JArray results = new JArray();
            HashSet<string> seenRuleIds = new HashSet<string>(StringComparer.Ordinal);

            foreach (ControlResult control in run.Controls)
            {
                foreach (Finding finding in control.Findings)
                {
                    if (seenRuleIds.Add(finding.RuleId))
                    {
                        rules.Add(new JObject
                        {
                            ["id"] = finding.RuleId,
                            ["name"] = finding.RuleId,
                            ["shortDescription"] = new JObject
                            {
                                ["text"] = finding.RuleId
                            }
                        });
                    }

                    results.Add(BuildResult(run, control, finding));
                }
            }

            JObject driver = new JObject
            {
                ["name"] = DriverName
            };

            if (!string.IsNullOrEmpty(run.ToolVersion))
            {
                driver["version"] = run.ToolVersion;
            }

            driver["informationUri"] = InformationUri;
            driver["rules"] = rules;

            JObject log = new JObject
            {
                ["version"] = "2.1.0",
                ["$schema"] = SchemaUrl,
                ["runs"] = new JArray
                {
                    new JObject
                    {
                        ["tool"] = new JObject
                        {
                            ["driver"] = driver
                        },
                        ["results"] = results
                    }
                }
            };

            return log.ToString(Formatting.Indented);
        }

        /// <summary>
        /// Builds one SARIF result for a finding.
        /// </summary>
        /// <param name="run">The run that owns the finding.</param>
        /// <param name="control">The control that owns the finding.</param>
        /// <param name="finding">The finding to turn into a result.</param>
        /// <returns>The result object.</returns>
        private static JObject BuildResult(ComplianceRun run, ControlResult control, Finding finding)
        {
            JObject result = new JObject
            {
                ["ruleId"] = finding.RuleId,
                ["level"] = MapLevel(finding.severity, finding.RuleId),
                ["message"] = new JObject
                {
                    ["text"] = finding.Message
                },
                ["properties"] = new JObject
                {
                    ["controlId"] = control.ControlId,
                    ["remediation"] = finding.Remediation
                }
            };

            if (!string.IsNullOrEmpty(finding.FilePath))
            {
                JObject physicalLocation = new JObject
                {
                    ["artifactLocation"] = new JObject
                    {
                        ["uri"] = RelativeUri(run.RootPath, finding.FilePath)
                    }
                };

                if (finding.line > 0)
                {
                    physicalLocation["region"] = new JObject
                    {
                        ["startLine"] = finding.line
                    };
                }

                result["locations"] = new JArray
                {
                    new JObject
                    {
                        ["physicalLocation"] = physicalLocation
                    }
                };
            }

            return result;
        }

        /// <summary>
        /// Maps a severity to the SARIF level.
        /// </summary>
        /// <param name="severity">The severity to map.</param>
        /// <param name="ruleId">The id of the rule that produced the finding.</param>
        /// <returns>The SARIF level.</returns>
        /// <exception cref="InvalidOperationException">The severity is not defined by <see cref="FindingSeverity"/>.</exception>
        private static string MapLevel(FindingSeverity severity, string ruleId)
        {
            switch (severity)
            {
                case FindingSeverity.Critical:
                case FindingSeverity.High:
                    return "error";
                case FindingSeverity.Medium:
                    return "warning";
                case FindingSeverity.Low:
                    return "note";
                default:
                    throw new InvalidOperationException($"Finding {ruleId} has an undefined severity {severity}.");
            }
        }

        /// <summary>
        /// Turns a file path into a valid URI reference, relative to the run root when it sits under it, with each
        /// segment escaped.
        /// </summary>
        /// <param name="rootPath">The repository root the run inspected.</param>
        /// <param name="filePath">The path of the file.</param>
        /// <returns>The uri to report.</returns>
        private static string RelativeUri(string rootPath, string filePath)
        {
            string normalized = filePath.Replace('\\', '/');

            if (!string.IsNullOrEmpty(rootPath))
            {
                string root = rootPath.Replace('\\', '/').TrimEnd('/');
                string prefix = root + "/";
                if (normalized.StartsWith(prefix, StringComparison.Ordinal))
                {
                    return EncodeSegments(normalized.Substring(prefix.Length));
                }
            }

            if (IsAbsoluteOrDrivePath(normalized))
            {
                // An absolute path has no meaningful relative form; emit it as a file URI so the uri stays a valid reference.
                return new Uri(normalized).AbsoluteUri;
            }

            return EncodeSegments(normalized);
        }

        /// <summary>
        /// Percent-encodes each forward-slash separated segment of a relative path, so the result is a valid URI reference.
        /// </summary>
        private static string EncodeSegments(string relativePath)
        {
            string[] segments = relativePath.Split('/');
            for (int index = 0; index < segments.Length; index++)
            {
                segments[index] = Uri.EscapeDataString(segments[index]);
            }
            return string.Join("/", segments);
        }

        /// <summary>
        /// True when the path is rooted on this platform or carries a Windows drive letter (which is not rooted on Linux).
        /// </summary>
        private static bool IsAbsoluteOrDrivePath(string normalizedPath)
        {
            if (Path.IsPathRooted(normalizedPath))
            {
                return true;
            }
            return normalizedPath.Length >= 2 && char.IsLetter(normalizedPath[0]) && normalizedPath[1] == ':';
        }
    }
}
