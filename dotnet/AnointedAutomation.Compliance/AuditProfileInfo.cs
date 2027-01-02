// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// One audit profile a caller can ask <see cref="AuditRunner"/> for: a stable id, the framework behind it and the
    /// optional artifacts it can produce.
    /// </summary>
    public sealed class AuditProfileInfo
    {
        /// <summary>
        /// Other names accepted for this profile, lower case.
        /// </summary>
        public List<string> Aliases { get; set; } = new List<string>();

        /// <summary>
        /// The artifact names a run of this profile can return, such as <c>json</c>, <c>sarif</c> or <c>soa</c>.
        /// </summary>
        public List<string> Artifacts { get; set; } = new List<string>();

        /// <summary>
        /// The framework the profile audits.
        /// </summary>
        public ComplianceFramework framework { get; set; }

        /// <summary>
        /// The stable profile id, lower case, such as <c>soc2</c> or <c>appstore-apple</c>.
        /// </summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// A short human title.
        /// </summary>
        public string Title { get; set; } = string.Empty;
    }
}
