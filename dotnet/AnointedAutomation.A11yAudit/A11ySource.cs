// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.A11yAudit
{

    /// <summary>
    /// Where a finding came from: a native rule of this kit, an imported axe-core JSON result, or both.
    /// <see cref="None"/> is the undetermined value (the enum convention for value 0); a finding never carries it.
    /// </summary>
    public enum A11ySource
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>A native rule of this kit.</summary>
        Native = 1,

        /// <summary>An axe-core JSON result.</summary>
        Axe = 2,

        /// <summary>A native rule and an axe-core result agree on the same element.</summary>
        Both = 3
    }
}
