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
    /// Passes when a branch protection rule is committed, and otherwise asks a person for the host's settings, because
    /// branch protection lives in the repository host rather than the checkout.
    /// </summary>
    internal sealed class Soc2ProtectedBranchCollector : Soc2Collector
    {
        /// <summary>
        /// The markers that show a committed branch protection rule or ruleset.
        /// </summary>
        private static readonly string[] ProtectionTokens =
        {
            "branch protection", "branch-protection", "protected branch", "protected branches",
            "required_status_checks", "required status checks", "ruleset"
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public Soc2ProtectedBranchCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Passes on a committed rule and otherwise records the host settings a person must supply.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? protection = FirstCodeOrConfigWith(ProtectionTokens, out string? protectionToken);
            if (protection != null && protectionToken != null)
            {
                Pass(
                    result,
                    "A branch protection rule is committed ('" + protectionToken + "').",
                    protection.Path,
                    protection.LineOf(protectionToken));
                return;
            }

            NeedsHuman(
                result,
                "Branch protection lives in the repository host's settings, not in the checkout, so code cannot prove it is on.",
                "Export the protected-branch rule for the release branch, naming who may push and who may merge.",
                "Export the required status checks and the requirement for a review before merge.",
                "Record the last change to the rule, who approved it and when.");
        }
    }
}
