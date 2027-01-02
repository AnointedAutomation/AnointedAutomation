// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.A11yAudit
{

    /// <summary>
    /// How much a finding blocks a person. Ordered from least to most severe so a caller can compare two findings.
    /// <see cref="None"/> is the undetermined value (the enum convention for value 0); a finding never carries it.
    /// </summary>
    public enum A11yImpact
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>A nuisance that does not stop anyone.</summary>
        Minor = 1,

        /// <summary>A barrier that makes part of a page harder to use.</summary>
        Moderate = 2,

        /// <summary>A barrier that stops a group of people from using part of a page.</summary>
        Serious = 3,

        /// <summary>A barrier that stops a group of people from using the page at all.</summary>
        Critical = 4
    }
}
