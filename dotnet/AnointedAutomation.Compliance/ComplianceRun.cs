// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Newtonsoft.Json;

using System.Linq;
namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// One readiness audit of a repository: the framework, when it ran and every control result.
    /// </summary>
    public sealed class ComplianceRun
    {
        /// <summary>
        /// The text every run carries, so a reader never mistakes readiness for certification.
        /// </summary>
        public const string DisclaimerText = "This is an automated readiness check, not a certification. Certification requires an accredited auditor. Controls marked NeedsHumanEvidence need documents or attestations that code cannot prove.";

        /// <summary>
        /// The control results of the run.
        /// </summary>
        [JsonProperty("controls", Order = 6)]
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public List<ControlResult> Controls { get; set; } = new List<ControlResult>();

        /// <summary>
        /// The readiness disclaimer. Always <see cref="DisclaimerText"/>: there is no setter, so JSON cannot blank it.
        /// </summary>
        [JsonProperty("disclaimer", Order = 8)]
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public string Disclaimer { get; } = DisclaimerText;

        /// <summary>
        /// When the run finished.
        /// </summary>
        [JsonProperty("finishedAt", Order = 3)]
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public DateTimeOffset finishedAt { get; set; }

        /// <summary>
        /// The framework the run checked.
        /// </summary>
        [JsonProperty("framework", Order = 1)]
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public ComplianceFramework framework { get; set; }

        /// <summary>
        /// The id of the run.
        /// </summary>
        [JsonProperty("id", Order = 0)]
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// The repository root the run inspected.
        /// </summary>
        [JsonProperty("rootPath", Order = 4)]
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string RootPath { get; set; } = string.Empty;

        /// <summary>
        /// What the run skipped: exclude globs, excluded paths, oversized files and the file limit. Every auditor sets
        /// it; null only on a run built by hand or read from a report written before the scope existed.
        /// </summary>
        [JsonProperty("scanScope", Order = 7)]
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public ScanScope? Scope { get; set; }

        /// <summary>
        /// When the run started.
        /// </summary>
        [JsonProperty("startedAt", Order = 2)]
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public DateTimeOffset startedAt { get; set; }

        /// <summary>
        /// The version of the tool that produced the run.
        /// </summary>
        [JsonProperty("toolVersion", Order = 5)]
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public string ToolVersion { get; set; } = string.Empty;

        /// <summary>
        /// Counts the controls that have the given status.
        /// </summary>
        /// <param name="status">The status to count.</param>
        /// <returns>The number of controls with that status.</returns>
        public int CountWithStatus(ControlStatus status)
        {
            int count = 0;
                        foreach (ControlResult control in Controls.Where(control => control.status == status))
            {

                    count++;
                
            }

            return count;
        }

        /// <summary>
        /// Throws when the run has a null <see cref="Id"/>, <see cref="RootPath"/> or <see cref="ToolVersion"/>, an
        /// undefined or unknown framework, finishes before it starts, has no control list, holds a null control, holds a
        /// control that does not validate, or carries a scan scope that does not validate.
        /// </summary>
        /// <exception cref="InvalidOperationException">The run or one of its controls is not consistent.</exception>
        public void Validate()
        {
            if (object.ReferenceEquals(Id, null))
            {
                throw new InvalidOperationException("The run has a null Id.");
            }

            if (object.ReferenceEquals(RootPath, null))
            {
                throw new InvalidOperationException("The run has a null RootPath.");
            }

            if (object.ReferenceEquals(ToolVersion, null))
            {
                throw new InvalidOperationException("The run has a null ToolVersion.");
            }

            if (!Enum.IsDefined(typeof(ComplianceFramework), framework))
            {
                throw new InvalidOperationException($"The run has framework value {(int)framework}, which is not defined.");
            }

            if (framework == ComplianceFramework.Unknown)
            {
                throw new InvalidOperationException("The run has no framework.");
            }

            if (finishedAt < startedAt)
            {
                throw new InvalidOperationException("The run finishes before it starts.");
            }

            // A null scope is allowed only for a run built by hand or read from a report written before the scope
            // existed; every auditor sets one through CollectorRunner.
            if (Scope != null)
            {
                Scope.Validate();
            }

            ValidateControls();
        }

        private void ValidateControls()
        {
            if (Controls == null)
            {
                throw new InvalidOperationException("The run has no control list.");
            }

            for (int i = 0; i < Controls.Count; i++)
            {
                ControlResult? control = Controls[i];
                if (control == null)
                {
                    throw new InvalidOperationException($"The run holds a null control at index {i}.");
                }

                control.Validate();
            }
        }
    }
}
