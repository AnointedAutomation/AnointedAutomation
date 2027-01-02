// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// The base of the GDPR controls that code cannot prove: each one reports
    /// <see cref="ControlStatus.NeedsHumanEvidence"/> with a checklist of the document or attestation a person must
    /// supply, and gathers whatever the checkout shows to make that checklist concrete.
    /// </summary>
    internal abstract class GdprHumanEvidenceCollector : GdprCollector
    {
        /// <summary>
        /// Creates a collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        protected GdprHumanEvidenceCollector(GdprProjectScan scan)
            : base(scan)
        {
        }

        /// <summary>
        /// Adds the documents or attestations a person must supply.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected abstract void AddChecklist(ControlResult result);

        /// <summary>
        /// Adds the evidence the checkout already shows.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected abstract void AddEvidence(ControlResult result);

        /// <summary>
        /// Reports the control as needing human evidence and fills the checklist.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            NeedsHuman(result);
            AddEvidence(result);
            AddChecklist(result);
        }
    }
}
