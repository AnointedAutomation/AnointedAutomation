// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.DataMigration
{
    /// <summary>How the surviving record of an accepted duplicate group is chosen.</summary>
    public enum SurvivorPolicy
    {
        /// <summary>The policy was not specified.</summary>
        Unknown = 0,
        /// <summary>The first record in stable source order survives.</summary>
        KeepFirst = 1,
        /// <summary>The last record in stable source order survives.</summary>
        KeepLast = 2,
        /// <summary>The record with the highest fuzzy score survives.</summary>
        KeepHighestScore = 3,
        /// <summary>A reviewer must pick the survivor; nothing is merged automatically.</summary>
        Manual = 4,
    }
}
