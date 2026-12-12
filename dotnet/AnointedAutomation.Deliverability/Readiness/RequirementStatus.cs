// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Deliverability.Readiness
{
    /// <summary>
    /// How one readiness requirement came out. <see cref="None"/> is the undetermined value (the enum convention for
    /// value 0) and a score never reports it. <see cref="NotAssessed"/> means the caller did not supply the input the
    /// requirement needs, so it is not a pass; <see cref="NotApplicable"/> means the row does not apply to this profile.
    /// </summary>
    public enum RequirementStatus
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>The requirement is met.</summary>
        Passed = 1,

        /// <summary>The requirement is not met.</summary>
        Failed = 2,

        /// <summary>The input the requirement needs was not supplied, so it is unknown rather than passed.</summary>
        NotAssessed = 3,

        /// <summary>The requirement does not apply to this sender volume or message kind.</summary>
        NotApplicable = 4
    }
}
