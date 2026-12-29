// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Repository.Relational;
using System.Collections.Generic;

namespace AnointedAutomation.Repository.Mongo;

/// <summary>
/// The capability matrix that <see cref="MongoHelper"/> and the repository base classes declare
/// for cross-provider conformance. Callers check <see cref="ProviderCapabilityMatrix.Supports"/>
/// before relying on a capability, and unsupported capabilities state why.
/// </summary>
public static class MongoProviderCapabilities
{
    /// <summary>The provider name used in conformance reports and errors.</summary>
    public const string ProviderName = "AnointedAutomation.Repository.Mongo";

    private static readonly ProviderCapabilityMatrix MatrixValue = new ProviderCapabilityMatrix(
        ProviderName,
        new CapabilityDeclaration[]
        {
            new CapabilityDeclaration(RepositoryCapability.ConnectionLifecycle, RepositoryCapabilitySupport.Supported),
            new CapabilityDeclaration(RepositoryCapability.ScopedTenantLifecycle, RepositoryCapabilitySupport.Unsupported, "Each helper uses one database from its connection string; the package has no tenant scope."),
            new CapabilityDeclaration(RepositoryCapability.CancellationAndTimeouts, RepositoryCapabilitySupport.Unsupported, "Many operations take a CancellationToken, but the helper exposes no command timeout contract and several base operations have no token overload."),
            new CapabilityDeclaration(RepositoryCapability.TypedParameterSafety, RepositoryCapabilitySupport.Supported),
            new CapabilityDeclaration(RepositoryCapability.IdentifierSafety, RepositoryCapabilitySupport.Supported),
            new CapabilityDeclaration(RepositoryCapability.OptionalOrm, RepositoryCapabilitySupport.Unsupported, "The package is a driver-level helper with no Entity Framework Core or ORM adapter."),
            new CapabilityDeclaration(RepositoryCapability.ArbitrarySchema, RepositoryCapabilitySupport.Supported),
            new CapabilityDeclaration(RepositoryCapability.BoundedStreaming, RepositoryCapabilitySupport.Supported),
            new CapabilityDeclaration(RepositoryCapability.KeysetPagination, RepositoryCapabilitySupport.Unsupported, "Paging uses skip and limit or page numbers; the package exposes no cursor or keyset API."),
            new CapabilityDeclaration(RepositoryCapability.ExactTotals, RepositoryCapabilitySupport.Supported),
            new CapabilityDeclaration(RepositoryCapability.EstimatedTotals, RepositoryCapabilitySupport.Supported),
            new CapabilityDeclaration(RepositoryCapability.TypedCrud, RepositoryCapabilitySupport.Supported),
            new CapabilityDeclaration(RepositoryCapability.ConditionalConcurrency, RepositoryCapabilitySupport.Supported),
            new CapabilityDeclaration(RepositoryCapability.NativeBulkReconciliation, RepositoryCapabilitySupport.Supported),
            new CapabilityDeclaration(RepositoryCapability.Transactions, RepositoryCapabilitySupport.Supported),
            new CapabilityDeclaration(RepositoryCapability.TransactionIsolation, RepositoryCapabilitySupport.Unsupported, "Transactions use the configured write and read concern; the package takes no isolation level parameter."),
            new CapabilityDeclaration(RepositoryCapability.AuditHistory, RepositoryCapabilitySupport.Supported),
            new CapabilityDeclaration(RepositoryCapability.IndexMetadata, RepositoryCapabilitySupport.Unsupported, "Indexes can be ensured and dropped, but the package exposes no index listing or metadata read."),
            new CapabilityDeclaration(RepositoryCapability.SchemaMetadata, RepositoryCapabilitySupport.Unsupported, "The store is schemaless and the package exposes collection existence only, not field schema."),
            new CapabilityDeclaration(RepositoryCapability.OptInQueues, RepositoryCapabilitySupport.Supported),
        });

    /// <summary>Gets this package's capability matrix.</summary>
    public static ProviderCapabilityMatrix Matrix => MatrixValue;
}
