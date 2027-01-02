// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.EvidenceFindingLimits;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Fails when the checkout stores data with no integrity mechanism, and passes when stored data is hashed or signed.
    /// </summary>
    internal sealed class HipaaIntegrityCollector : SharedCollector
    {
        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public HipaaIntegrityCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Passes on an integrity check, fails on a data store without one and is not applicable without a data store.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? integrity = FirstNonTestCodeOrConfigWith(HipaaPracticeMarkers.IntegrityTokens, out string? integrityToken);
            if (integrity != null && integrityToken != null)
            {
                Pass(result, "Stored data is checked for integrity ('" + integrityToken + "').", integrity.Path, integrity.LineOf(integrityToken));
                return;
            }

            ScannedFile? store = FirstNonTestCodeOrConfigWith(HipaaPracticeMarkers.DataStoreTokens, out string? storeToken);
            if (store == null || storeToken == null)
            {
                NotApplicable(result, "The checkout stores no electronic PHI, so integrity controls do not apply to its code.");
                return;
            }

            Fail(result, InFile(
                store.Path,
                store.LineOf(storeToken),
                FindingSeverity.High,
                "A data store is configured but no integrity mechanism (a hash, an HMAC, a checksum or a signature) was found."));
        }
    }
}
