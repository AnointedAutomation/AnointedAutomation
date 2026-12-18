// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace AnointedAutomation.Analyzers.Cli
{
    /// <summary>
    /// The findings a known-good run already had, keyed by rule, path and message. The line is left out on purpose, so
    /// an edit above a finding does not churn the file.
    /// </summary>
    internal sealed class Baseline
    {
        /// <summary>
        /// Gets or sets the tool version that wrote the baseline.
        /// </summary>
        public string ToolVersion { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the findings the baseline holds. The setter is what lets the JSON reader fill the list.
        /// </summary>
        public List<BaselineFinding> Findings { get; set; } = new List<BaselineFinding>();

        /// <summary>
        /// Loads a baseline from a file.
        /// </summary>
        /// <param name="path">The file.</param>
        /// <returns>The baseline.</returns>
        /// <exception cref="InvalidOperationException">The file is not a baseline.</exception>
        public static Baseline Load(string path)
        {
            Baseline? baseline = JsonSerializer.Deserialize<Baseline>(File.ReadAllText(path));
            if (baseline == null)
            {
                throw new InvalidOperationException("Not an anointed-analyze baseline: " + path + ".");
            }

            return baseline;
        }

        /// <summary>
        /// Writes a baseline of the current findings.
        /// </summary>
        /// <param name="path">The file.</param>
        /// <param name="findings">The findings to record.</param>
        /// <param name="toolVersion">The tool version.</param>
        public static void Write(string path, IReadOnlyList<Finding> findings, string toolVersion)
        {
            Baseline baseline = new Baseline { ToolVersion = toolVersion };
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

            File.WriteAllText(
                path,
                JsonSerializer.Serialize(baseline, new JsonSerializerOptions { WriteIndented = true }) + Environment.NewLine);
        }

        /// <summary>
        /// Lists the findings that are not in the baseline.
        /// </summary>
        /// <param name="findings">The current findings.</param>
        /// <returns>The new findings, in run order.</returns>
        public List<Finding> NewFindings(IReadOnlyList<Finding> findings)
        {
            List<Finding> newFindings = new List<Finding>();
            foreach (Finding finding in findings)
            {
                if (!Contains(finding))
                {
                    newFindings.Add(finding);
                }
            }

            return newFindings;
        }

        /// <summary>
        /// Decides whether the baseline already holds a finding.
        /// </summary>
        /// <param name="finding">The finding.</param>
        /// <returns>True when the rule, path and message are all recorded.</returns>
        private bool Contains(Finding finding)
        {
            foreach (BaselineFinding known in Findings)
            {
                if (string.Equals(known.RuleId, finding.RuleId, StringComparison.Ordinal)
                    && string.Equals(known.Path, finding.Path, StringComparison.Ordinal)
                    && string.Equals(known.Message, finding.Message, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// One recorded finding: the rule, the path and the message, without the line.
        /// </summary>
        public sealed class BaselineFinding
        {
            /// <summary>
            /// Gets or sets the diagnostic id.
            /// </summary>
            public string RuleId { get; set; } = string.Empty;

            /// <summary>
            /// Gets or sets the repo-relative path, or an empty string.
            /// </summary>
            public string Path { get; set; } = string.Empty;

            /// <summary>
            /// Gets or sets the message.
            /// </summary>
            public string Message { get; set; } = string.Empty;
        }
    }
}
