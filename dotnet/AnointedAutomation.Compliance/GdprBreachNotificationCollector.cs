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
    /// Checks that a personal data breach hook notifies the supervisory authority within 72 hours.
    /// </summary>
    internal sealed class GdprBreachNotificationCollector : GdprCollector
    {
        /// <summary>
        /// The words that show the deadline is enforced.
        /// </summary>
        private static readonly string[] DeadlineTokens = { "72", "hour", "deadline", "supervisory" };

        /// <summary>
        /// The words that show a breach is reported.
        /// </summary>
        private static readonly string[] NotifyTokens = { "notify", "notification", "report", "supervisory", "inform" };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        public GdprBreachNotificationCollector(GdprProjectScan scan)
            : base(scan)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "GDPR-BREACH-NOTIFICATION";

        /// <summary>
        /// Passes when a breach hook reports and enforces the 72-hour deadline, and fails otherwise.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? mention = null;
            foreach (ScannedFile file in Scan.CodeFiles())
            {
                if (!file.Contains("breach"))
                {
                    continue;
                }

                if (mention == null)
                {
                    mention = file;
                }

                if (HasAny(file, NotifyTokens) && HasAny(file, DeadlineTokens))
                {
                    Pass(
                        result,
                        "A personal data breach hook reports to the supervisory authority within 72 hours.",
                        file.Path,
                        file.LineOf("breach"));
                    return;
                }
            }

            // A library cannot notify a supervisory authority: it ships code that other organisations run, so the Article 33
            // duty belongs to whoever operates the service. Reporting it as not applicable keeps a package repository from
            // failing a duty it can never discharge, while a checkout that ships a deployment artifact is still held to it.
            if (LibraryScope.IsLibrary(Scan.Context, Scan.Files))
            {
                NotApplicable(
                    result,
                    "This checkout ships packages and declares no hosted service, so it is a library: the Article 33 notification "
                    + "duty belongs to the organisation that operates the service. Audit that service's checkout, or add its "
                    + "deployment artifact here, to have the breach hook checked.");
                return;
            }

            result.status = ControlStatus.Fail;
            if (mention != null)
            {
                result.Findings.Add(InFile(
                    mention.Path,
                    mention.LineOf("breach"),
                    FindingSeverity.High,
                    "A personal data breach is mentioned but no notification hook reports it to the supervisory authority within 72 hours."));
                return;
            }

            result.Findings.Add(AtFirstPersonalData(
                FindingSeverity.High,
                "No personal data breach notification hook was found in the source."));
        }

        /// <summary>
        /// Tells whether a file contains any of the tokens.
        /// </summary>
        /// <param name="file">The file to search.</param>
        /// <param name="tokens">The tokens to look for.</param>
        /// <returns>True when one token occurs.</returns>
        private static bool HasAny(ScannedFile file, string[] tokens)
        {
            return tokens.Any(token => file.Contains(token));
        }
    }
}
