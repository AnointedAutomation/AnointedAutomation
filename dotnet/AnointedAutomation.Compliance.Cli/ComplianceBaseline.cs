// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using AnointedAutomation.Compliance;

namespace AnointedAutomation.Compliance.Cli
{
    /// <summary>
    /// The set of controls that already failed on a known-good run, so a pull request can fail only on a new failure
    /// instead of on the backlog. The file is small on purpose: it holds the ids, not the findings, so it diffs cleanly.
    /// </summary>
    internal sealed class ComplianceBaseline
    {
        /// <summary>
        /// The ids of the controls that were failing when the baseline was taken, or null when the file does not list
        /// them. A baseline with no list is refused rather than read as an empty backlog.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [JsonPropertyName("failingControls")]
        public List<string>? FailingControls { get; set; }

        /// <summary>
        /// The framework the baseline was taken for.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [JsonPropertyName("framework")]
        public string Framework { get; set; } = string.Empty;

        /// <summary>
        /// When the baseline was taken.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [JsonPropertyName("generatedAt")]
        public DateTimeOffset GeneratedAt { get; set; }

        /// <summary>
        /// The tool version that produced the baseline.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [JsonPropertyName("toolVersion")]
        public string ToolVersion { get; set; } = string.Empty;

        /// <summary>
        /// Loads a baseline from a file.
        /// </summary>
        /// <param name="path">The path of the baseline file.</param>
        /// <returns>The baseline.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="path"/> is null.</exception>
        /// <exception cref="InvalidOperationException">
        /// The file holds no baseline, or holds one without <see cref="FailingControls"/>.
        /// </exception>
        public static ComplianceBaseline Load(string path)
        {
            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }

            ComplianceBaseline? baseline = JsonSerializer.Deserialize<ComplianceBaseline>(File.ReadAllText(path));
            if (baseline == null)
            {
                throw new InvalidOperationException("Not a compliance baseline: " + path + ".");
            }

            if (baseline.FailingControls == null)
            {
                throw new InvalidOperationException("Baseline has no FailingControls: " + path);
            }

            return baseline;
        }

        /// <summary>
        /// Lists the controls that fail now and did not fail in the baseline.
        /// </summary>
        /// <param name="run">The current run.</param>
        /// <returns>The new failing controls, in run order.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="run"/> is null.</exception>
        /// <exception cref="InvalidOperationException">The baseline lists no controls.</exception>
        public List<ControlResult> NewFailures(ComplianceRun run)
        {
            if (run == null)
            {
                throw new ArgumentNullException(nameof(run));
            }

            if (FailingControls == null)
            {
                throw new InvalidOperationException("Baseline has no FailingControls.");
            }

            HashSet<string> known = new HashSet<string>(FailingControls, StringComparer.Ordinal);
            List<ControlResult> failures = new List<ControlResult>();
            foreach (ControlResult control in run.Controls)
            {
                bool isNewFailure = control.status == ControlStatus.Fail && !known.Contains(control.ControlId);
                if (isNewFailure)
                {
                    failures.Add(control);
                }
            }

            return failures;
        }

        /// <summary>
        /// Builds a baseline from a run and writes it.
        /// </summary>
        /// <param name="path">The path of the baseline file.</param>
        /// <param name="run">The run to record.</param>
        /// <returns>The written baseline.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="path"/> or <paramref name="run"/> is null.</exception>
        public static ComplianceBaseline Write(string path, ComplianceRun run)
        {
            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }

            if (run == null)
            {
                throw new ArgumentNullException(nameof(run));
            }

            ComplianceBaseline baseline = new ComplianceBaseline
            {
                Framework = run.framework.ToString().ToLowerInvariant(),
                ToolVersion = run.ToolVersion,
                GeneratedAt = DateTimeOffset.UtcNow,
                FailingControls = new List<string>()
            };

            foreach (ControlResult control in run.Controls)
            {
                bool isFail = control.status == ControlStatus.Fail;
                if (isFail)
                {
                    baseline.FailingControls.Add(control.ControlId);
                }
            }

            string? directory = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(path, JsonSerializer.Serialize(baseline, new JsonSerializerOptions { WriteIndented = true }));
            return baseline;
        }
    }
}
