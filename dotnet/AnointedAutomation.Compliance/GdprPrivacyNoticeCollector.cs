// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.EvidenceFindingLimits;
using static AnointedAutomation.Utility.Text.TextSegments;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Checks that a privacy notice exists, and asks a person to review its wording.
    /// </summary>
    internal sealed class GdprPrivacyNoticeCollector : GdprCollector
    {
        /// <summary>
        /// Matches a web address whose path names a privacy notice.
        /// </summary>
        private static readonly Regex PrivacyUrlPattern = new Regex(
            @"https?://[^\s""'<>\)\]]*privacy[^\s""'<>\)\]]*",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, System.TimeSpan.FromSeconds(2));

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        public GdprPrivacyNoticeCollector(GdprProjectScan scan)
            : base(scan)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "GDPR-PRIVACY-NOTICE";

        /// <summary>
        /// Fails when no notice exists, and asks a person to review the wording when one does.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            foreach (string filePath in Scan.Files.Select(file => file.Path))
            {
                string path = filePath.ToLowerInvariant();
                if (path.IndexOf("privacy", StringComparison.Ordinal) < 0
                    || (path.IndexOf("notice", StringComparison.Ordinal) < 0 && path.IndexOf("policy", StringComparison.Ordinal) < 0))
                {
                    continue;
                }

                NeedsHuman(result);
                result.Evidence.Add(new EvidenceItem
                {
                    Kind = "document",
                    Description = "A privacy notice is held in the repository; a person must confirm its wording.",
                    FilePath = filePath,
                    line = 0
                });
                AddChecklist(result);
                return;
            }

            foreach (ScannedFile file in Scan.Files)
            {
                Match match = PrivacyUrlPattern.CheckedMatch(file.Text);
                if (!match.Success)
                {
                    continue;
                }

                NeedsHuman(result);
                result.Evidence.Add(new EvidenceItem
                {
                    Kind = "url",
                    Description = "A privacy notice URL is referenced by the project; a person must open it and review the wording.",
                    FilePath = file.Path,
                    line = file.LineOf(match.Value)
                });
                AddChecklist(result);
                return;
            }

            result.status = ControlStatus.Fail;
            result.Findings.Add(AtFirstPersonalData(
                FindingSeverity.High,
                "No privacy notice and no privacy policy URL were found in the checkout."));
        }

        /// <summary>
        /// Adds the wording review the notice needs.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        private static void AddChecklist(ControlResult result)
        {
            result.HumanEvidenceChecklist.Add("Confirm the privacy notice states the controller's identity and contact details (Article 13(1)(a)).");
            result.HumanEvidenceChecklist.Add("Confirm it names every purpose, lawful basis, recipient and third-country transfer in the data inventory.");
            result.HumanEvidenceChecklist.Add("Confirm it states the retention periods and every data-subject right, including the right to complain to a supervisory authority.");
            result.HumanEvidenceChecklist.Add("Confirm it gives the DPO contact details and the date of its last review.");
        }
    }
}
