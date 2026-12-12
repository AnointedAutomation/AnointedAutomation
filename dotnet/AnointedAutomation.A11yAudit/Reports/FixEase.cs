// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.A11yAudit
{
    /// <summary>
    /// How much work a fix takes a content editor in a CMS, so a report can rank the easy fixes above the hard ones.
    /// <see cref="None"/> is the undetermined value (the enum convention for value 0); a plain-language row never
    /// carries it, because every row says how hard its fix is.
    /// </summary>
    public enum FixEase
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>A content editor fixes it in the page editor in a minute or two.</summary>
        Easy = 1,

        /// <summary>A content editor fixes it, but it takes a few steps or a site-wide change.</summary>
        Medium = 2,

        /// <summary>A developer must change the template or the code.</summary>
        Hard = 3
    }
}
