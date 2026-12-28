// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.DataMigration
{
    /// <summary>The decision a reviewer applies to one matched record group.</summary>
    public enum ReviewDecision
    {
        /// <summary>No decision has been made yet.</summary>
        Unknown = 0,
        /// <summary>Accept the group as duplicates and apply the chosen survivor.</summary>
        Accept = 1,
        /// <summary>Reject the group; the records are not duplicates.</summary>
        Reject = 2,
        /// <summary>Mark the group ambiguous; the top candidates are too close to call.</summary>
        Ambiguous = 3,
        /// <summary>Defer the group to a later review cycle.</summary>
        Defer = 4,
    }
}
