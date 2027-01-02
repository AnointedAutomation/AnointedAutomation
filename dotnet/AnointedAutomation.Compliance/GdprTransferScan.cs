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
    /// Finds the third-party processor endpoints the checkout calls and the document that records their transfer
    /// mechanism.
    /// </summary>
    internal static class GdprTransferScan
    {
        /// <summary>
        /// The phrases that show a document records a transfer mechanism.
        /// </summary>
        private static readonly string[] MechanismTokens =
        {
            "standard contractual clauses", "adequacy decision", "binding corporate rules", "data privacy framework"
        };

        /// <summary>
        /// The processor hosts the audit recognises.
        /// </summary>
        private static readonly string[] ProcessorHosts =
        {
            "api.sendgrid.com", "api.stripe.com", "api.twilio.com", "api.openai.com", "googleapis.com",
            "amazonaws.com", "sentry.io", "api.segment.io", "cdn.segment.com", "auth0.com",
            "api.mailchimp.com", "api.hubspot.com", "salesforce.com", "datadoghq.com", "api.mixpanel.com",
            "api.braze.com", "api.iterable.com", "api.postmarkapp.com", "api.mailgun.net"
        };

        /// <summary>
        /// Lists the processor endpoints the checkout calls, one entry per host.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <returns>The transfer points, in host order.</returns>
        public static List<GdprTransferPoint> Points(GdprProjectScan scan)
        {
            List<GdprTransferPoint> points = new List<GdprTransferPoint>();
            foreach (string host in ProcessorHosts)
            {
                ScannedFile? file = scan.FirstFileContaining(host);
                if (file != null)
                {
                    points.Add(new GdprTransferPoint(host, file.Path, file.LineOf(host)));
                }
            }

            return points;
        }

        /// <summary>
        /// Finds the document that records the transfer mechanism.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <returns>The document, or null when none was found.</returns>
        public static ScannedFile? Record(GdprProjectScan scan)
        {
            ScannedFile? transfer = scan.Files.FirstOrDefault(file =>
                file.Path.IndexOf("transfer", StringComparison.OrdinalIgnoreCase) >= 0);
            if (transfer != null)
            {
                return transfer;
            }

            return scan.Files.FirstOrDefault(file => MechanismTokens.Any(token => file.Contains(token)));
        }

        /// <summary>
        /// Finds the line of the transfer mechanism in the record, or the line naming a transfer when the mechanism is
        /// stated in another way.
        /// </summary>
        /// <param name="file">The transfer record.</param>
        /// <returns>The one based line, or 0 when neither is found.</returns>
        public static int RecordLine(ScannedFile file)
        {
            int line = file.LineOfAny(MechanismTokens);
            return line > 0 ? line : file.LineOf("transfer");
        }
    }
}
