// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AnointedAutomation.Analyzers.Cli
{
    /// <summary>
    /// One analyzer finding. The path is relative to the solution or project directory so a baseline and a report
    /// stay stable when the tool is run from another working directory.
    /// </summary>
    internal sealed class Finding
    {
        /// <summary>
        /// The one-based column, or zero when the diagnostic has no location.
        /// </summary>
        public int Column { get; set; }

        /// <summary>
        /// The one-based line, or zero when the diagnostic has no location.
        /// </summary>
        public int Line { get; set; }

        /// <summary>
        /// The diagnostic message.
        /// </summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// The repo-relative path of the file.
        /// </summary>
        public string Path { get; set; } = string.Empty;

        /// <summary>
        /// The diagnostic id, such as AA0001.
        /// </summary>
        public string RuleId { get; set; } = string.Empty;

        /// <summary>
        /// The diagnostic severity in lower case: warning, error, info or hidden.
        /// </summary>
        public string Severity { get; set; } = string.Empty;
    }

    /// <summary>
    /// A project that did not produce a compilation and was skipped. The CLI logs it and, when every project is
    /// skipped, exits with the loading failure code.
    /// </summary>
    internal sealed class SkippedProject
    {
        /// <summary>
        /// The MSBuild or compilation failure message.
        /// </summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// The project path.
        /// </summary>
        public string Path { get; set; } = string.Empty;
    }

    /// <summary>
    /// The result of running the rules over a solution or project.
    /// </summary>
    internal sealed class AnalyzeResult
    {
        /// <summary>
        /// Whether every C# project produced a compilation. False when the run had no C# project or every project
        /// failed to load.
        /// </summary>
        public bool AllProjectsLoaded { get; set; }

        /// <summary>
        /// The findings after the CLI's rule, severity, generated-code and exclude filters.
        /// </summary>
        public List<Finding> Findings { get; set; } = new List<Finding>();

        /// <summary>
        /// The number of C# projects that produced a compilation.
        /// </summary>
        public int LoadedProjectCount { get; set; }

        /// <summary>
        /// The error from opening the solution or project, or null when it opened. The CLI exits with the loading
        /// failure code when this is set or when no project produced a compilation.
        /// </summary>
        public string? LoadError { get; set; }

        /// <summary>
        /// The projects that were skipped because they did not load.
        /// </summary>
        public List<SkippedProject> SkippedProjects { get; set; } = new List<SkippedProject>();

        /// <summary>
        /// The number of C# projects in the solution or project.
        /// </summary>
        public int TotalProjectCount { get; set; }
    }

    /// <summary>
    /// One entry in a baseline: the rule, the repo-relative path and the message, without the line or column so an
    /// edit that shifts a finding does not churn the baseline.
    /// </summary>
    internal sealed class BaselineFinding
    {
        /// <summary>
        /// The diagnostic message.
        /// </summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// The repo-relative path.
        /// </summary>
        public string Path { get; set; } = string.Empty;

        /// <summary>
        /// The rule id.
        /// </summary>
        public string RuleId { get; set; } = string.Empty;
    }

    /// <summary>
    /// The set of findings that were already known when the baseline was taken.
    /// </summary>
    internal sealed class AnalyzeBaseline
    {
        /// <summary>
        /// The known findings. A baseline without this list is refused rather than read as an empty backlog.
        /// </summary>
        public List<BaselineFinding> Findings { get; set; } = new List<BaselineFinding>();

        /// <summary>
        /// When the baseline was written.
        /// </summary>
        public DateTimeOffset GeneratedAt { get; set; }

        /// <summary>
        /// The JSON options for a baseline: indented and camel-cased so the file diffs cleanly.
        /// </summary>
        public static JsonSerializerOptions SerializerOptions { get; } = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        /// <summary>
        /// The tool version that wrote the baseline. Informational; a baseline is valid across tool versions.
        /// </summary>
        public string ToolVersion { get; set; } = string.Empty;

        /// <summary>
        /// Whether the baseline already holds this finding. The line and column are deliberately not part of the
        /// key, so moving a finding does not make it new.
        /// </summary>
        /// <param name="finding">The finding to look for.</param>
        /// <returns>True when the baseline holds the same rule, path and message.</returns>
        public bool Contains(Finding finding)
        {
            return Findings.Any(known =>
                string.Equals(known.RuleId, finding.RuleId, StringComparison.Ordinal)
                && string.Equals(known.Path, finding.Path, StringComparison.Ordinal)
                && string.Equals(known.Message, finding.Message, StringComparison.Ordinal));
        }

        /// <summary>
        /// Loads a baseline from a file.
        /// </summary>
        /// <param name="path">The baseline path.</param>
        /// <returns>The baseline.</returns>
        /// <exception cref="InvalidOperationException">The file is not a baseline or has no findings list.</exception>
        public static AnalyzeBaseline Load(string path)
        {
            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }

            AnalyzeBaseline? baseline;
            try
            {
                baseline = JsonSerializer.Deserialize<AnalyzeBaseline>(File.ReadAllText(path), SerializerOptions);
            }
            catch (JsonException ex)
            {
                Console.Error.WriteLine(LogFailure("AnalyzeBaseline.Load: the baseline '" + path + "' is not valid JSON.", ex));
                throw new InvalidOperationException("The baseline '" + path + "' is not valid JSON: " + ex.Message, ex);
            }

            if (baseline == null)
            {
                throw new InvalidOperationException("The baseline '" + path + "' is empty.");
            }

            if (baseline.Findings == null)
            {
                throw new InvalidOperationException("The baseline '" + path + "' has no findings list.");
            }

            return baseline;
        }

        /// <summary>
        /// Writes the current findings to a baseline file, creating the directory when needed.
        /// </summary>
        /// <param name="path">The baseline path.</param>
        /// <param name="findings">The findings to record.</param>
        public static void Write(string path, IReadOnlyList<Finding> findings)
        {
            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }

            if (findings == null)
            {
                throw new ArgumentNullException(nameof(findings));
            }

            AnalyzeBaseline baseline = new AnalyzeBaseline
            {
                ToolVersion = AnalyzeCli.ToolVersion,
                GeneratedAt = DateTimeOffset.UtcNow
            };

            foreach (Finding finding in findings)
            {
                baseline.Findings.Add(new BaselineFinding
                {
                    RuleId = finding.RuleId,
                    Path = finding.Path,
                    Message = finding.Message
                });
            }

            string? directory = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(path, JsonSerializer.Serialize(baseline, SerializerOptions));
        }

        /// <summary>
        /// Formats a caught failure for standard error.
        /// </summary>
        /// <param name="message">The operation that failed.</param>
        /// <param name="exception">The caught exception.</param>
        /// <returns>The message and the exception text.</returns>
        private static string LogFailure(string message, Exception exception)
        {
            return message + Environment.NewLine + exception;
        }
    }

    /// <summary>
    /// Writes the JSON and SARIF 2.1.0 reports and the baseline.
    /// </summary>
    internal static class AnalyzeReportWriter
    {
        /// <summary>
        /// The driver name reported in the SARIF log.
        /// </summary>
        private const string DriverName = "AnointedAutomation.Analyzers";

        /// <summary>
        /// The information address reported in the SARIF log.
        /// </summary>
        private static readonly string InformationUri =
            new UriBuilder(Uri.UriSchemeHttps, "github.com") { Path = "/AnointedAutomation/AnointedAutomation" }.Uri.AbsoluteUri;

        /// <summary>
        /// The schema every SARIF 2.1.0 log names.
        /// </summary>
        private static readonly string SchemaUri =
            new UriBuilder(Uri.UriSchemeHttps, "json.schemastore.org") { Path = "/sarif-2.1.0.json" }.Uri.AbsoluteUri;

        /// <summary>
        /// Writes the findings as a JSON array with the keys ruleId, severity, path, line, column and message.
        /// </summary>
        /// <param name="path">The report path.</param>
        /// <param name="findings">The findings to write.</param>
        public static void WriteJson(string path, IReadOnlyList<Finding> findings)
        {
            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }

            if (findings == null)
            {
                throw new ArgumentNullException(nameof(findings));
            }

            JsonSerializerOptions options = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = true
            };

            WriteReport(path, JsonSerializer.Serialize(findings, options));
        }

        /// <summary>
        /// Writes the findings as a SARIF 2.1.0 log with one result per finding and one rule object per rule id.
        /// </summary>
        /// <param name="path">The report path.</param>
        /// <param name="findings">The findings to write.</param>
        public static void WriteSarif(string path, IReadOnlyList<Finding> findings)
        {
            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }

            if (findings == null)
            {
                throw new ArgumentNullException(nameof(findings));
            }

            JsonObject root = new JsonObject
            {
                ["version"] = "2.1.0",
                ["$schema"] = SchemaUri,
                ["runs"] = new JsonArray()
            };

            JsonArray runs = (JsonArray)root["runs"]!;
            JsonObject run = new JsonObject();
            JsonObject driver = new JsonObject
            {
                ["name"] = DriverName,
                ["version"] = AnalyzeCli.ToolVersion,
                ["informationUri"] = InformationUri,
                ["rules"] = new JsonArray()
            };

            JsonArray rules = (JsonArray)driver["rules"]!;
            JsonArray results = new JsonArray();
            HashSet<string> seenRules = new HashSet<string>(StringComparer.Ordinal);

            foreach (Finding finding in findings)
            {
                if (seenRules.Add(finding.RuleId))
                {
                    rules.Add(new JsonObject
                    {
                        ["id"] = finding.RuleId,
                        ["name"] = finding.RuleId,
                        ["shortDescription"] = new JsonObject
                        {
                            ["text"] = finding.RuleId
                        },
                        ["defaultConfiguration"] = new JsonObject
                        {
                            ["level"] = MapLevel(finding.Severity)
                        }
                    });
                }

                results.Add(new JsonObject
                {
                    ["ruleId"] = finding.RuleId,
                    ["level"] = MapLevel(finding.Severity),
                    ["message"] = new JsonObject
                    {
                        ["text"] = finding.Message
                    },
                    ["locations"] = new JsonArray
                    {
                        new JsonObject
                        {
                            ["physicalLocation"] = new JsonObject
                            {
                                ["artifactLocation"] = new JsonObject
                                {
                                    ["uri"] = finding.Path
                                },
                                ["region"] = new JsonObject
                                {
                                    ["startLine"] = finding.Line,
                                    ["startColumn"] = finding.Column
                                }
                            }
                        }
                    }
                });
            }

            run["tool"] = new JsonObject { ["driver"] = driver };
            run["results"] = results;
            runs.Add(run);

            WriteReport(path, root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        }

        /// <summary>
        /// Maps a finding severity to a SARIF level.
        /// </summary>
        /// <param name="severity">The finding severity.</param>
        /// <returns>The SARIF level: error, warning, note or none.</returns>
        private static string MapLevel(string severity)
        {
            if (string.Equals(severity, "error", StringComparison.Ordinal))
            {
                return "error";
            }

            if (string.Equals(severity, "warning", StringComparison.Ordinal))
            {
                return "warning";
            }

            if (string.Equals(severity, "info", StringComparison.Ordinal))
            {
                return "note";
            }

            return "none";
        }

        /// <summary>
        /// Writes a report file, creating the directory when needed.
        /// </summary>
        private static void WriteReport(string path, string contents)
        {
            string? directory = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(path, contents);
        }
    }
}
