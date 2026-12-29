# AnointedAutomation.Repository.Relational

Provider-neutral ADO.NET command helpers and capability declarations for .NET 10. MIT licensed. No database driver or ORM dependency.

| Operation | Contract |
| --- | --- |
| RelationalCommand.AddInput | Bind a trusted provider parameter name and explicit DbType. A null value becomes DBNull.Value. Optional size and precision must be positive. Scale may be zero and cannot exceed a supplied precision. |
| RelationalCommand.StreamAsync | Lazily read the first result in sequential order up to a positive row limit. Set a positive command timeout in seconds. Pass cancellation to execution and every read. |
| Ownership | Enumeration disposes the reader on completion, cancellation, mapper failure or early exit. The caller owns the command, transaction and connection. |
| Provider features | This version provides no SQL generation, identifier quoting, pagination, transaction management, schema operations or native bulk support. |

## Capability matrix

Every repository provider package declares support for each `RepositoryCapability` through a `ProviderCapabilityMatrix`:

| Type | Contract |
| --- | --- |
| `RepositoryCapability` | The cross-provider conformance capabilities: connection and tenant lifecycle, cancellation and timeouts, typed parameter and identifier safety, optional ORM and arbitrary schema, bounded streaming and keyset paging, exact and estimated totals, typed CRUD and conditional concurrency, native bulk reconciliation, transactions and isolation, audit history, index and schema metadata, and opt-in queues. `Unknown` cannot be declared. |
| `CapabilityDeclaration` | One provider's support level for one capability. `Supported` or `Unsupported`; an unsupported declaration must state its reason. |
| `ProviderCapabilityMatrix` | The provider's declarations. `Supports(capability)` returns true only for a supported capability, `DeclarationFor(capability)` returns the declaration and fails when the provider did not declare it, and `Require(capability)` throws `UnsupportedRepositoryCapabilityException` for an unsupported capability. |
| `UnsupportedRepositoryCapabilityException` | Carries the provider name, the capability and the declared reason, so a missing feature is never silent. |

```csharp
using AnointedAutomation.Repository.Relational;

if (matrix.Supports(RepositoryCapability.KeysetPagination))
{
    // use the provider's keyset paging API
}
else
{
    CapabilityDeclaration declaration = matrix.DeclarationFor(RepositoryCapability.KeysetPagination);
    logger.LogWarning("{Provider} does not support keyset paging: {Reason}", matrix.ProviderName, declaration.Reason);
}
```

    // connection is an open DbConnection. This example uses a named-parameter dialect.
    await using DbCommand command = connection.CreateCommand();
    command.CommandText = "SELECT Id FROM Orders WHERE TenantId = @tenant ORDER BY Id";
    command.AddInput("@tenant", DbType.Int32, tenantId);
    await foreach (int id in command.StreamAsync(100, 15, row => row.GetInt32(0), cancellationToken))
    {
        await consume(id, cancellationToken);
    }

Use trusted SQL and placeholders supported by the provider. Keep identifiers out of user input.
The limit bounds client reads only. Use provider-side limits for query cost.
Read fields in ordinal order and return detached values. Do not retain the reader.
Use one command per operation. Enumeration changes its timeout and each enumeration re-executes it.
Cancellation and timeout enforcement depend on the provider. Exceptions propagate to the caller.
