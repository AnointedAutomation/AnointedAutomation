// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text.Json.Serialization;

namespace AnointedAutomation.ETL.Cli
{
    /// <summary>The lifecycle status of a migration job.</summary>
    public enum MigrationJobStatus
    {
        /// <summary>Not yet started.</summary>
        Pending = 0,
        /// <summary>Running.</summary>
        Running = 1,
        /// <summary>Completed successfully.</summary>
        Completed = 2,
        /// <summary>Failed.</summary>
        Failed = 3,
        /// <summary>Cancelled by the user.</summary>
        Cancelled = 4,
        /// <summary>Paused or awaiting resume.</summary>
        Paused = 5,
    }
}
