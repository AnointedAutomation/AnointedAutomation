// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance.Rules
{
    /// <summary>
    /// The ten keywords the single keyword policy allows on their own, in the order the policy lists them. The list is
    /// data in this one place, with its policy page, so a rule and a report can never disagree about it.
    /// </summary>
    public static class SingleKeywordExceptions
    {
        private static readonly string[] ExceptionWords =
        {
            "charity",
            "charities",
            "donate",
            "donation",
            "ngo",
            "ngos",
            "nonprofit",
            "nonprofits",
            "volunteer",
            "volunteering",
        };

        private static readonly IReadOnlyList<string> ReadOnlyWords = Array.AsReadOnly(ExceptionWords);

        /// <summary>The documented exception words, lowercase, in the order the policy lists them.</summary>
        public static IReadOnlyList<string> Words { get { return ReadOnlyWords; } }

        /// <summary>The policy page the exception list comes from.</summary>
        public static PolicySource Source { get { return PolicySources.SingleWordKeywords; } }
    }
}
