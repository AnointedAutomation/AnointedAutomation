# AnointedAutomation.Logging

Jesus is King ✝️

A small log message model for .NET. `LogMessage` captures the message, severity, timestamp, program name and calling method, and raises a static event every time one is created so you can route logs wherever you like.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.Logging.svg)](https://www.nuget.org/packages/AnointedAutomation.Logging) [![Downloads](https://img.shields.io/nuget/dt/AnointedAutomation.Logging.svg)](https://www.nuget.org/packages/AnointedAutomation.Logging)

## Installation

```bash
dotnet add package AnointedAutomation.Logging
```

- Target framework: `net10.0`
- Dependencies: Microsoft.Extensions.Logging.Abstractions (only for the `LogMessageLogger` ILogger adapter)

## Quick start

```csharp
using System;
using AnointedAutomation.Logging;

// Name your program once at startup; every LogMessage copies it into MessageSource.
LogMessage.MessageSourceSetter = "MyApplication";

// Subscribe once; the event fires from every LogMessage constructor.
LogMessage.LogAdded += (sender, e) =>
{
    Console.WriteLine($"{e.Log.timeStamp:O} [{e.Log.messageType}] {e.Log.LocalOperationName}: {e.Log.Message}");
};

LogMessage.Info("Application started.");
LogMessage.Warning(42, "Cache miss rate is high.");
LogMessage.Error("Could not reach the payment provider.");

try { /* ... */ }
catch (Exception ex)
{
    LogMessage.Error("Order 1001 capture failed", ex); // keeps the type, inner exceptions and stack
}
```

Note the namespace: the types live in `AnointedAutomation.Logging`. Before the namespace rename they lived in `AnointedAutomation.Optimization.Logging` (see "Namespace rename" below).

## API overview

All types are in the `AnointedAutomation.Logging` namespace.

### `LogMessage`

| Member | Description |
|---|---|
| `LogMessage()` | Empty instance for object initializers. **Raises no event and stamps nothing: a message built this way never reaches a `LogAdded` subscriber (your log store or alerts).** |
| `LogMessage(MessageType messageType, string message)` | Sets `timeStamp` (`DateTime.UtcNow`), `MessageSource`, `LocalOperationName` (stack walk) and raises `LogAdded`. |
| `LogMessage(long id, MessageType messageType, string message)` | Same as above, with an id. |
| `static string MessageSourceSetter` | Program name copied into every new message's `MessageSource`. |
| `static event LogAddedEventHandler LogAdded` | Raised whenever a message is constructed with a type and text. Each subscriber runs in isolation: one that throws is logged at Warning with the full exception and never breaks the caller. |
| `long id` | Optional identifier. |
| `string LocalOperationName` | Factories: the exact call site as `File.Member:line` (compiler caller info, no stack walk). Typed constructors: the calling method from the stack (`Namespace.Class.Method`). |
| `string Message` | The log text. |
| `string MessageSource` | Program name (from `MessageSourceSetter`). |
| `MessageType messageType` | Severity. |
| `DateTime timeStamp` | UTC creation time. |
| `string ExceptionType` | Full type name of the exception passed to an exception overload. |
| `string CallerMemberName` / `CallerFilePath` / `int callerLineNumber` | Call site recorded by the factories. |
| `string Category` / `StoreSlug` / `Properties` | Optional context for bridges and multi-tenant apps (category, tenant, JSON properties). |

Static factory methods, each with a `(string message)` and a `(long id, string message)` overload. `Critical`, `Error` and `Warning` also take `(string message, Exception exception)`, which appends the full exception (type, inner exceptions, stack with file:line) to the message:

| Factory | Produces |
|---|---|
| `LogMessage.Celebrate` | `MessageType.Celebrate` |
| `LogMessage.Critical` | `MessageType.Critical` |
| `LogMessage.Error` | `MessageType.Error` |
| `LogMessage.Info` / `LogMessage.Informational` | `MessageType.Informational` |
| `LogMessage.General` | `MessageType.Message` (named `General` because a property and a method cannot both be called `Message`) |
| `LogMessage.Success` | `MessageType.Success` |
| `LogMessage.Warning` | `MessageType.Warning` |

### `LogMessageEventArgs`

`EventArgs` passed to `LogAdded`; the message is exposed as the `Log` property. The delegate is `LogMessage.LogAddedEventHandler(object sender, LogMessageEventArgs e)`.

### `MessageType`

`enum MessageType : int`

| Value | Number | Meaning |
|---|---|---|
| `Error` | 0 | An error that should be investigated |
| `Warning` | 1 | A potential issue |
| `Success` | 2 | A successful operation |
| `Informational` | 3 | General information |
| `Message` | 4 | A general message with no severity |
| `Critical` | 5 | A severe error needing immediate attention |
| `Celebrate` | 6 | A milestone or achievement |

## Notes

- `LogAdded` is a static event. Every `LogMessage` created anywhere in the process reaches every subscriber, so subscribe once and unsubscribe when your listener goes away.
- The factories record the caller with `[CallerMemberName]`/`[CallerFilePath]`/`[CallerLineNumber]` at no runtime cost; only the typed constructors capture a `StackTrace`.
- Since 1.0.7 the package ships an embedded portable PDB, so stack traces through it show file and line.

## Related packages

Other AnointedAutomation packages build on this one and expose their own log buffers of `LogMessage`:

- [AnointedAutomation.APIMiddlewares](https://www.nuget.org/packages/AnointedAutomation.APIMiddlewares)
- [AnointedAutomation.Repository.Mongo](https://www.nuget.org/packages/AnointedAutomation.Repository.Mongo)
- [AnointedAutomation.Repository.MySql](https://www.nuget.org/packages/AnointedAutomation.Repository.MySql)

## Namespace rename (breaking)

The namespace is now `AnointedAutomation.Logging`, matching the package id. Replace every
`using AnointedAutomation.Optimization.Logging;` with `using AnointedAutomation.Logging;` (and any fully qualified
names). Nothing else changes: type names, members and the wire format are the same. Analyzer settings that list
logger methods (`aa0005.logger_methods`) must use the new namespace too.

## Shipping logs to the Anointed API

`ApiLogShipper` sends every `LogMessage` to the Anointed log ingest (`POST {BaseUrl}/api/client/logs`, header
`x-client-api-key`, a key with the `logs:write` scope). Use it instead of writing a sender in your app.

```csharp
using AnointedAutomation.Logging;

ApiLogShipperOptions options = new ApiLogShipperOptions(baseUrl, clientApiKey) // both required, no defaults
{
    Redact = SecretRedactor.Redact, // optional: applied to every message right before it is sent
};
ApiLogShipper shipper = new ApiLogShipper(options, httpClient); // or new ApiLogShipper(options) to own a client
shipper.Start(appStopping);

using (LogMessage.OperationScope("nightly-sync"))
{
    LogMessage.Info("Sync started."); // sent with operation "nightly-sync"
}

await shipper.StopAsync(TimeSpan.FromSeconds(5)); // final flush within the budget
shipper.Dispose();
```

- Logging never waits: the `LogAdded` handler only appends to a bounded queue (`capacity`, default 10000; the oldest
  entry is dropped and the count is shipped as one Warning once the API answers again).
- Repeats are suppressed by the shared `LogStoreThrottle`; its summaries are shipped as Warnings.
- A batch of up to `batchSize` (max 500) is posted every `flushInterval` (5 s), or at once when a full batch waits;
  each POST has `postTimeout` (10 s). Debug and Trace are not shipped; messages are clipped to 10000 characters.
- The operation is the `LogMessage.OperationScope` name, else the message's `LocalOperationName`. Structured properties
  are appended to the message as JSON.
- 400, 413 and other client errors drop that batch and write it once to standard error. 401 and 403 are reported once
  at Critical on standard error while the shipper keeps retrying every `backoffMax`. 408, 429, 5xx, network errors and
  timeouts keep the batch and retry after `backoffBase` doubling to `backoffMax` (10 to 60 s). This is the only retry
  layer, so do not add a retry handler to the HttpClient.
- The shipper reports its own faults to standard error, never back into `LogMessage`, and nothing logged on its send
  flow (for example by an HttpClient handler) is queued, so it can never feed itself.

## Logging (2.1.0)

The package now targets `net10.0` and `net472`, so the classic ASP.NET package `AnointedAutomation.SSO.Owin` can log through `LogMessage`. A subscriber that throws, and a property whose `ToString` throws, are logged at Warning through `LogMessage` with the full exception. A failure that happens while another one is being logged on the same thread is the only case written to `Console.Error`, as the last resort, because logging it again through `LogMessage` could recurse.

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).

## Support This Project

This library is free and open source. The best way to support the work is to shop with us:

- **Christian items:** [https://store.anointed.company](https://store.anointed.company)
- **Pets:** [https://www.animaldander.com](https://www.animaldander.com)
- **Everything else:** [https://www.mart.club](https://www.mart.club)

Found a bug or have a request? Open an issue at [https://github.com/AnointedAutomation/AnointedAutomation/issues](https://github.com/AnointedAutomation/AnointedAutomation/issues).

## Structured logging (1.1.0)

```csharp
// Up to four properties inline; they land in StructuredProperties and, as JSON, in Properties.
LogMessage.Warning($"Refund failed for order {orderId}", ex, ("orderId", orderId), ("store", storeSlug));
LogMessage.Debug($"cache miss {key}");          // MessageType.Debug = 7, Trace = 8 (appended, never renumbered)

// Scopes flow through awaits and tasks (AsyncLocal); inner scopes and call-site values win on a repeated key.
using IDisposable scope = LogMessage.Scope(("orderId", orderId));

// Category is the caller file name ("OrderService") by default; For<T>() stamps the type's full name instead.
private static readonly LogSource Log = LogMessage.For<OrderService>();
Log.Error("capture failed", ex, ("orderId", orderId));
```

| Type | Purpose |
|---|---|
| `LogStoreCapture` | Test helper: `using LogStoreCapture capture = LogStoreCapture.Start();` records the messages of the current async flow only, so parallel xUnit/NUnit tests never see each other's logs. `Entries`, `OfLevel`, `Contains`. |
| `LogStoreThrottle` | Shared store throttle: 5 identical rows, 50 per template (200 for Errors) per 10-minute window, Critical never throttled; `TakeSummaries(force)` returns one summary per key that suppressed rows. |
| `LogMessageLogger` / `LogMessageLoggerProvider` | `ILogger` adapter for third-party APIs that require one; writes through `LogMessage` with state pairs as properties. |

Startup ordering (opt-in): call `LogMessage.BufferUntilFirstSubscriber()` first thing in `Main`; messages raised before the
first `LogAdded` subscriber attaches are then buffered (up to `LogMessage.PreSubscriptionBufferCapacity`, 1000; oldest
dropped) and delivered to that subscriber, followed by one Warning with the dropped count if any were dropped. Off by
default, so libraries and test runs never hold or replay stale messages. `LogAdded` handlers run synchronously on the logging thread: keep them fast and
queue any I/O.

## PascalCase members (3.0.0, breaking)

`LogMessage` follows the Anointed hybrid casing rule: reference-type members are PascalCase, value-type members stay camelCase.

| Before | Now |
|---|---|
| `localOperationName`, `message`, `messageSource`, `exceptionType`, `callerMemberName`, `callerFilePath`, `category`, `storeSlug`, `properties`, `structuredProperties` | `LocalOperationName`, `Message`, `MessageSource`, `ExceptionType`, `CallerMemberName`, `CallerFilePath`, `Category`, `StoreSlug`, `Properties`, `StructuredProperties` |
| `LogMessageEventArgs.log` | `LogMessageEventArgs.Log` |
| `LogMessage.Message(...)` factory (every overload) | `LogMessage.General(...)`, because a type cannot have a property and a method both named `Message` |
| `id`, `messageType`, `timeStamp`, `callerLineNumber` | unchanged |

The serialized names change with the members, and nothing pins the old ones. Under the Anointed hybrid casing (plain System.Text.Json, Newtonsoft.Json with the default resolver, `JsonCasingConvention`, MongoDB with `HybridElementNameConvention`) the reference members are written `Message`, `MessageSource`, `LocalOperationName`, `ExceptionType`, `CallerMemberName`, `CallerFilePath`, `Category`, `StoreSlug` and `Properties`, and the value members stay `id`, `messageType`, `timeStamp` and `callerLineNumber`. A camelCase naming policy or resolver writes all of them camelCase (`message` and so on). Consumers that read raw logs must switch to the new field names, and documents stored under the old lowercase names no longer match. `StructuredProperties` is still ignored by System.Text.Json and still written by Newtonsoft.Json and the MongoDB driver.

## Nullable reference types (2.0.0)

The package is compiled with nullable reference types enabled. API nullability changes, which can surface new warnings in consumers that have nullable enabled:

- `LogMessage` properties `localOperationName`, `message`, `messageSource`, `exceptionType`, `callerMemberName`, `callerFilePath`, `category`, `storeSlug` and `properties` are now `string?`, and `structuredProperties` is `IReadOnlyDictionary<string, object?>?`. A message from the default constructor or an object initializer stamps nothing, and the exception, caller and category fields are null when not supplied.
- Every factory and `LogSource` method takes `string? message` (a null message is logged as null, as before) and `Exception? exception` (null logs the message alone).
- Structured property tuples are `(string Key, object? Value)`: a null value is written as JSON null. `LogMessage.Scope(params (string Key, object? Value)[])` follows.
- `LogMessageLogger.Log` matches `ILogger`: `Exception? exception` and `Func<TState, Exception?, string> formatter`.
- `LogStoreThrottle.TryPass(string category, MessageType level, string? template, string rendered)`: `template` is nullable; a null `category` now throws `ArgumentNullException` (previously it was accepted).
- `LogMessageEventArgs(LogMessage logMessage)` now throws `ArgumentNullException` for null (previously it stored null).
- `LogMessage.For<T>()` throws `InvalidOperationException` when the type has no full name (previously it passed null on).
