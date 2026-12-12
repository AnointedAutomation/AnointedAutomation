// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>How much a finding matters. <see cref="Unknown"/> is the undetermined value and is never written by a
    /// map.</summary>
    public enum FindingSeverity
    {
        /// <summary>Not determined.</summary>
        Unknown = 0,

        /// <summary>Not determined, the name the renderer tests use for the same value as <see cref="Unknown"/>.</summary>
        None = 0,

        /// <summary>Worth knowing, and nothing is wrong.</summary>
        Info = 1,

        /// <summary>The report renders, and the funder may expect more.</summary>
        Warning = 2,

        /// <summary>The report does not meet the funder's rule.</summary>
        Error = 3
    }
}
