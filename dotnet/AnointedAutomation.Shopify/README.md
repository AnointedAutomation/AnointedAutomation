# AnointedAutomation.Shopify

Jesus is King ✝️

Plain POCO models for the Shopify Admin REST API, with Newtonsoft.Json attributes. Customers, addresses, marketing consent, orders, line items, refunds, transactions, products, variants, images, fulfillments, fulfillment orders, inventory items and levels, locations, webhooks, price rules, gift cards, payouts, disputes and the rest of the REST resource set.

Models plus two small helpers: `ShopifyGid` (format and parse `gid://shopify/<Resource>/<id>`) and `ShopifyMoney` (read a GraphQL MoneyBag from a System.Text.Json `JsonElement`). Since 2.0.0 `ShopifyMoney.Read` throws a `FormatException` naming the missing field and `TryRead`/`TryReadAmount` return false; a missing or unparseable amount is never 0 (see `CHANGELOG.md`). Deserialize the JSON you already have:

```csharp
using AnointedAutomation.Shopify;
using Newtonsoft.Json;

Customer customer = JsonConvert.DeserializeObject<Customer>(json);
long? id = customer.Id;
```

- Target framework: `net10.0`
- Dependencies: `Newtonsoft.Json`, `AnointedAutomation.Serialization`, `AnointedAutomation.Logging` (every log goes through `LogMessage`; subscribe to `LogMessage.LogAdded` to route them)
- Namespace: `AnointedAutomation.Shopify` (converters in `AnointedAutomation.Shopify.Converters`)

## GraphQL client (`AnointedAutomation.Shopify.GraphQL`)

A transport-neutral Admin GraphQL client over your own `HttpClient`. Tenancy and token storage stay in your code: implement `IShopifyStoreContext` (shop domain, API version, access-token provider).

```csharp
using AnointedAutomation.Shopify.GraphQL;

ShopifyGraphQlClient client = new ShopifyGraphQlClient(httpClient, storeContext);
ShopifyGraphQlResponse shop = await client.QueryAsync(new ShopifyGraphQlRequest("query Shop { shop { name } }", null), ct);

await foreach (JsonElement order in ShopifyPager.EnumerateNodesAsync(client,
    "query Orders($first: Int!, $after: String) { orders(first: $first, after: $after) { nodes { id } pageInfo { hasNextPage endCursor } } }",
    null, data => data.GetProperty("orders"), 250, ct))
{
}
```

- `SendAsync` returns the raw envelope; `QueryAsync` throws on top-level errors without data; `MutateAsync` throws on `userErrors` and returns the payload.
- Pacing: `ShopifyCostBucket` (one per shop, `ShopifyCostBucketRegistry`) waits on `extensions.cost.throttleStatus` before each send.
- Retries (`ShopifyRetryPolicy`): 429 honors `Retry-After`; HTTP 200 `THROTTLED` waits what the bucket needs, on its own round budget; 5xx and network failures back off exponentially.
- A mutation is resent after a 5xx or network failure ONLY when it carries an `@idempotent` key (`ShopifyIdempotency`). Otherwise the client throws `ShopifyGraphQlException` with `Outcome = Indeterminate`: it may have applied, so read the store before acting again.
- `IShopifyRequestScheduler` wraps each send so you can plug in your own queue (default: run now). Cancellation is rethrown; every failure is logged with the operation name and status, never the token.

### Final answer without throwing, resend veto, delegated logging, priority (3.1.0, additive)

Existing code keeps working unchanged. Four opt-in additions for a consumer that owns its own queue, retries and central log:

- `SendFinalAsync` runs the same pacing and retries as `SendAsync` but never throws for an answer: the `ShopifyGraphQlFinalResult` carries the last `StatusCode` and raw `Body` (4xx and 5xx included), the parsed `Response` when the body is JSON, and an `Outcome`: `Answered` (2xx, not THROTTLED), `Failed` (any other final answer, THROTTLED included, see `Throttled`), `Indeterminate` (a mutation that may have applied and was not resent) or `NotSent` (see below).
- `ShopifyGraphQlClientOptions.ResendGuard` (`IShopifyResendGuard`) is asked before every resend the retry policy decided on, with the reason (`RateLimited`, `Throttled`, `UnknownOutcome`). Return false to refuse: a refused resend of a mutation after `UnknownOutcome` ends `Indeterminate`, any other ends `Failed`. The guard can only restrict, so a mutation without an `@idempotent` key is still never resent. Use it to never resend a capture or void even when it carries a key.
- `ShopifyGraphQlClientOptions.LogSink` (`IShopifyGraphQlLogSink`): when set, the client writes none of its own `LogMessage` rows (retry Warning, give-up Error, indeterminate Critical, network and parse rows) and hands each one to the sink as a `ShopifyGraphQlLogEvent` (kind, level, operation, status, message, body snippet, exception), so the consumer keeps one central, gated log line. Unset keeps today's logging.
- `ShopifyGraphQlRequest.Priority` (`ShopifyBucketPriority`): `Interactive` (a person waits) is paced as if the outstanding `Background` reservations were not there; `Background` is the default and today's behavior. `ShopifyGraphQlRequest.MaxPreSendWait` is a wait budget: when the bucket needs longer, nothing is reserved or sent and the call ends `NotSent` with `RetryNotBefore` (a `ShopifyGraphQlException` with `Outcome = NotSent` from `SendAsync`), so the caller requeues itself instead of sleeping. The same is available directly on the bucket as `Reserve(cost, now, priority, maxWait)`, `TryReserve(...)` and `Release(cost, priority)`.

## Bulk operations (`AnointedAutomation.Shopify.Bulk`)

```csharp
ShopifyBulkOperationRunner bulk = new ShopifyBulkOperationRunner(client, plainHttpClient);
ShopifyBulkOperation op = await bulk.RunQueryAsync("{ products { edges { node { id title } } } }", ct);
await foreach (JsonElement line in bulk.ReadResultsAsync(op, ct)) { }        // streamed, never loaded whole

ShopifyBulkOperation m = await bulk.RunMutationAsync(mutationText, jsonlStream, "updates.jsonl", ct);
```

- `ShopifyStagedUploads` is the one `stagedUploadsCreate` builder; the JSONL is uploaded once and its `key` becomes `stagedUploadPath`.
- The start mutations are unkeyed, so an unknown outcome throws `Indeterminate` and is never resent. Only a definite "already in progress" refusal is retried, after a backoff wait.
- Polling reads `node(id:)` of YOUR operation with backoff (2 s doubling to 30 s, 25 h budget). The terminal state is returned: check `IsCompleted`; FAILED, CANCELED and EXPIRED carry `ErrorCode`, and `ResultUrl` falls back to `partialDataUrl`.

## Webhooks (`AnointedAutomation.Shopify.Webhooks`)

- `ShopifyWebhookHmac.Verify(rawBodyBytes, request.Headers["X-Shopify-Hmac-Sha256"], secret)`: base64 HMAC-SHA256 of the RAW body, constant-time compare. A missing or malformed header is `false`; a missing secret throws.
- `ShopifyWebhookRegistrar.SyncAsync(wanted, managedUriPrefix, ct)`: lists every subscription, keeps matches, creates missing ones and deletes stale ones ONLY under your prefix. `Diff` is the pure plan. Uses `WebhookSubscription.uri` (2025-04 and newer).

## Typed operations and models (`AnointedAutomation.Shopify.Operations`, `.GraphQL.Models`)

```csharp
await client.ExecuteAsync(ShopifyCatalogOperations.TagsAdd(productGid, new[] { "sale" }), ct);
ShopifyProduct p = await client.ExecuteAsync(ShopifyCatalogOperations.ProductById(productGid), ct); // null when not found
await foreach (ShopifyOrder o in ShopifyCatalogOperations.EnumerateOrdersAsync(client, "status:open", 250, ct)) { }
```

- Builders: `TagsAdd`, `TagsRemove`, `MetafieldsSet`, `ProductUpdate`, `ProductSet`, `ProductVariantsBulkUpdate`, `CustomerUpdate`, `InventoryActivate`, `InventorySetQuantities`, `ProductById`, `OrderById`, `CustomerById`, plus paged product/order/customer enumeration. Each pins its query text (tests assert it byte for byte).
- `ShopifyPublishingOperations` (2.1.0): `Publish` / `Unpublish` (Publication gids only, validated), `ProductPublications`, `CollectionPublications`, `SellingPlanGroupCreate` / `SellingPlanGroupUpdate` / `SellingPlanGroupDelete`, `OrderFulfillmentOrders`. Run them with `client.ExecuteAsync` like the catalog builders. `ShopifyStagedUploads` stays the one `stagedUploadsCreate` builder.
- Money paths (`orderCancel`, `refundCreate`, `orderCapture`, `orderEdit*`, `draftOrderCreate`) are deliberately not included.
- Schema target 2026-10. On older versions: `productUpdate(product:)` needs 2024-10+; `@idempotent` is accepted from 2026-01 and required for the inventory mutations from 2026-04; `changeFromQuantity` replaces `ignoreCompareQuantity` from 2026-04.
- Models (`ShopifyProduct`, `ShopifyProductVariant`, `ShopifyMetafield`, `ShopifyCustomer`, `ShopifyOrder`, `ShopifyUserError`, `ShopifyConnection<T>` with `ShopifyPageInfo`, `ShopifyMoneyV2`/`ShopifyMoneyBag`; cost stays `ShopifyQueryCost`) read with `ShopifyGraphQlJson.Options`. Money is `decimal`; `NumericId` uses `ShopifyGid`.
- Hand-written, not schema-generated (decision): a generated Admin schema is thousands of types and changes every quarter, while consumers only need the fields these operations select. Small hand-written models stay stable, reviewable and dependency-free. Revisit if the operation set grows past what is reasonable to keep by hand.

## Nullable reference types (3.0.0)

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

## License

MIT. The models are derived from [ShopifySharp](https://github.com/nozzlegear/ShopifySharp) (Copyright (c) 2015 Joshua Harms, MIT). See `THIRD-PARTY-NOTICES.md`.
