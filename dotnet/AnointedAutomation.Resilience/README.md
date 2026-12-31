# AnointedAutomation.Resilience

Jesus is King ✝️

Resilience policies for .NET on an injected `TimeProvider`: bounded retries with capped exponential backoff and injectable jitter for caller-classified transient failures, and a timeout that stays distinct from caller cancellation. All waits and deadlines use the injected clock, so tests run deterministically without sleeps.

- Target framework: `net10.0`
- Dependencies: `AnointedAutomation.Logging`

## Installation

```bash
dotnet add package AnointedAutomation.Resilience
```

## Public contract

- `IResiliencePolicy.ExecuteAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken)` runs an operation under one rule and returns its result.
- `IJitter.Apply(TimeSpan delay)` turns a computed delay into the wait to use. The result must be in `[0, delay]`.
- `NoJitter` returns the computed delay unchanged.
- `FullJitter(Random random)` returns a uniform random wait in `[0, delay]`.
- `RetryPolicy(int maxAttempts, TimeSpan baseDelay, TimeSpan maxDelay, Func<Exception, bool> isTransient, IJitter jitter, TimeProvider timeProvider)` retries an operation. `maxAttempts` counts every attempt including the first and must be at least 1. `baseDelay` must be greater than zero, and `maxDelay` must not be below `baseDelay`.
- `RetryPolicy.ComputeDelay(int retryNumber, TimeSpan baseDelay, TimeSpan maxDelay)` computes `min(maxDelay, baseDelay * 2^(retryNumber - 1))` without overflow.
- `TimeoutPolicy(TimeSpan timeout, TimeProvider timeProvider)` bounds how long the caller waits for one operation. `timeout` must be greater than zero.
- `ResilienceTimeoutException` carries `Timeout` (the configured `TimeSpan`) and is thrown when a `TimeoutPolicy` deadline is reached.

## Retry behavior

- Only the caller's `isTransient` function classifies a failure. The policy never guesses what is transient.
- The delay before retry `n` (starting at 1) is `min(maxDelay, baseDelay * 2^(n - 1))`, then `jitter.Apply(delay)`.
- `OperationCanceledException` from the caller's token is never retried.
- After the last allowed attempt, the last exception is rethrown unchanged with `throw;`.
- A jitter result outside `[0, delay]` throws `InvalidOperationException`.
- Every caught transient failure logs `LogMessage.Warning("Retry attempt failed", exception, ("attempt", n), ("maxAttempts", max))` through `AnointedAutomation.Logging`.
- A null `operation` throws `ArgumentNullException`.

## Timeout behavior

The operation receives a token linked to the caller's token and to a `CancellationTokenSource(timeout, timeProvider)`. The policy waits with `WaitAsync`, so it returns at the deadline even when the operation ignores that token.

- Deadline reached: throws `ResilienceTimeoutException`, with `Timeout` set to the configured timeout, and logs `LogMessage.Warning("Operation timed out", exception, ("timeoutMs", ms))`.
- Caller cancellation: surfaces as `OperationCanceledException`, not `ResilienceTimeoutException`.
- A null `operation` throws `ArgumentNullException`.

### Limit for uncooperative operations

A timeout stops the caller's wait; it cannot stop work that ignores its cancellation token. The abandoned task keeps running in the background until it finishes or fails, and its result or exception is not observed by this policy. Cooperate by passing the token to I/O and `Task.Delay`, so the operation stops at the deadline too.

## Composition order

When policies are composed, order them from outside to inside: **Retry, CircuitBreaker, Timeout**. Retry decides whether to try again, the circuit breaker stops calls while a dependency is failing, and the timeout bounds each individual attempt. A timeout inside retry does not cancel the caller's whole budget; the caller's own token does that.

## Quick start

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Resilience;

public static class Example
{
    public static async Task<string> FetchAsync(CancellationToken cancellationToken)
    {
        RetryPolicy retry = new RetryPolicy(
            3,
            TimeSpan.FromMilliseconds(200),
            TimeSpan.FromSeconds(2),
            exception => string.Equals(exception.GetType().Name, "HttpRequestException", StringComparison.Ordinal),
            new FullJitter(new Random(42)),
            TimeProvider.System);

        TimeoutPolicy timeout = new TimeoutPolicy(TimeSpan.FromSeconds(5), TimeProvider.System);

        return await retry.ExecuteAsync(
            token => timeout.ExecuteAsync(
                innerToken => FetchCoreAsync(innerToken),
                token),
            cancellationToken);
    }

    private static async Task<string> FetchCoreAsync(CancellationToken cancellationToken)
    {
        await Task.Delay(TimeSpan.FromMilliseconds(10), cancellationToken).ConfigureAwait(false);
        return "ok";
    }
}
```

## Failure behavior

| Type | When |
|---|---|
| `ArgumentNullException` | A required collaborator or operation is null: `isTransient`, `jitter`, `timeProvider`, `random`, `operation`, or the inner exception of `ResilienceTimeoutException`. |
| `ArgumentOutOfRangeException` | `maxAttempts` below 1, `baseDelay` or `retryNumber` below 1, `timeout` zero or less, a negative jitter delay, or a non-positive timeout in `ResilienceTimeoutException`. |
| `ArgumentException` | `maxDelay` is below `baseDelay`, or a `ResilienceTimeoutException` message is null or blank. |
| `InvalidOperationException` | The jitter returned a wait outside `[0, delay]`. |
| `ResilienceTimeoutException` | The `TimeoutPolicy` deadline was reached before the operation finished. |
| `OperationCanceledException` | The caller's cancellation token was canceled. `RetryPolicy` and `TimeoutPolicy` do not wrap it as a timeout. |
| The operation's exception | A non-transient failure is rethrown at once; the last transient failure is rethrown unchanged after the final allowed attempt. |
