// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.ETL.Cli
{
    /// <summary>Options for the secure local migration host.</summary>
    public sealed class MigrationHostOptions
    {
        /// <summary>Gets or sets the allowed hosts.</summary>
        public List<string> AllowedHosts { get; set; } = new List<string>();

        /// <summary>Gets or sets the allowed origins.</summary>
        public List<string> AllowedOrigins { get; set; } = new List<string>();

        /// <summary>Gets or sets the allowed filesystem roots.</summary>
        public List<string> AllowedPaths { get; set; } = new List<string>();

        /// <summary>Gets or sets the maximum concurrent jobs.</summary>
        public int MaxConcurrentJobs { get; set; } = 2;

        /// <summary>Gets or sets the time (UTC) when the per-session secret expires.</summary>
        public DateTimeOffset? SessionExpiresAt { get; set; }

        /// <summary>Gets or sets the per-session secret.</summary>
        public string SessionSecret { get; set; } = string.Empty;
    }
}
