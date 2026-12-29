// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Repository.Relational;

/// <summary>
/// A capability in the cross-provider repository conformance matrix. Providers declare each
/// capability as supported or unsupported with <see cref="ProviderCapabilityMatrix"/> so callers
/// check support instead of assuming provider parity.
/// </summary>
public enum RepositoryCapability
{
    /// <summary>The capability was not determined and cannot be declared.</summary>
    Unknown = 0,

    /// <summary>Opens, tests and disposes connections through the provider package.</summary>
    ConnectionLifecycle = 1,

    /// <summary>Scopes repository operations to a tenant with a documented lifecycle.</summary>
    ScopedTenantLifecycle = 2,

    /// <summary>Accepts cancellation tokens and exposes bounded timeouts on operations.</summary>
    CancellationAndTimeouts = 3,

    /// <summary>Binds typed parameter values without adding them to query text.</summary>
    TypedParameterSafety = 4,

    /// <summary>Validates or quotes identifiers through a provider helper.</summary>
    IdentifierSafety = 5,

    /// <summary>Works on an existing ORM such as Entity Framework Core.</summary>
    OptionalOrm = 6,

    /// <summary>Maps an arbitrary caller-defined schema or model.</summary>
    ArbitrarySchema = 7,

    /// <summary>Streams rows with a positive client-side bound.</summary>
    BoundedStreaming = 8,

    /// <summary>Pages by a unique key after a cursor without an offset.</summary>
    KeysetPagination = 9,

    /// <summary>Returns an exact count of matching rows.</summary>
    ExactTotals = 10,

    /// <summary>Returns an estimated count from store metadata.</summary>
    EstimatedTotals = 11,

    /// <summary>Provides typed create, read, update and delete operations.</summary>
    TypedCrud = 12,

    /// <summary>Provides atomic conditional writes or optimistic concurrency checks.</summary>
    ConditionalConcurrency = 13,

    /// <summary>Reconciles native bulk writes with per-row outcome reporting.</summary>
    NativeBulkReconciliation = 14,

    /// <summary>Runs multiple operations in a transaction with commit and rollback.</summary>
    Transactions = 15,

    /// <summary>Lets the caller choose the transaction isolation level.</summary>
    TransactionIsolation = 16,

    /// <summary>Stamps audit timestamps or records a change history.</summary>
    AuditHistory = 17,

    /// <summary>Reads or manages index metadata.</summary>
    IndexMetadata = 18,

    /// <summary>Reads table, column, key or schema metadata.</summary>
    SchemaMetadata = 19,

    /// <summary>Provides an opt-in leased or claimed work queue.</summary>
    OptInQueues = 20,
}
