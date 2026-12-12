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

    /// <summary>
    /// Whether a rule's check failed or needs a person to look. <see cref="None"/> is the undetermined value (the enum
    /// convention for value 0); a finding never carries it.
    /// </summary>
    public enum A11yStatus
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>The rule failed on the page.</summary>
        Failed = 1,

        /// <summary>The rule cannot decide without a person or a browser; the page needs review.</summary>
        NeedsReview = 2
    }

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
