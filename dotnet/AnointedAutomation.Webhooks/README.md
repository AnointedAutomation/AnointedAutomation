# AnointedAutomation.Webhooks

Jesus is King ✝️

Provider-independent webhook delivery decisions for .NET with no I/O: validate the envelope and check the caller's
authenticity on the original bytes, tell a new delivery from a replay or an expired one against receipt state you
supply, and get a bounded retry delay or a give-up decision. The package makes no decision your code does not hand it:
it reads no clock, holds no state, touches no network, and never writes to a store.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.Webhooks.svg)](https://www.nuget.org/packages/AnointedAutomation.Webhooks) [![Downloads](https://img.shields.io/nuget/dt/AnointedAutomation.Webhooks.svg)](https://www.nuget.org/packages/AnointedAutomation.Webhooks)

## Installation

```bash
dotnet add package AnointedAutomation.Webhooks
```

- Target framework: `net10.0`
- Dependencies: `AnointedAutomation.Algorithms` (the `capped-exponential-backoff` wait), `AnointedAutomation.Logging` (a throwing validator is logged as a Warning)

Namespace: `AnointedAutomation.Webhooks`.

## Quick start

Add the namespaces you use:

```csharp
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using AnointedAutomation.Webhooks;
```

Your provider's check is the one piece the package cannot write for you. It receives the original bytes, so it checks
what the provider sent and not a re-serialization of it:

```csharp
// Keep in step with ReadmeExampleTests.ContentDigestValidator in AnointedAutomation.Webhooks.Tests.
sealed class ContentDigestValidator : IPayloadValidator
{
    public bool IsAuthentic(ReadOnlyMemory<byte> payload, IReadOnlyDictionary<string, string> headers)
    {
        string? provided;
        if (!headers.TryGetValue("x-content-sha256", out provided))
        {
            return false;
        }

        return string.Equals(provided, DigestOf(payload), StringComparison.Ordinal);
    }

    private static string DigestOf(ReadOnlyMemory<byte> payload)
    {
        byte[] hash = SHA256.HashData(payload.Span);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
```

A real provider signs with a shared secret (an HMAC over the bytes); that check belongs in the same method, and the
digest above keeps the example free of a key.

Then hand over one delivery and ask the three questions:

```csharp
byte[] body = Encoding.UTF8.GetBytes("{\"orderId\":\"A-1001\"}");
Dictionary<string, string> headers = new Dictionary<string, string>(StringComparer.Ordinal)
{
    { "x-content-sha256", Convert.ToHexString(SHA256.HashData(body)).ToLowerInvariant() },
};

WebhookDelivery delivery = new WebhookDelivery(
    "acme",
    "evt_8f2c1a",
    new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero),
    new DateTimeOffset(2026, 12, 16, 9, 29, 58, TimeSpan.Zero),
    body,
    headers);

// 1. May this delivery be processed at all?
IntakeResult intake = WebhookIntake.Validate(delivery, new ContentDigestValidator());
Console.WriteLine(intake.Outcome); // Accepted

// 2. Have I seen it before? Your store lookup returns null for an id it has never recorded.
ReceiptState? prior = null;
DeliveryFreshness freshness = DuplicateClassifier.Classify(delivery, prior, TimeSpan.FromMinutes(5));
Console.WriteLine(freshness); // New

// 3. What happens after a failed try?
RetryPolicy policy = new RetryPolicy(5, TimeSpan.FromSeconds(1), TimeSpan.FromMinutes(1));
RetryDecision decision = RetryPlanner.Plan(policy, 2, FailureKind.Transient);
Console.WriteLine(decision.Action + " in " + decision.Delay); // RetryAfter in 00:00:02
```

**Claim before you process.** This package holds no state, so it cannot stop a second copy of the same delivery from
running. Before processing an `Accepted` delivery, claim `(source, delivery id)` in your own store atomically, for
example with a unique index insert, and process only when the insert wins; the loser of the race reads the receipt and
classifies the delivery as `Duplicate`.

## API overview

| Type | Kind | Purpose |
|---|---|---|
| `WebhookDelivery` | sealed class | The envelope: `Source`, `DeliveryId`, `ReceivedAt`, `SentAt`, `Payload`, `Headers`. |
| `IPayloadValidator` | interface | `IsAuthentic(payload, headers)`; the caller's signature check on the original bytes. |
| `WebhookIntake` | static class | `Validate(delivery, validator)` returns an `IntakeResult`. |
| `IntakeResult` | sealed class | `Outcome` and `Problems`; immutable. |
| `IntakeOutcome` | enum | `Accepted`, `Rejected`. |
| `ReceiptState` | sealed class | What the caller already recorded: `Source`, `DeliveryId`, `FirstSeenAt`. |
| `DuplicateClassifier` | static class | `Classify(delivery, prior, maxAge)` returns a `DeliveryFreshness`. |
| `DeliveryFreshness` | enum | `New`, `Duplicate`, `Expired`. |
| `RetryPolicy` | sealed class | `MaxAttempts`, `BaseDelay`, `MaxDelay`. |
| `RetryPlanner` | static class | `Plan(policy, failedAttempt, kind)` returns a `RetryDecision`. |
| `RetryDecision` | sealed class | `Action`, `Delay`, `Reason`; immutable. |
| `RetryAction` | enum | `RetryAfter`, `GiveUp`. |
| `FailureKind` | enum | `Transient`, `Permanent`. |

The identity of a delivery is the ordinal pair (source, delivery id): the same id from two sources is two deliveries.

## Failure behavior

A programming error throws at once and names the parameter. A problem in the delivery itself is returned, never
thrown, so one bad field never hides the rest.

| Exception | When |
|---|---|
| `ArgumentNullException` | A null argument reaches `WebhookDelivery`, `ReceiptState`, `WebhookIntake.Validate`, `DuplicateClassifier.Classify`, `RetryPlanner.Plan` or an `IntakeResult` with a null problem list. |
| `ArgumentException` | A blank `ReceiptState` source or id; a prior receipt for a different identity; `RetryPolicy` with `maxDelay` below `baseDelay`; an inconsistent `IntakeResult` or `RetryDecision`. |
| `ArgumentOutOfRangeException` | A `RetryPolicy` with `maxAttempts` below 1 or a `baseDelay` of zero; a `maxAge` of zero or less; a `failedAttempt` below 1; a negative delay. |

`WebhookIntake.Validate` returns `Rejected` with these problems:

| Problem | Meaning |
|---|---|
| `blank-source` | The source is missing or blank. |
| `blank-delivery-id` | The delivery id is missing or blank. |
| `empty-payload` | The payload has no bytes. |
| `not-authentic` | The validator answered false. |
| `validator-error` | The validator threw. It is logged at Warning with the source and the delivery id only, never the payload or the headers. |

The envelope is checked before the validator is called, so a validator is never handed a delivery it cannot accept.
`DuplicateClassifier.Classify` checks `Expired` first, then a supplied receipt, then `New`. `RetryPlanner.Plan` gives
up immediately with reason `permanent`, gives up with reason `exhausted` once the attempt reaches `maxAttempts`, and
otherwise waits `min(maxDelay, baseDelay * 2^(attempt-1))` ticks with reason `transient`.

## Release notes

### 1.0.0

- `WebhookDelivery`, `IPayloadValidator` and `WebhookIntake.Validate`: envelope validation and the caller's
  authenticity check on the original bytes.
- `ReceiptState` and `DuplicateClassifier.Classify`: new, duplicate and expired classification against receipt state
  the caller supplies.
- `RetryPolicy`, `RetryPlanner.Plan` and `RetryDecision`: a bounded delay or a give-up for transient and permanent
  failures, on the `capped-exponential-backoff` algorithm in AnointedAutomation.Algorithms.
- No I/O, no clock, no state: the caller owns wiring, storage and deduplication.

## License

MIT. See [LICENSE](https://github.com/AnointedAutomation/AnointedAutomation/blob/master/LICENSE).
Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.

## Support This Project

This library is free and open source. The best way to support the work is to shop with us:

- **Christian items:** [https://store.anointed.company](https://store.anointed.company)
- **Pets:** [https://www.animaldander.com](https://www.animaldander.com)
- **Everything else:** [https://www.mart.club](https://www.mart.club)

Found a bug or have a request? Open an issue: [https://github.com/AnointedAutomation/AnointedAutomation/issues](https://github.com/AnointedAutomation/AnointedAutomation/issues)
