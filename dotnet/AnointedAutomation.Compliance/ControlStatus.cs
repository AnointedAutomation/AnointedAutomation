// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// The outcome of a single compliance control in a run.
    /// </summary>
    public enum ControlStatus
    {
        /// <summary>
        /// The status was not determined.
        /// </summary>
        Unknown = 0,

        /// <summary>
        /// The control passed every automated check.
        /// </summary>
        Pass = 1,

        /// <summary>
        /// The control failed at least one check.
        /// </summary>
        Fail = 2,

        /// <summary>
        /// Some checks passed and some failed.
        /// </summary>
        Partial = 3,

        /// <summary>
        /// Whether the control holds depends on documents or attestations a person must supply.
        /// </summary>
        NeedsHumanEvidence = 4,

        /// <summary>
        /// The control does not apply to the audited repository.
        /// </summary>
        NotApplicable = 5
    }
}
