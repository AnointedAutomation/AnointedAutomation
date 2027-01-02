// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.ETL
{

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
