// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.AuditFindingLimits;
using static AnointedAutomation.Utility.Text.TextSegments;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Passes when a change needs a second person's review, and fails when the checkout records no review requirement.
    /// </summary>
    internal sealed class Soc2CodeReviewCollector : Soc2Collector
    {
        /// <summary>
        /// The markers that show a review is required before a change lands.
        /// </summary>
        private static readonly string[] ReviewTokens =
        {
            "required_pull_request_reviews", "required_approving_review_count", "required_reviewers", "required reviewers",
            "required_approving_reviewers", "review required", "codeowners"
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public Soc2CodeReviewCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Passes on a review requirement and fails when none is recorded.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            foreach (string candidate in new[] { ".github/CODEOWNERS", ".github/codeowners", "CODEOWNERS", "docs/CODEOWNERS" })
            {
                if (!Scan.Context.FileExists(candidate))
                {
                    continue;
                }

                Pass(result, "A code owner file requires a second person's review of a change.", candidate, 1);
                return;
            }

            ScannedFile? review = FirstCodeOrConfigWith(ReviewTokens, out string? reviewToken);
            if (review != null && reviewToken != null)
            {
                Pass(
                    result,
                    "A change requires a review ('" + reviewToken + "').",
                    review.Path,
                    review.LineOf(reviewToken));
                return;
            }

            Fail(result, AtFirstSource(
                FindingSeverity.High,
                "No code owner file or required review setting was found, so a change can land without a second person reading it."));
        }
    }
}
