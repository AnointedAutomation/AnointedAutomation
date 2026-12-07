// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// How serious a finding is.
    /// </summary>
    public enum FindingSeverity
    {
        /// <summary>
        /// The severity was not determined.
        /// </summary>
        Unknown = 0,

        /// <summary>
        /// A minor issue with little security or compliance impact.
        /// </summary>
        Low = 1,

        /// <summary>
        /// An issue that should be fixed but is not urgent.
        /// </summary>
        Medium = 2,

        /// <summary>
        /// An issue an auditor is likely to raise.
        /// </summary>
        High = 3,

        /// <summary>
        /// An issue that blocks the control outright.
        /// </summary>
        Critical = 4
    }
}
