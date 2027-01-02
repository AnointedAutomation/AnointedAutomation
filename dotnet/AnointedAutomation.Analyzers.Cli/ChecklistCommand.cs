// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AnointedAutomation.Logging;
using static AnointedAutomation.Utility.CommandLine.ExitCodes;

namespace AnointedAutomation.Analyzers.Cli
{
    /// <summary>
    /// Validates a theoretical-foundations test checklist. A checklist is adequate only when every required line is
    /// present and marked Met (with evidence) or N/A with an allowed reason.
    /// </summary>
    internal static class ChecklistCommand
    {
        private const string JsonReportError = "Could not write the JSON report: ";
        private const string SarifReportError = "Could not write the SARIF report: ";

        private static readonly string[] DefaultAllowedNaReasons =
        {
            "new code with no bug",
            "branchless code",
            "single-valued domains",
            "non-composite code",
            "no quantitative relation",
            "generated code, pure declarations",
            "single-condition decisions (branch coverage suffices)",
            "stateless one-liners",
            "plain objects and dtos only",
            "greenfield code",
            "unordered domains",
            "fewer than 2 interacting conditions",
            "stateless code",
            "fewer than 3 parameters",
            "no general invariant",
            "a full oracle exists",
            "no numeric output",
            "non-critical code",
            "private helpers covered through the public api",
            "no explicit model",
            "no second implementation"
        };

        private static readonly Regex ItemPattern = new Regex(
            @"\[ \]\s*(A[1-7]|B[1-5]|C[1-5]|D[1-7]|E[1-5]|F[1-3])\b",
            RegexOptions.IgnoreCase,
            TimeSpan.FromSeconds(2));

        private static readonly string[] RequiredIds =
        {
            "A1","A2","A3","A4","A5","A6","A7",
            "B1","B2","B3","B4","B5",
            "C1","C2","C3","C4","C5",
            "D1","D2","D3","D4","D5","D6","D7",
            "E1","E2","E3","E4","E5",
            "F1","F2","F3"
        };

        private static readonly Regex StatusPattern = new Regex(
            @"\b(Met|N/A|NA)\b",
            RegexOptions.IgnoreCase,
            TimeSpan.FromSeconds(2));

        /// <summary>
        /// Runs checklist validation.
        /// </summary>
        /// <param name="command">The parsed command.</param>
        /// <param name="output">Where the summary goes.</param>
        /// <param name="error">Where failures go.</param>
        /// <returns>The exit code.</returns>
        public static int Run(AnalyzeCommand command, TextWriter output, TextWriter error)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            if (command.ChecklistPath == null)
            {
                error.WriteLine("No checklist path was given.");
                return UsageError;
            }

            string fullPath = Path.GetFullPath(command.ChecklistPath);
            if (!File.Exists(fullPath))
            {
                error.WriteLine("The checklist does not exist: " + command.ChecklistPath);
                return UsageError;
            }

            IReadOnlyList<string> allowed = LoadAllowedReasons(command.ChecklistAllowlistPath, error, out bool allowlistError);
            if (allowlistError)
            {
                return UsageError;
            }

            string text;
            try
            {
                text = File.ReadAllText(fullPath);
            }
            catch (IOException ex)
            {
                LogMessage.Error("Could not read the checklist: " + ex.Message, ex);
                return UsageError;
            }
            catch (UnauthorizedAccessException ex)
            {
                LogMessage.Error("Could not read the checklist: " + ex.Message, ex);
                return UsageError;
            }

            List<ChecklistResult> results = Evaluate(text, allowed);
            if (!WriteReports(command, results, error))
            {
                return UsageError;
            }

            WriteSummary(output, fullPath, results);
            return results.Any(result => !result.Passed) ? Failed : Passed;
        }

        private static List<ChecklistResult> Evaluate(string text, IReadOnlyList<string> allowed)
        {
            List<ChecklistResult> results = new List<ChecklistResult>();
            Dictionary<string, string> segments = ParseSegments(text);
            foreach (string id in RequiredIds)
            {
                if (!segments.TryGetValue(id, out string? line))
                {
                    results.Add(new ChecklistResult(id, false, "Missing checklist line."));
                    continue;
                }

                results.Add(EvaluateLine(id, line, allowed));
            }

            return results;
        }

        private static ChecklistResult EvaluateLine(string id, string line, IReadOnlyList<string> allowed)
        {
            (string? marker, string? evidence, string? reason) = ParseStatus(line);
            if (marker == null)
            {
                return new ChecklistResult(id, false, "Line must be marked Met or N/A.");
            }

            if (marker.Equals("Met", StringComparison.OrdinalIgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(evidence))
                {
                    return new ChecklistResult(id, false, "Met requires evidence.");
                }

                return new ChecklistResult(id, true, "Met");
            }

            IReadOnlyList<string> allowedReasons = allowed;
            if (allowedReasons.Count == 0)
            {
                allowedReasons = new List<string>(DefaultAllowedNaReasons);
                if (string.Equals(id, "A3", StringComparison.Ordinal))
                {
                    allowedReasons = allowedReasons.Append("new code with no bug").ToList();
                }
            }

            if (reason == null || !IsAllowedReason(reason, allowedReasons))
            {
                return new ChecklistResult(id, false, "N/A reason is not allowed: " + reason);
            }

            return new ChecklistResult(id, true, "N/A");
        }

        private static bool IsAllowedReason(string reason, IReadOnlyList<string> allowed)
        {
            string normalized = NormalizeReason(reason);
            return allowed.Any(candidate => string.Equals(normalized, NormalizeReason(candidate), StringComparison.Ordinal));
        }

        private static IReadOnlyList<string> LoadAllowedReasons(string? allowlistPath, TextWriter error, out bool failed)
        {
            failed = false;
            if (string.IsNullOrWhiteSpace(allowlistPath))
            {
                return DefaultAllowedNaReasons;
            }

            string fullPath = Path.GetFullPath(allowlistPath);
            if (!File.Exists(fullPath))
            {
                error.WriteLine("The checklist allowlist does not exist: " + allowlistPath);
                failed = true;
                return DefaultAllowedNaReasons;
            }

            List<string> reasons = new List<string>();
            try
            {
                foreach (string raw in File.ReadAllLines(fullPath))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    reasons.Add(line);
                }
            }
            catch (IOException ex)
            {
                LogMessage.Error("Could not read the checklist allowlist: " + ex.Message, ex);
                failed = true;
                return DefaultAllowedNaReasons;
            }
            catch (UnauthorizedAccessException ex)
            {
                LogMessage.Error("Could not read the checklist allowlist: " + ex.Message, ex);
                failed = true;
                return DefaultAllowedNaReasons;
            }

            if (reasons.Count == 0)
            {
                error.WriteLine("The checklist allowlist is empty: " + allowlistPath);
                failed = true;
                return DefaultAllowedNaReasons;
            }

            return reasons;
        }

        private static string NormalizeReason(string reason)
        {
            StringBuilder builder = new StringBuilder(reason.Length);
            bool lastSpace = false;
            foreach (char c in reason.Trim().ToLowerInvariant())
            {
                if (char.IsWhiteSpace(c))
                {
                    if (!lastSpace)
                    {
                        builder.Append(' ');
                        lastSpace = true;
                    }

                    continue;
                }

                builder.Append(c);
                lastSpace = false;
            }

            return builder.ToString().Trim().TrimEnd('.', ';');
        }

        private static Dictionary<string, string> ParseSegments(string text)
        {
            MatchCollection matches = ItemPattern.Matches(text);
            Dictionary<string, string> segments = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < matches.Count; i++)
            {
                int start = matches[i].Index;
                int end = i + 1 < matches.Count ? matches[i + 1].Index : text.Length;
                string segment = text.Substring(start, end - start).Trim();
                string id = matches[i].Groups[1].Value.ToUpperInvariant();
                if (!segments.ContainsKey(id))
                {
                    segments[id] = segment;
                }
            }

            return segments;
        }

        private static (string? Marker, string? Evidence, string? Reason) ParseStatus(string line)
        {
            Match match = StatusPattern.Match(line);
            if (!match.Success)
            {
                return (null, null, null);
            }

            string before = line.Substring(0, match.Index).TrimEnd();
            if (before.EndsWith("not", StringComparison.OrdinalIgnoreCase))
            {
                return (null, null, null);
            }

            string word = match.Value;
            string after = line.Substring(match.Index + match.Length).TrimStart();
            if (word.Equals("Met", StringComparison.OrdinalIgnoreCase))
            {
                if (after.Length == 0)
                {
                    return ("Met", string.Empty, null);
                }

                string evidence = after.TrimStart(':').TrimStart('-').TrimStart(' ').Trim();
                return ("Met", evidence.Length == 0 ? null : evidence, null);
            }

            string reason = after.TrimStart(':').TrimStart('-').TrimStart(' ').Trim();
            return ("N/A", null, reason.Length == 0 ? null : reason);
        }

        private static string WriteJson(IReadOnlyList<ChecklistResult> results)
        {
            using (MemoryStream stream = new MemoryStream())
            {
                using (Utf8JsonWriter json = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
                {
                    json.WriteStartArray();
                    foreach (ChecklistResult result in results)
                    {
                        json.WriteStartObject();
                        json.WriteString("id", result.Id);
                        json.WriteBoolean("passed", result.Passed);
                        json.WriteString("message", result.Message);
                        json.WriteEndObject();
                    }

                    json.WriteEndArray();
                }

                return Encoding.UTF8.GetString(stream.ToArray()) + "\n";
            }
        }

        private static bool WriteReports(AnalyzeCommand command, List<ChecklistResult> results, TextWriter error)
        {
            if (command.JsonPath != null)
            {
                try
                {
                    string json = WriteJson(results);
                    File.WriteAllText(command.JsonPath, json);
                }
                catch (IOException ex)
                {
                    LogMessage.Error(JsonReportError + ex.Message, ex);
                    error.WriteLine(JsonReportError + ex.Message);
                    return false;
                }
                catch (UnauthorizedAccessException ex)
                {
                    LogMessage.Error(JsonReportError + ex.Message, ex);
                    error.WriteLine(JsonReportError + ex.Message);
                    return false;
                }
            }

            if (command.SarifPath != null)
            {
                try
                {
                    string sarif = WriteSarif(results, command.ChecklistPath ?? throw new InvalidOperationException("ChecklistPath is required."));
                    File.WriteAllText(command.SarifPath, sarif);
                }
                catch (IOException ex)
                {
                    LogMessage.Error(SarifReportError + ex.Message, ex);
                    error.WriteLine(SarifReportError + ex.Message);
                    return false;
                }
                catch (UnauthorizedAccessException ex)
                {
                    LogMessage.Error(SarifReportError + ex.Message, ex);
                    error.WriteLine(SarifReportError + ex.Message);
                    return false;
                }
            }

            return true;
        }

        private static string WriteSarif(IReadOnlyList<ChecklistResult> results, string checklistPath)
        {
            using (MemoryStream stream = new MemoryStream())
            {
                using (Utf8JsonWriter json = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
                {
                    json.WriteStartObject();
                    json.WriteString("version", "2.1.0");
                    json.WriteString("$schema", "https://json.schemastore.org/sarif-2.1.0.json");
                    json.WriteStartArray("runs");
                    json.WriteStartObject();
                    json.WriteStartObject("tool");
                    json.WriteStartObject("driver");
                    json.WriteString("name", "anointed-analyze");
                    json.WriteString("informationUri", "https://github.com/AnointedAutomation/AnointedAutomation");
                    json.WriteEndObject();
                    json.WriteEndObject();
                    json.WriteStartArray("results");
                    foreach (ChecklistResult result in results.Where(item => !item.Passed))
                    {
                        json.WriteStartObject();
                        json.WriteString("ruleId", "CHECKLIST." + result.Id);
                        json.WriteString("level", "error");
                        json.WriteStartObject("message");
                        json.WriteString("text", result.Message);
                        json.WriteEndObject();
                        json.WriteStartArray("locations");
                        json.WriteStartObject();
                        json.WriteStartObject("physicalLocation");
                        json.WriteStartObject("artifactLocation");
                        json.WriteString("uri", checklistPath.Replace('\\', '/'));
                        json.WriteEndObject();
                        json.WriteEndObject();
                        json.WriteEndObject();
                        json.WriteEndArray();
                        json.WriteEndObject();
                    }

                    json.WriteEndArray();
                    json.WriteEndObject();
                    json.WriteEndArray();
                    json.WriteEndObject();
                }

                return Encoding.UTF8.GetString(stream.ToArray()) + "\n";
            }
        }

        private static void WriteSummary(TextWriter output, string path, IReadOnlyList<ChecklistResult> results)
        {
            int failed = results.Count(result => !result.Passed);
            output.WriteLine("Checklist: " + path);
            output.WriteLine("Items: " + results.Count.ToString(CultureInfo.InvariantCulture) + ", failed: " + failed.ToString(CultureInfo.InvariantCulture));
            foreach (ChecklistResult result in results.Where(item => !item.Passed))
            {
                output.WriteLine(result.Id + ": " + result.Message);
            }
        }

        private sealed class ChecklistResult
        {
            public ChecklistResult(string id, bool passed, string message)
            {
                Id = id;
                Passed = passed;
                Message = message;
            }

            public string Id { get; }
            public string Message { get; }
            public bool Passed { get; }
        }
    }
}