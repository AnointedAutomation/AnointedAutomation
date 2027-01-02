// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.ETL
{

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
}
