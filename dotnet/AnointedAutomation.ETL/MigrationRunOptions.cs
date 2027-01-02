// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.DataMapper;
using AnointedAutomation.DataQuality;
using AnointedAutomation.Matching;

namespace AnointedAutomation.ETL
{
    /// <summary>Options controlling a migration run.</summary>
    public sealed class MigrationRunOptions
    {
        /// <summary>Creates options.</summary>
        public MigrationRunOptions(bool dryRun, bool allowResume, string? expectedSourceFingerprint, string? expectedPlanHash = null)
        {
            DryRun = dryRun;
            AllowResume = allowResume;
            ExpectedSourceFingerprint = expectedSourceFingerprint;
            ExpectedPlanHash = expectedPlanHash;
        }

        /// <summary>Gets whether resume from checkpoint is allowed.</summary>
        public bool AllowResume { get; }
        /// <summary>Gets whether target writes are forbidden.</summary>
        public bool DryRun { get; }
        /// <summary>Gets expected source fingerprint for revalidation.</summary>
        public string? ExpectedSourceFingerprint { get; }
        /// <summary>Gets expected plan hash for revalidation.</summary>
        public string? ExpectedPlanHash { get; }
    }
}
