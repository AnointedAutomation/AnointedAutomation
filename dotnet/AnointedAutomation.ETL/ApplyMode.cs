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
}
