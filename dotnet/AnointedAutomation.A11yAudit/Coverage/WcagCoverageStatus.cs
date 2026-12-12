// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.A11yAudit
{
    /// <summary>
    /// How far the kit checks one WCAG 2.2 success criterion from static HTML. <see cref="None"/> is the undetermined
    /// value (the enum convention for value 0); a coverage row never carries it.
    /// </summary>
    public enum WcagCoverageStatus
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>A native rule decides the criterion from the HTML.</summary>
        Checked = 1,

        /// <summary>A native rule decides part of the criterion, or asks a person to confirm the rest.</summary>
        PartlyChecked = 2,

        /// <summary>No static check can decide it, so a person or a browser must.</summary>
        NeedsManualReview = 3
    }
}
