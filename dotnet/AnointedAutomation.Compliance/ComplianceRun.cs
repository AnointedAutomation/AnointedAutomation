// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Newtonsoft.Json;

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
        /// The id of the run.
        /// </summary>
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// The framework the run checked.
        /// </summary>
        [JsonProperty("framework")]
        public ComplianceFramework framework { get; set; }

        /// <summary>
        /// When the run started.
        /// </summary>
        [JsonProperty("startedAt")]
        public DateTimeOffset startedAt { get; set; }

        /// <summary>
        /// When the run finished.
        /// </summary>
        [JsonProperty("finishedAt")]
        public DateTimeOffset finishedAt { get; set; }

        /// <summary>
        /// The repository root the run inspected.
        /// </summary>
        [JsonProperty("rootPath")]
        public string RootPath { get; set; } = string.Empty;

        /// <summary>
        /// The version of the tool that produced the run.
        /// </summary>
        [JsonProperty("toolVersion")]
        public string ToolVersion { get; set; } = string.Empty;

        /// <summary>
        /// The control results of the run.
        /// </summary>
        [JsonProperty("controls")]
        public List<ControlResult> Controls { get; set; } = new List<ControlResult>();

        /// <summary>
        /// The readiness disclaimer, defaulting to <see cref="DisclaimerText"/>.
        /// </summary>
        [JsonProperty("disclaimer")]
        public string Disclaimer { get; set; } = DisclaimerText;

        /// <summary>
        /// Counts the controls that have the given status.
        /// </summary>
        /// <param name="status">The status to count.</param>
        /// <returns>The number of controls with that status.</returns>
        public int CountWithStatus(ControlStatus status)
        {
            int count = 0;
            foreach (ControlResult control in Controls)
            {
                if (control.status == status)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        /// Throws when the run has no framework, finishes before it starts, or holds a control that does not validate.
        /// </summary>
        /// <exception cref="InvalidOperationException">The run or one of its controls is not consistent.</exception>
        public void Validate()
        {
            if (framework == ComplianceFramework.Unknown)
            {
                throw new InvalidOperationException("The run has no framework.");
            }

            if (finishedAt < startedAt)
            {
                throw new InvalidOperationException("The run finishes before it starts.");
            }

            foreach (ControlResult control in Controls)
            {
                control.Validate();
            }
        }
    }
}
