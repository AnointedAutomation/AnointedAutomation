// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL
{
    /// <summary>Describes adapter capabilities for planning/validation.</summary>
    public sealed class AdapterCapabilities
    {
        /// <summary>Creates capabilities.</summary>
        public AdapterCapabilities(bool canRead, bool canWrite, bool supportsDryRun, bool supportsResumeByKey, bool supportsTransactions, bool supportsUpsert)
        {
            CanRead = canRead;
            CanWrite = canWrite;
            SupportsDryRun = supportsDryRun;
            SupportsResumeByKey = supportsResumeByKey;
            SupportsTransactions = supportsTransactions;
            SupportsUpsert = supportsUpsert;
        }

        /// <summary>Can read.</summary>
        public bool CanRead { get; }
        /// <summary>Can write.</summary>
        public bool CanWrite { get; }
        /// <summary>Supports dry-run (no writes).</summary>
        public bool SupportsDryRun { get; }
        /// <summary>Supports resume by stable key.</summary>
        public bool SupportsResumeByKey { get; }
        /// <summary>Supports transaction scope.</summary>
        public bool SupportsTransactions { get; }
        /// <summary>Supports upsert.</summary>
        public bool SupportsUpsert { get; }
    }

    /// <summary>Reads records from a source.</summary>
    public interface IRecordSource : IAsyncDisposable
    {
        /// <summary>Capabilities.</summary>
        AdapterCapabilities Capabilities { get; }
        /// <summary>Streams records in deterministic order.</summary>
        IAsyncEnumerable<MigrationRecord> ReadAsync(CancellationToken cancellationToken);
    }

    /// <summary>Writes records to a target.</summary>
    public interface IRecordTarget : IAsyncDisposable
    {
        /// <summary>Capabilities.</summary>
        AdapterCapabilities Capabilities { get; }
        /// <summary>Aborts without publishing partial output where possible.</summary>
        Task AbortAsync(CancellationToken cancellationToken);
        /// <summary>Commits/finalizes (e.g. atomic file move).</summary>
        Task CompleteAsync(CancellationToken cancellationToken);
        /// <summary>Prepares target for a run (no DDL).</summary>
        Task PrepareAsync(CancellationToken cancellationToken);
        /// <summary>Writes a batch. Returns per-row outcomes in same order as input.</summary>
        Task<IReadOnlyList<RecordOutcome>> WriteBatchAsync(IReadOnlyList<MigrationRecord> batch, bool dryRun, CancellationToken cancellationToken);
    }
}
