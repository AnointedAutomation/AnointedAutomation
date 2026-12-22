// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnointedAutomation.Compliance
{
    internal static class FrameworkDefinitions
    {
        /// <summary>
        /// Builds one control definition.
        /// </summary>
        /// <param name="id">The control id.</param>
        /// <param name="title">The title.</param>
        /// <param name="requirement">The criterion.</param>
        /// <param name="remediation">How to fix a failure.</param>
        /// <param name="needsHumanEvidence">Whether the control always needs a document or attestation.</param>
        /// <returns>The definition.</returns>
        internal static FrameworkControlDefinition Control(string id, string title, string requirement, string remediation, bool needsHumanEvidence = false)
        {
            return new FrameworkControlDefinition
            {
                Id = id,
                Title = title,
                Requirement = requirement,
                Remediation = remediation,
                NeedsHumanEvidence = needsHumanEvidence
            };
        }
    }
}
