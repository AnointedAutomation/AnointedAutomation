// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.ETL
{
    /// <summary>How a run applies rows to the target.</summary>
    public enum ApplyMode
    {
        /// <summary>The mode was not specified.</summary>
        Unknown = 0,
        /// <summary>Insert rows that do not already exist; fail on existing target key.</summary>
        Insert = 1,
        /// <summary>Insert or update by stable target key; never delete.</summary>
        Upsert = 2
    }

    /// <summary>How duplicate source keys are handled.</summary>
    public enum DuplicatePolicy
    {
        /// <summary>The policy was not specified.</summary>
        Unknown = 0,
        /// <summary>Fail validation when duplicate keys exist.</summary>
        Error = 1,
        /// <summary>Quarantine duplicate groups for operator review.</summary>
        Quarantine = 2,
        /// <summary>Keep the first row in stable order and quarantine the rest.</summary>
        KeepFirst = 3
    }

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

    /// <summary>The run phase.</summary>
    public enum RunPhase
    {
        /// <summary>The phase was not determined.</summary>
        Unknown = 0,
        /// <summary>Discover source/target schema and capabilities.</summary>
        Discover = 1,
        /// <summary>Preview and profile without writing.</summary>
        Preview = 2,
        /// <summary>Validate mapping and duplicate policy.</summary>
        Validate = 3,
        /// <summary>Dry-run with zero target writes.</summary>
        DryRun = 4,
        /// <summary>Apply approved rows to target.</summary>
        Apply = 5,
        /// <summary>Verify counts and checksums as applicable.</summary>
        Verify = 6
    }
}
