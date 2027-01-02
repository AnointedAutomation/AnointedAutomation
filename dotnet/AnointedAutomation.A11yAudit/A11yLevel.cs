// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.A11yAudit
{
    /// <summary>
    /// The WCAG conformance level a rule applies to. <see cref="None"/> is the undetermined value (the enum convention
    /// for value 0); a rule never carries it.
    /// </summary>
    public enum A11yLevel
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>WCAG level A.</summary>
        A = 1,

        /// <summary>WCAG level AA.</summary>
        AA = 2
    }
}
