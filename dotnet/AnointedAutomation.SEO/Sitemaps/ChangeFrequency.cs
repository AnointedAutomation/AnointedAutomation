// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.SEO.Sitemaps
{
    /// <summary>
    /// Change frequency of a sitemap entry. <see cref="None"/> means the entry does not say, and the value 0 is the
    /// undetermined member the enum convention requires; it is never written to the XML.
    /// </summary>
    public enum ChangeFrequency
    {
        /// <summary>Not stated (the element is omitted).</summary>
        None = 0,

        /// <summary><c>always</c>.</summary>
        Always = 1,

        /// <summary><c>hourly</c>.</summary>
        Hourly = 2,

        /// <summary><c>daily</c>.</summary>
        Daily = 3,

        /// <summary><c>weekly</c>.</summary>
        Weekly = 4,

        /// <summary><c>monthly</c>.</summary>
        Monthly = 5,

        /// <summary><c>yearly</c>.</summary>
        Yearly = 6,

        /// <summary><c>never</c>.</summary>
        Never = 7
    }
}
