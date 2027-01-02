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
    /// Assembles the GDPR controls in catalog order.
    /// </summary>
    internal static class GdprCollectorFactory
    {
        /// <summary>
        /// Creates the collectors for one checkout.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <returns>The collectors, in the order the controls appear in the catalog.</returns>
        public static IReadOnlyList<IComplianceCollector> Create(GdprProjectScan scan)
        {
            return new List<IComplianceCollector>
            {
                new GdprDataInventoryCollector(scan),
                new GdprLawfulBasisCollector(scan),
                new GdprDataSubjectRightCollector(scan, "GDPR-DSR-ACCESS", "access", new[] { "gdpr/access", "datasubjectaccess", "rightofaccess", "requestmydata", "downloadmydata", "accessrequest" }),
                new GdprDataSubjectRightCollector(scan, "GDPR-DSR-RECTIFICATION", "rectification", new[] { "gdpr/rectify", "rectification", "rectifymydata", "correctmydata", "updatepersonaldata" }),
                new GdprDataSubjectRightCollector(scan, "GDPR-DSR-ERASURE", "erasure", new[] { "gdpr/erase", "erasure", "righttobeforgotten", "deletemydata", "deletepersonaldata", "erasepersonaldata" }),
                new GdprDataSubjectRightCollector(scan, "GDPR-DSR-PORTABILITY", "portability", new[] { "gdpr/export", "portability", "dataportability", "exportmydata", "exportpersonaldata", "exportdata", "machinereadable" }),
                new GdprDataSubjectRightCollector(scan, "GDPR-DSR-OBJECTION", "objection", new[] { "gdpr/object", "objection", "objectprocessing", "restrictprocessing", "optoutofprocessing" }),
                new GdprRetentionJobCollector(scan),
                new GdprLogPiiCollector(scan),
                new GdprTransferCollector(scan),
                new GdprBreachNotificationCollector(scan),
                new GdprPrivacyByDefaultCollector(scan),
                new GdprPrivacyNoticeCollector(scan),
                new GdprRopaCollector(scan),
                new GdprProcessorDpaCollector(scan),
                new GdprDpiaCollector(scan),
                new GdprDpoCollector(scan)
            };
        }
    }
}
