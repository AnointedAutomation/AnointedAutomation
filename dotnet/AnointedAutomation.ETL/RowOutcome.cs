// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.ETL
{

    /// <summary>The final accounted outcome for one source row.</summary>
    public enum RowOutcome
    {
        /// <summary>The outcome was not determined.</summary>
        Unknown = 0,
        /// <summary>Row was written to the target.</summary>
        Written = 1,
        /// <summary>Row was skipped by explicit policy.</summary>
        Skipped = 2,
        /// <summary>Row was quarantined for review.</summary>
        Quarantined = 3,
        /// <summary>Row was ambiguous and requires review.</summary>
        Ambiguous = 4,
        /// <summary>Row failed validation or apply.</summary>
        Failed = 5,
        /// <summary>Target write outcome is unknown and must be reconciled before retry.</summary>
        Unresolved = 6
    }
}
