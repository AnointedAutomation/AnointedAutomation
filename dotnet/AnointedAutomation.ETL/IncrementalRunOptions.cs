// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

namespace AnointedAutomation.ETL
{
    /// <summary>Options for one incremental or backfill run.</summary>
    public sealed class IncrementalRunOptions
    {
        /// <summary>Creates options.</summary>
        /// <param name="dryRun">True to perform zero target writes.</param>
        /// <param name="allowResume">True to load and save incremental checkpoints.</param>
        /// <param name="expectedSourceFingerprint">Expected source fingerprint; required for non-dry runs.</param>
        /// <param name="startCursor">First cursor to read when no checkpoint exists; null when resuming.</param>
        /// <param name="expectedPlanHash">Expected incremental plan hash; required for non-dry runs.</param>
        public IncrementalRunOptions(bool dryRun, bool allowResume, string? expectedSourceFingerprint, IncrementalCursor? startCursor, string? expectedPlanHash)
        {
            DryRun = dryRun;
            AllowResume = allowResume;
            ExpectedSourceFingerprint = expectedSourceFingerprint;
            StartCursor = startCursor;
            ExpectedPlanHash = expectedPlanHash;
        }

        /// <summary>Gets whether target writes are forbidden.</summary>
        public bool DryRun { get; }

        /// <summary>Gets whether checkpoint load/save is allowed.</summary>
        public bool AllowResume { get; }

        /// <summary>Gets the expected source fingerprint.</summary>
        public string? ExpectedSourceFingerprint { get; }

        /// <summary>Gets the first cursor for a run without a checkpoint, or null.</summary>
        public IncrementalCursor? StartCursor { get; }

        /// <summary>Gets the expected incremental plan hash.</summary>
        public string? ExpectedPlanHash { get; }
    }

}
