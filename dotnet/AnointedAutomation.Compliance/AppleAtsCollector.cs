// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Checks that App Transport Security exceptions are explicit and justified: no arbitrary loads, and every
    /// domain exception recorded for a person to justify.
    /// </summary>
    internal sealed class AppleAtsCollector : AppStoreCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="inventory">The data inventory.</param>
        public AppleAtsCollector(MobileProjectScan scan, StoreDataInventory inventory)
            : base(scan, inventory)
        {
        }

        /// <summary>
        /// The id of the control.
        /// </summary>
        public override string ControlId => "APPLE-ATS";

        /// <summary>
        /// Reports arbitrary loads as a failure and domain exceptions as human evidence.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            if (!Scan.HasAppleProject)
            {
                NotApplicable(result, "No iOS app was detected: the checkout holds no Info.plist.");
                return;
            }

            List<string> domains = new List<string>();
            foreach (PlistDocument plist in Scan.InfoPlists)
            {
                PlistDocument? ats = plist.GetDictionary("NSAppTransportSecurity");
                if (ats == null)
                {
                    continue;
                }

                if (ats.GetBoolean("NSAllowsArbitraryLoads") == true)
                {
                    result.status = ControlStatus.Fail;
                    result.Findings.Add(InFile(
                        plist.Path,
                        FindingSeverity.High,
                        "Info.plist allows arbitrary insecure HTTP loads through NSAllowsArbitraryLoads."));
                    return;
                }

                PlistDocument? exceptions = ats.GetDictionary("NSExceptionDomains");
                if (exceptions != null)
                {
                    foreach (string domain in exceptions.Keys.Where(domain => !domains.Contains(domain)))
                    {
                        domains.Add(domain);
                    }
                }
            }

            if (domains.Count > 0)
            {
                result.status = ControlStatus.NeedsHumanEvidence;
                result.Evidence.Add(new EvidenceItem
                {
                    Kind = "info-plist",
                    Description = "App Transport Security exceptions declared for: " + string.Join(", ", domains) + ".",
                    FilePath = Scan.InfoPlists[0].Path,
                    line = 0
                });
                foreach (string domain in domains)
                {
                    result.HumanEvidenceChecklist.Add("Justify the ATS exception for " + domain + " in the App Review notes, or remove it.");
                }

                return;
            }

            result.status = ControlStatus.Pass;
            result.Evidence.Add(new EvidenceItem
            {
                Kind = "info-plist",
                Description = "No App Transport Security exception is declared.",
                FilePath = Scan.InfoPlists[0].Path,
                line = 0
            });
        }
    }
}
