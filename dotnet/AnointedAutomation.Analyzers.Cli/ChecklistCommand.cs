// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using static AnointedAutomation.Utility.CommandLine.ExitCodes;

namespace AnointedAutomation.Analyzers.Cli
{
    /// <summary>
    /// Validates a theoretical-foundations test checklist. A checklist is adequate only when every required line is
    /// present and marked Met (with evidence) or N/A with an allowed reason.
    /// </summary>
    internal static class ChecklistCommand
    {
        private static readonly string[] DefaultAllowedNaReasons =
        {
            "never",
            "new code with no bug",
            "branchless code",
            "single-valued domains",
            "non-composite code",
            "no quantitative relation",
            "never for unit tests",
            "generated code, pure declarations",
            "single-condition decisions (branch coverage suffices)",
            "stateless one-liners",
            "plain objects and dtos only",
            "greenfield code",
            "never for functions with inputs",
            "unordered domains",
            "fewer than 2 interacting conditions",
            "stateless code",
            "fewer than 3 parameters",
            "no general invariant",
            "a full oracle exists",
            "no numeric output",
            "non-critical code",
            "never (use d7 or f3 when hard)",
            "private helpers covered through the public api",
            "no explicit model",
            "no second implementation"
        };

        private static readonly string[] RequiredIds =
        {
            "A1","A2","A3","A4","A5","A6","A7",
            "B1","B2","B3","B4","B5",
            "C1","C2","C3","C4","C5",
            "D1","D2","D3","D4","D5","D6","D7",
            "E1","E2","E3","E4","E5",
            "F1","F2","F3"
        };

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

            string text = File.ReadAllText(fullPath);
            List<ChecklistResult> results = Evaluate(text, allowed);
            WriteReports(command, results);
            WriteSummary(output, fullPath, results);
            return results.Any(result => !result.Passed) ? Failed : Passed;
        }

        private static bool ContainsId(string line, string id)
        {
            int index = line.IndexOf(id, StringComparison.OrdinalIgnoreCase);
            if (index < 0)
            {
                return false;
            }

            bool startOk = index == 0 || !char.IsLetterOrDigit(line[index - 1]);
            int end = index + id.Length;
            bool endOk = end >= line.Length || !char.IsLetterOrDigit(line[end]);
            return startOk && endOk;
        }

        private static List<ChecklistResult> Evaluate(string text, IReadOnlyList<string> allowed)
        {
            List<ChecklistResult> results = new List<ChecklistResult>();
            foreach (string id in RequiredIds)
            {
                string? line = FindLine(text, id);
                if (line == null)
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
            string marker = ExtractMarker(line);
            if (marker.Length == 0)
            {
                return new ChecklistResult(id, false, "Line is not marked.");
            }

            if (StartsWithWord(marker, "met"))
            {
                string evidence = marker.Length > 3 ? marker.Substring(3).Trim().TrimStart(':', '-', ' ') : string.Empty;
                if (evidence.Length == 0)
                {
                    return new ChecklistResult(id, false, "Met requires evidence.");
                }

                return new ChecklistResult(id, true, "Met");
            }

            if (StartsWithWord(marker, "n/a") || StartsWithWord(marker, "na"))
            {
                string reason = ExtractReason(marker);
                if (reason.Length == 0)
                {
                    return new ChecklistResult(id, false, "N/A requires an allowed reason.");
                }

                if (!IsAllowedReason(reason, allowed))
                {
                    return new ChecklistResult(id, false, "N/A reason is not allowed: " + reason);
                }

                return new ChecklistResult(id, true, "N/A");
            }

            return new ChecklistResult(id, false, "Line must be marked Met or N/A.");
        }

        private static string ExtractMarker(string line)
        {
            int closeBracket = line.LastIndexOf(']');
            if (closeBracket < 0)
            {
                return string.Empty;
            }

            string afterBracket = line.Substring(closeBracket + 1).Trim();
            int metIndex = IndexOfWord(afterBracket, "Met");
            int naIndex = IndexOfWord(afterBracket, "N/A");
            if (naIndex < 0)
            {
                naIndex = IndexOfWord(afterBracket, "NA");
            }

            int markerIndex = -1;
            if (metIndex >= 0 && naIndex >= 0)
            {
                markerIndex = Math.Min(metIndex, naIndex);
            }
            else if (metIndex >= 0)
            {
                markerIndex = metIndex;
            }
            else
            {
                markerIndex = naIndex;
            }

            if (markerIndex >= 0)
            {
                return afterBracket.Substring(markerIndex).Trim();
            }

            return afterBracket;
        }

        private static int IndexOfWord(string value, string word)
        {
            int searchFrom = 0;
            while (searchFrom <= value.Length - word.Length)
            {
                int index = value.IndexOf(word, searchFrom, StringComparison.OrdinalIgnoreCase);
                if (index < 0)
                {
                    return -1;
                }

                bool startOk = index == 0 || !char.IsLetterOrDigit(value[index - 1]);
                int end = index + word.Length;
                bool endOk = end >= value.Length || !char.IsLetterOrDigit(value[end]);
                if (startOk && endOk)
                {
                    return index;
                }

                searchFrom = index + 1;
            }

            return -1;
        }

        private static string ExtractReason(string marker)
        {
            string value = marker.Trim();
            if (value.StartsWith("N/A", StringComparison.OrdinalIgnoreCase))
            {
                value = value.Substring(3);
            }
            else if (value.StartsWith("NA", StringComparison.OrdinalIgnoreCase))
            {
                value = value.Substring(2);
            }

            return value.Trim().TrimStart(':', '-', ' ').Trim();
        }

        private static string? FindLine(string text, string id)
        {
            using (StringReader reader = new StringReader(text))
            {
                string? line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (ContainsId(line, id))
                    {
                        return line.Trim();
                    }
                }
            }

            return null;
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
            foreach (string raw in File.ReadAllLines(fullPath))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
                {
                    continue;
                }

                reasons.Add(line);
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

        private static bool StartsWithWord(string value, string word)
        {
            if (!value.StartsWith(word, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            int end = word.Length;
            return end == value.Length || !char.IsLetterOrDigit(value[end]);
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

        private static void WriteReports(AnalyzeCommand command, List<ChecklistResult> results)
        {
            if (command.JsonPath != null)
            {
                string json = WriteJson(results);
                File.WriteAllText(command.JsonPath, json);
            }

            if (command.SarifPath != null)
            {
                string sarif = WriteSarif(results, command.ChecklistPath ?? throw new InvalidOperationException("ChecklistPath is required."));
                File.WriteAllText(command.SarifPath, sarif);
            }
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
