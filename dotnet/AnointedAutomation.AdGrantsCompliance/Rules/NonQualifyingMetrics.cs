// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance.Rules
{
    /// <summary>
    /// The words that mark a conversion action as a non-qualifying metric: page views, visits, time on site and scroll.
    /// The account management policy says such a metric must be kept out of Conversions and filed in the Other
    /// category. The list is data in this one place, with its policy page, so a rule and a report never disagree.
    /// </summary>
    public static class NonQualifyingMetrics
    {
        private static readonly IReadOnlyList<string> ReadOnlyTerms;

        private static readonly string[] Terms =
        {
            "page view",
            "pageview",
            "homepage",
            "visit",
            "time on site",
            "time-on-site",
            "scroll",
        };

        static NonQualifyingMetrics()
        {
            ReadOnlyTerms = Array.AsReadOnly(Terms);
        }

        /// <summary>The policy page the terms come from.</summary>
        public static PolicySource Source { get { return PolicySources.AccountManagement; } }

        /// <summary>The default terms, lowercase, compared against the lowercase name and type of an action.</summary>
        public static IReadOnlyList<string> Words { get { return ReadOnlyTerms; } }
    }
}
