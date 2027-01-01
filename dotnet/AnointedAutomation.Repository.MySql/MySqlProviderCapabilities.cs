// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Repository.Relational;
using System.Collections.Generic;

namespace AnointedAutomation.Repository.MySql;

/// <summary>
/// The capability matrix that <see cref="MySqlHelper"/> and <see cref="GenericRepository{T}"/>
/// declare for cross-provider conformance. Callers check <see cref="ProviderCapabilityMatrix.Supports"/>
/// before relying on a capability, and unsupported capabilities state why.
/// </summary>
public static class MySqlProviderCapabilities
{
    /// <summary>The provider name used in conformance reports and errors.</summary>
    public const string ProviderName = "AnointedAutomation.Repository.MySql";

    private static readonly ProviderCapabilityMatrix MatrixValue = new ProviderCapabilityMatrix(
        ProviderName,
        new CapabilityDeclaration[]
        {
            new CapabilityDeclaration(RepositoryCapability.ConnectionLifecycle, RepositoryCapabilitySupport.Supported),
            new CapabilityDeclaration(RepositoryCapability.ScopedTenantLifecycle, RepositoryCapabilitySupport.Unsupported, "Each DbContext uses one fixed connection string; the package has no tenant scope."),
            new CapabilityDeclaration(RepositoryCapability.CancellationAndTimeouts, RepositoryCapabilitySupport.Unsupported, "Repository and helper methods take no CancellationToken and expose no command timeout."),
            new CapabilityDeclaration(RepositoryCapability.TypedParameterSafety, RepositoryCapabilitySupport.Supported),
            new CapabilityDeclaration(RepositoryCapability.IdentifierSafety, RepositoryCapabilitySupport.Unsupported, "Raw SQL text is caller-owned; the package has no identifier quoting or validation helper."),
            new CapabilityDeclaration(RepositoryCapability.OptionalOrm, RepositoryCapabilitySupport.Supported),
            new CapabilityDeclaration(RepositoryCapability.ArbitrarySchema, RepositoryCapabilitySupport.Supported),
            new CapabilityDeclaration(RepositoryCapability.BoundedStreaming, RepositoryCapabilitySupport.Unsupported, "Queries materialize full lists; GetPagedAsync bounds rows only by offset and take."),
            new CapabilityDeclaration(RepositoryCapability.KeysetPagination, RepositoryCapabilitySupport.Unsupported, "Only offset paging with skip and take is available."),
            new CapabilityDeclaration(RepositoryCapability.ExactTotals, RepositoryCapabilitySupport.Supported),
            new CapabilityDeclaration(RepositoryCapability.EstimatedTotals, RepositoryCapabilitySupport.Unsupported, "The package exposes no estimated count operation."),
            new CapabilityDeclaration(RepositoryCapability.TypedCrud, RepositoryCapabilitySupport.Supported),
            new CapabilityDeclaration(RepositoryCapability.ConditionalConcurrency, RepositoryCapabilitySupport.Unsupported, "No conditional update or optimistic concurrency contract is provided."),
            new CapabilityDeclaration(RepositoryCapability.NativeBulkReconciliation, RepositoryCapabilitySupport.Unsupported, "AddRangeAsync and UpdateRangeAsync call SaveChanges, not a native bulk copy with per-row outcomes."),
            new CapabilityDeclaration(RepositoryCapability.Transactions, RepositoryCapabilitySupport.Supported),
            new CapabilityDeclaration(RepositoryCapability.TransactionIsolation, RepositoryCapabilitySupport.Unsupported, "ExecuteInTransactionAsync uses the default isolation level and takes no isolation parameter."),
            new CapabilityDeclaration(RepositoryCapability.AuditHistory, RepositoryCapabilitySupport.Unsupported, "The package includes no timestamped or history repository base."),
            new CapabilityDeclaration(RepositoryCapability.IndexMetadata, RepositoryCapabilitySupport.Unsupported, "The package exposes no index discovery or management API."),
            new CapabilityDeclaration(RepositoryCapability.SchemaMetadata, RepositoryCapabilitySupport.Unsupported, "GetTableNames returns table names only; no column, key or schema metadata is exposed."),
            new CapabilityDeclaration(RepositoryCapability.OptInQueues, RepositoryCapabilitySupport.Unsupported, "The package includes no queue abstraction."),
        });

    /// <summary>Gets this package's capability matrix.</summary>
    public static ProviderCapabilityMatrix Matrix => MatrixValue;
}
