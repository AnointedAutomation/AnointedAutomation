// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// How much a <see cref="MappingFinding"/> matters. <see cref="None"/> is the undetermined value (the enum
    /// convention for value 0); it is never produced by a run.
    /// </summary>
    public enum FindingSeverity
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>Worth knowing, nothing to fix.</summary>
        Info = 1,

        /// <summary>A real problem that does not stop the report.</summary>
        Warning = 2,

        /// <summary>The report cannot be correct until this is fixed.</summary>
        Error = 3,
    }
}
