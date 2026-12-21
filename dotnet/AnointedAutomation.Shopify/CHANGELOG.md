# Changelog: AnointedAutomation.Shopify

## 4.0.0 (unreleased, breaking)

Recompile callers after updating their arguments. Pass (Attempt, ThrottledRounds) as progress to ShopifyRetryPolicy.OnResponse. Pass (StatusCode, Body, Response) as answer to ShopifyGraphQlFinalResult. EnumerateNodesAsync and ReadResultsAsync now check arguments at call time. Network requests still wait for enumeration.

- `ShopifyGid.EnsureGidTrimmed` throws instead of inventing an empty gid (#933): `ArgumentNullException` for a null id and
  `ArgumentException` for a blank one. Before, either returned `gid://shopify/{resource}/`, which names no record. Pass a
  real id, or check for null before the call.

## 3.1.0 (additive)

No behaviour change for existing callers (API AnointedAutomation-API#1156 prerequisite, #683).

- `ShopifyGraphQlClient.SendFinalAsync` returns a `ShopifyGraphQlFinalResult` (outcome, last status, raw body, parsed envelope) for any final answer instead of throwing. `SendAsync` is now built on it and still throws as before.
- `ShopifyGraphQlClientOptions.ResendGuard` (`IShopifyResendGuard`, `ShopifyResendReason`): the consumer vetoes any resend the retry policy decided on.
- `ShopifyGraphQlClientOptions.LogSink` (`IShopifyGraphQlLogSink`, `ShopifyGraphQlLogEvent`, `ShopifyGraphQlLogKind`): the consumer receives every log row the client would write, and the client then writes none itself.
- `ShopifyBucketPriority` (Interactive, Background); `ShopifyGraphQlRequest.Priority` and `MaxPreSendWait`; `ShopifyCostBucket.Reserve(cost, now, priority, maxWait)`, `TryReserve` and `Release(cost, priority)`. The existing `Reserve` and `Release` overloads are Background.
- `ShopifyCallOutcome` gains `Answered` (result only) and `NotSent`; `ShopifyGraphQlException.RetryNotBefore` and a constructor taking it.

## 3.0.0 (breaking)

Logging (#591): the package logs only through `AnointedAutomation.Logging` (`LogMessage`), never `Microsoft.Extensions.Logging`. It no longer references `Microsoft.Extensions.Logging.Abstractions`.

- `ShopifyGraphQlClient(HttpClient, IShopifyStoreContext[, options])`, `ShopifyBulkOperationRunner(ShopifyGraphQlClient, HttpClient[, options])` and `ShopifyWebhookRegistrar(ShopifyGraphQlClient)` no longer take an `ILogger`. Drop that argument.
- Every log line is now a `LogMessage` at the same level (Information, Warning, Error, Critical) with the full exception; route them by subscribing to `LogMessage.LogAdded`. No token or key is logged.

Compiled with nullable reference types enabled (nullable was disabled before). Consumers with nullable enabled can see new warnings, and `TreatWarningsAsErrors` makes them errors.

- Entities (`Order`, `Customer`, `Product`, `Address`, every REST object): each scalar and reference property that Shopify may omit or null is now nullable (`string?`, a nested entity `T?`). Collections the constructor fills stay non-null. Read nested objects with a null check or `?.`.
- `ShopifyGraphQlClientOptions` and `ShopifyBulkOperationRunnerOptions`: every collaborator property is now a `required` non-nullable member, so an object initializer that omits one no longer compiles (before, the constructor threw `ArgumentException` at run time). Use `Standard(...)`.
- `ShopifyGraphQlRequest(string query, IReadOnlyDictionary<string, object?>? variables)`: values may be null (a GraphQL variable can be null); build the dictionary as `Dictionary<string, object?>`. `ShopifyPager.EnumerateNodesAsync` and `ShopifyCatalogOperations.Enumerate*Async` take the same nullable dictionary or `string? search`.
- `ShopifyGraphQlResponse.ErrorSummary` is `string?` and `Cost` is `ShopifyQueryCost?`; `ShopifyGraphQlException.Reason` is `string?` and its constructor takes `string? reason, Exception? inner`.
- `ShopifyBulkOperation`: `Type`, `ErrorCode`, `Url`, `PartialDataUrl`, `ResultUrl` are `string?`; `ShopifyBulkOperationRunner.GetAsync` and `GetCurrentAsync` return `ShopifyBulkOperation?`. `ShopifyStagedTarget.ResourceUrl` is `string?`.
- `ShopifyPageInfo.EndCursor` and `ShopifyRetryDecision.Reason` are `string?`; `ShopifyPager.WalkAsync` takes `Func<string?, Task<ShopifyPageInfo>>`.
- `ShopifyWebhookOutcome.SubscriptionId` and `Error` are `string?`. `ShopifyWebhookRegistrar.ListAsync` throws `InvalidOperationException` for a subscription without id, topic or uri (before it passed null on).
- `ShopifyGid` parsers accept `string?` (`TryParse` has `[NotNullWhen(true)] out string? resource`); `ShopifyMoney.TryRead` has `[NotNullWhen(true)] out string? currency`.
- `ShopifyCatalogOperations.ExecuteAsync<T>` returns `Task<T?>`; a null node in `Enumerate*Async` now throws `InvalidOperationException`. `ShopifyMetafieldsSetInput.Type`, `ShopifyInventorySetQuantitiesInput.ReferenceDocumentUri` and `SellingPlanGroupCreate(resources)` are nullable.
- `ShopifyCostBucket.EstimateCost`, `ShopifyIdempotency.UsesDirective`, `ShopifyGraphQlErrors.OperationName` and `ShopifyWebhookHmac.Verify(..., string? hmacHeader, ...)` accept null.
- `FalseToNullConverter` overrides match `JsonConverter`. XML doc fixes only otherwise.

## 2.0.0 (breaking)

Money readers no longer fabricate values. Missing or invalid financial data is an explicit failure.

- `ShopifyMoney.Read(parent, setName)` now throws `FormatException` naming the field (`<setName>.shopMoney`,
  `<setName>.shopMoney.amount` or `<setName>.shopMoney.currencyCode`) when the MoneyBag is missing, the amount is missing
  or unparseable, or the currency is missing or empty. Before it returned `(0, "")`, `0` or `""`.
- New `ShopifyMoney.TryRead(parent, setName, out decimal amount, out string currency)`: false on the same failures.
- New `ShopifyMoney.TryReadAmount(parent, setName, out decimal amount)`: decimal amount only, false when missing or unparseable.
- Unchanged: `ReadAmountDoubleOrZero`, `ReadAmountDoubleOrFlatOrZero` (zero is in the name) and `ReadCurrencyOrNull`.

Migration:

```csharp
// Before (1.x): a missing total silently became 0
(decimal amount, string currency) = ShopifyMoney.Read(order, "totalPriceSet");

// After (2.0.0): handle the miss explicitly
if (!ShopifyMoney.TryRead(order, "totalPriceSet", out decimal amount, out string currency))
{
    logger.LogError("Order {OrderId} has no readable totalPriceSet", orderId);
    return;
}

// Or let it throw when the data must be present
(decimal amount, string currency) = ShopifyMoney.Read(order, "totalPriceSet"); // FormatException on a miss
```
