// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Repository.Relational;

/// <summary>
/// Capability flags describing what a relational provider supports. Providers declare their
/// capabilities through <see cref="IRelationalCapabilities"/>; callers check before relying on
/// a feature instead of assuming parity. Unsupported capabilities must be reported explicitly,
/// never silently downgraded.
/// </summary>
[Flags]
public enum RelationalCapability
{
    /// <summary>No capabilities declared.</summary>
    None = 0,

    /// <summary>Multi-statement transactions with commit and rollback.</summary>
    Transactions = 1 << 0,

    /// <summary>Enforced unique constraints (primary keys and unique indexes).</summary>
    UniqueConstraints = 1 << 1,

    /// <summary>Schema and index discovery and management.</summary>
    SchemaManagement = 1 << 2,

    /// <summary>Native bulk insert/update/delete with partial outcome reporting.</summary>
    BulkOperations = 1 << 3,

    /// <summary>Durable atomic lease queue claims.</summary>
    QueueClaims = 1 << 4,

    /// <summary>Bounded asynchronous row streaming.</summary>
    Streaming = 1 << 5,

    /// <summary>Atomic upsert (insert or update in one statement).</summary>
    Upsert = 1 << 6,

    /// <summary>Atomic conditional writes (update only if a condition holds).</summary>
    AtomicConditionalWrites = 1 << 7,

    /// <summary>Optimistic concurrency through row versions or timestamps.</summary>
    OptimisticConcurrency = 1 << 8,

    /// <summary>Audit history and timestamped records.</summary>
    AuditHistory = 1 << 9,

    /// <summary>Foreign key constraints.</summary>
    ForeignKeys = 1 << 10,

    /// <summary>Keyset (cursor) pagination without OFFSET.</summary>
    KeysetPagination = 1 << 11,

    /// <summary>Native COPY or staged bulk load.</summary>
    StagedBulkLoad = 1 << 12,

    /// <summary>Query IDs and cost-bounded execution (warehouse providers).</summary>
    QueryCostBounding = 1 << 13,
}