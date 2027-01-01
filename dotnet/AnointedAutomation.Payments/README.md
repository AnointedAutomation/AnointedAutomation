# AnointedAutomation.Payments

Jesus is King ✝️

Provider-neutral payment records: an immutable gateway transaction that carries our reference and the provider's
reference, one finite state machine that is the only way it changes state, and a reconciler that polls provider
status and expires stale attempts. No timer, no clock reads and no database code; the caller owns wiring, scheduling
and storage.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.Payments.svg)](https://www.nuget.org/packages/AnointedAutomation.Payments) [![Downloads](https://img.shields.io/nuget/dt/AnointedAutomation.Payments.svg)](https://www.nuget.org/packages/AnointedAutomation.Payments)

## Installation

```bash
dotnet add package AnointedAutomation.Payments
```

- Target framework: `net10.0`
- Dependencies: AnointedAutomation.Enums, AnointedAutomation.Logging, AnointedAutomation.StateMachines

## Gateway transactions

`GatewayTransaction` is the shared record of one payment attempt: our internal reference (`gtx_` plus 26 Crockford
base32 characters from 16 random bytes), the provider's reference, the amount in minor units, the ISO 4217 currency
and the lifecycle state. It is immutable; every change returns a new instance with `Version + 1`, so a store can
replace it with optimistic concurrency (`IGatewayTransactionStore.TryReplaceAsync`).

```csharp
using System;
using System.Collections.Generic;
using AnointedAutomation.Enums;
using AnointedAutomation.Payments.Transactions;

GatewayTransaction transaction = GatewayTransactionLifecycle.Create(
    PaymentProvider.Stripe,
    1999,
    "USD",
    DateTime.UtcNow,
    TimeSpan.FromMinutes(30),
    new Dictionary<string, string> { ["orderId"] = "A-1001" });

GatewayTransitionOutcome accepted = GatewayTransactionLifecycle.Apply(
    transaction,
    GatewayTransactionTrigger.ProviderAccepted,
    DateTime.UtcNow,
    null);

transaction = accepted.Transaction;
```

### States and transitions

| From | Trigger | To |
|---|---|---|
| `Created` | `ProviderAccepted` | `Pending` |
| `Created` | `ProviderSucceeded` | `Succeeded` |
| `Created` | `ProviderFailed` | `Failed` |
| `Created` | `Expire` | `Expired` |
| `Created` | `Cancel` | `Cancelled` |
| `Pending` | `ProviderSucceeded` | `Succeeded` |
| `Pending` | `ProviderFailed` | `Failed` |
| `Pending` | `Expire` | `Expired` |
| `Pending` | `Cancel` | `Cancelled` |
| `Expired` | `ProviderSucceeded` | `Succeeded` |
| `Succeeded` | `RefundPartial` | `PartiallyRefunded` |
| `Succeeded` | `RefundFull` | `Refunded` |
| `PartiallyRefunded` | `RefundPartial` | `PartiallyRefunded` |
| `PartiallyRefunded` | `RefundFull` | `Refunded` |

`Failed`, `Cancelled` and `Refunded` are terminal. `Expired` is not: a provider success that arrives after expiry
moves the attempt to `Succeeded` and sets `IsLateSuccess` on the outcome so the caller can alert a human. Any pair not
in the table is rejected as a not-applied outcome with the reason `<From> does not accept <Trigger>`, never thrown.

Refunds use `GatewayTransactionLifecycle.ApplyRefund`, which tracks `AmountRefunded` and rejects an over-refund with
the reason `refund exceeds remaining amount`. `AttachExternalReference` sets the provider's reference once; the same
value is a no-op and a different value throws, because a provider reference is never overwritten.

## Reconciling pending payments

Providers without reliable webhooks leave attempts waiting in `Created` or `Pending`. `PendingTransactionReconciler`
does one bounded pass on demand: it pages the store with keyset paging on `InternalReference`, asks the provider
for each attempt's status through `IPaymentStatusSource`, applies the answer through `GatewayTransactionLifecycle`,
and expires attempts past their lifetime only after that query. A provider success found on an expired attempt is
applied as success, never lost. A success whose amount or currency differs from the record is not applied; it is
counted in `AmountMismatches` and logged at Error so a human decides.

The reconciler has no timer and reads no clock: the caller passes `nowUtc` and schedules `RunOnceAsync`. All tunables
(`PageSize`, `QueryTimeout`, `MaxPagesPerRun`) are required options without defaults. Here is a hosted service
example:

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Payments.Reconciliation;
using Microsoft.Extensions.Hosting;

public sealed class PaymentReconcileService(
    PendingTransactionReconciler reconciler,
    TimeSpan interval) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using PeriodicTimer timer = new PeriodicTimer(interval);
        do
        {
            ReconcileRunReport report = await reconciler.RunOnceAsync(DateTime.UtcNow, stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
```

Register your `IGatewayTransactionStore` and one `IPaymentStatusSource` per provider, then construct the reconciler
with `new ReconcilerOptions(pageSize: 100, queryTimeout: TimeSpan.FromSeconds(10), maxPagesPerRun: 10)` and register
the hosted service with `services.AddHostedService<PaymentReconcileService>()` (or run `RunOnceAsync` from a cron or
job queue).

## API overview

Namespace: `AnointedAutomation.Payments.Transactions`.

| Type | Kind | Purpose |
|---|---|---|
| `GatewayTransactionState` | enum | `Created`, `Pending`, `Succeeded`, `Failed`, `Expired`, `Cancelled`, `PartiallyRefunded`, `Refunded`. |
| `GatewayTransactionTrigger` | enum | `ProviderAccepted`, `ProviderSucceeded`, `ProviderFailed`, `Expire`, `Cancel`, `RefundPartial`, `RefundFull`. |
| `GatewayTransaction` | sealed class | The immutable record: references, provider, amount, currency, state, timestamps, version and metadata. |
| `GatewayTransitionOutcome` | sealed class | `Applied`, `Transaction`, `From`, `RejectionReason` and `IsLateSuccess`. |
| `InternalReferenceGenerator` | static class | `Next()` and `IsValid(reference)`. |
| `GatewayTransactionLifecycle` | static class | `Definition`, `Create`, `Apply`, `ApplyRefund` and `AttachExternalReference`. |
| `IGatewayTransactionStore` | interface | `InsertAsync`, `FindByInternalReferenceAsync`, `FindByExternalReferenceAsync`, `TryReplaceAsync` and `ListByStatesAsync`. |
| `ProviderPaymentState` | enum | `Unknown`, `Accepted`, `Succeeded`, `Failed`. |
| `ProviderStatusSnapshot` | sealed class | The provider's answer: state, external reference, amount paid, currency and failure code. |
| `IPaymentStatusSource` | interface | `Provider` and `QueryStatusAsync(internalReference, externalReference, cancellationToken)`. |
| `ReconcilerOptions` | sealed class | Required `PageSize` (1 to 500), `QueryTimeout` (over zero up to 5 minutes) and `MaxPagesPerRun` (one or more). |
| `ReconcileRunReport` | sealed class | `Checked`, `Succeeded`, `Failed`, `Accepted`, `Expired`, `Unchanged`, `Conflicts`, `Errors`, `AmountMismatches`, `SkippedNoSource`, `PagesRead` and `MoreRemaining`. |
| `PendingTransactionReconciler` | sealed class | `RunOnceAsync(nowUtc, cancellationToken)` runs one bounded pass. |

`ProviderPaymentState` through `PendingTransactionReconciler` are in namespace `AnointedAutomation.Payments.Reconciliation`; the other types are in `AnointedAutomation.Payments.Transactions`.

The store is an interface the caller implements; see the XML docs on `IGatewayTransactionStore` for the required
unique and compound indexes and the keyset paging contract.

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.
