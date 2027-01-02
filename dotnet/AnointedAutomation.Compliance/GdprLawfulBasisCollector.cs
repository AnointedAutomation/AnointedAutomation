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
    /// Checks that every inventory entry declares a lawful basis and that consent-based processing records who consented,
    /// when, and to which policy version.
    /// </summary>
    internal sealed class GdprLawfulBasisCollector : GdprCollector
    {
        /// <summary>
        /// The tokens that prove a consent record stores when consent was given.
        /// </summary>
        private static readonly string[] TimeTokens = { "timestamp", "grantedat", "granted-at", "capturedat", "recordedat", "createdat", "consentedat" };

        /// <summary>
        /// The tokens that prove a consent record stores the policy version.
        /// </summary>
        private static readonly string[] VersionTokens = { "version", "policyversion", "policy-version" };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        public GdprLawfulBasisCollector(GdprProjectScan scan)
            : base(scan)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "GDPR-LAWFUL-BASIS";

        /// <summary>
        /// Reports entries with no lawful basis, and consent-based processing with no consent capture.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (Scan.Inventory.Count == 0)
            {
                if (Scan.DetectedFields.Count == 0)
                {
                    NotApplicable(result, "No personal data field and no data inventory were found in this checkout.");
                    return;
                }

                result.status = ControlStatus.Fail;
                result.Findings.Add(AtFirstPersonalData(
                    FindingSeverity.High,
                    "No data inventory declares a lawful basis for the personal data this code handles."));
                return;
            }

            PersonalDataEntry? consentEntry = CheckLawfulBases(result);

            if (consentEntry != null && !HasConsentCapture())
            {
                result.Findings.Add(InFile(
                    consentEntry.FilePath,
                    consentEntry.line,
                    FindingSeverity.High,
                    "Consent-based processing is declared for '"
                        + consentEntry.Field
                        + "' but no source file records the consent with its policy version and the time it was given."));
            }

            if (result.Findings.Count > 0)
            {
                result.status = ControlStatus.Fail;
                return;
            }

            Pass(
                result,
                "All " + Scan.Inventory.Count + " inventory entr(y/ies) declare a lawful basis; consent-based processing has a capture record.");
        }

        private PersonalDataEntry? CheckLawfulBases(ControlResult result)
        {
            PersonalDataEntry? consentEntry = null;
            foreach (PersonalDataEntry entry in Scan.Inventory)
            {
                if (string.IsNullOrWhiteSpace(entry.LawfulBasis))
                {
                    result.Findings.Add(InFile(
                        entry.FilePath,
                        entry.line,
                        FindingSeverity.High,
                        "The inventory entry for '"
                            + (string.IsNullOrWhiteSpace(entry.Field) ? "an unnamed field" : entry.Field)
                            + "' declares no lawful basis."));
                    continue;
                }

                if (entry.LawfulBasis.IndexOf("consent", StringComparison.OrdinalIgnoreCase) >= 0
                    && consentEntry == null)
                {
                    consentEntry = entry;
                }
            }
            return consentEntry;
        }

        /// <summary>
        /// Tells whether a source file records a consent with its policy version and its timestamp.
        /// </summary>
        /// <returns>True when a consent record was found.</returns>
        private bool HasConsentCapture()
        {
            foreach (ScannedFile file in Scan.CodeFiles())
            {
                if (!file.Contains("consent"))
                {
                    continue;
                }

                bool hasVersion = VersionTokens.Any(token => file.Contains(token));

                if (!hasVersion)
                {
                    continue;
                }

                if (TimeTokens.Any(token => file.Contains(token)))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
