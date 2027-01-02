// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.EvidenceFindingLimits;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Fails when the checkout authenticates with a shared or default account, and passes on a per-user identity.
    /// </summary>
    internal sealed class HipaaUniqueUserIdCollector : SharedCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public HipaaUniqueUserIdCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Fails on a shared account, passes on an individual identity and is not applicable without accounts.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            foreach (ScannedFile file in Scan.CodeOrConfigFiles())
            {
                if (IsTestSource(file.Path))
                {
                    continue;
                }

                string[] lines = file.Text.Split('\n');
                for (int i = 0; i < lines.Length; i++)
                {
                    if (HipaaPracticeMarkers.IsComment(lines[i]))
                    {
                        continue;
                    }

                    if (HipaaPracticeMarkers.SharedAccount.CheckedIsMatch(lines[i]))
                    {
                        Fail(result, InFile(
                            file.Path,
                            i + 1,
                            FindingSeverity.High,
                            "A connection string or configuration authenticates as a shared or default account, so no action can be attributed to one person."));
                        return;
                    }
                }
            }

            ScannedFile? identity = FirstNonTestCodeOrConfigWith(HipaaPracticeMarkers.IdentityTokens, out string? token);
            if (identity == null || token == null)
            {
                NotApplicable(result, "The checkout keeps no user accounts, so unique user identification does not apply to its code.");
                return;
            }

            Pass(result, "An individual user identity was found ('" + token + "').", identity.Path, identity.LineOf(token));
        }
    }
}
