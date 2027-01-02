// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.AuditFindingLimits;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Passes when CI tests every change and a second person reviews it, and fails when either is missing: the two
    /// together are what a secure development life cycle and a change process leave in code.
    /// </summary>
    internal sealed class IsoPipelineAndReviewCollector : SharedCollector
    {
        /// <summary>
        /// The behavior the collector reports, for example whether a change is tested before it lands.
        /// </summary>
        private readonly string subject;

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        /// <param name="subject">The behavior the control expects, for example <c>change</c>.</param>
        public IsoPipelineAndReviewCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition, string subject)
            : base(scan, definition)
        {
            this.subject = subject;
        }

        /// <summary>
        /// Fails without a pipeline or a review requirement, and passes when both exist.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? pipeline = FindPipeline(out string? trigger, out string? job);
            if (pipeline == null || trigger == null || job == null)
            {
                Fail(result, AtFirstSource(
                    FindingSeverity.High,
                    "No continuous integration pipeline was found, so no " + subject + " is built and tested automatically before it lands."));
                return;
            }

            string? review = FindReview();
            if (review == null)
            {
                Fail(result, InFile(
                    pipeline.Path,
                    Math.Max(1, pipeline.LineOf(trigger)),
                    FindingSeverity.High,
                    "A pipeline tests the " + subject + " ('" + trigger + "' and '" + job + "') but no review requirement (CODEOWNERS or a required review setting) was found, so it can land unread."));
                return;
            }

            Pass(
                result,
                "A pipeline tests every " + subject + " ('" + trigger + "' and '" + job + "') and a review requirement is recorded ('" + review + "').",
                pipeline.Path,
                Math.Max(1, pipeline.LineOf(trigger)));
        }

        /// <summary>
        /// Finds the committed pipeline that runs on a change and tests or builds it.
        /// </summary>
        /// <param name="trigger">The trigger marker found, or null.</param>
        /// <param name="job">The test or build marker found, or null.</param>
        /// <returns>The pipeline file, or null.</returns>
        private ScannedFile? FindPipeline(out string? trigger, out string? job)
        {
            foreach (ScannedFile file in Scan.Files)
            {
                string normalized = file.Path.Replace('\\', '/');
                string name = Path.GetFileName(normalized);
                bool pipeline = normalized.IndexOf(".github/workflows/", StringComparison.OrdinalIgnoreCase) >= 0
                    || string.Equals(name, ".gitlab-ci.yml", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(name, "azure-pipelines.yml", StringComparison.OrdinalIgnoreCase);
                if (!pipeline)
                {
                    continue;
                }

                trigger = FirstTokenIn(file, IsoPracticeMarkers.TriggerTokens);
                job = FirstTokenIn(file, IsoPracticeMarkers.JobTokens);
                if (trigger != null && job != null)
                {
                    return file;
                }
            }

            trigger = null;
            job = null;
            return null;
        }

        /// <summary>
        /// Finds a review requirement, as a code owner file or a review setting.
        /// </summary>
        /// <returns>The marker or file path found, or null.</returns>
        private string? FindReview()
        {
            string? candidate = IsoPracticeMarkers.ReviewFileNames.FirstOrDefault(path => Scan.Context.FileExists(path));
            if (candidate != null)
            {
                return candidate;
            }

            ScannedFile? review = FirstCodeOrConfigWith(IsoPracticeMarkers.ReviewTokens, out string? token);
            if (token != null)
            {
                return token;
            }
            if (review != null)
            {
                return review.Path;
            }

            // No code owner file, no review setting and no file that mentions a review is a real answer: the checkout
            // records no review requirement, and the caller reports that. null is that answer, not a lost value.
            return null;
        }
    }
}
