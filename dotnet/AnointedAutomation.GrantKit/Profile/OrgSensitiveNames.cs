// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.GrantKit.Profile
{
    /// <summary>
    /// The one list of profile names that hold sensitive data. The load keeps them apart and the mapper decides what a
    /// report may read from here, so the two never disagree.
    /// </summary>
    internal static class OrgSensitiveNames
    {
        /// <summary>The name of the object that holds the demographic values.</summary>
        internal const string Demographics = "demographics";

        /// <summary>A path segment that enters the demographic object.</summary>
        internal const string DemographicsDot = "demographics.";

        /// <summary>A path segment that indexes the demographic value.</summary>
        internal const string DemographicsIndex = "demographics[";

        /// <summary>Every sensitive top-level name, in the order the load keeps them.</summary>
        internal static readonly string[] All =
        {
            Demographics, "race", "ethnicity", "gender", "disability",
        };

        /// <summary>Tells whether a top-level profile name is sensitive.</summary>
        /// <param name="name">The profile name. Not null.</param>
        /// <returns>True when the name holds sensitive data.</returns>
        internal static bool IsName(string name)
        {
            for (int i = 0; i < All.Length; i++)
            {
                if (string.Equals(name, All[i], StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
