# AnointedAutomation.OpenData

Jesus is King ✝️

Generic client for public open-data portals. Today it holds a Socrata (SODA) client in `AnointedAutomation.OpenData.Socrata`.

## Socrata usage

```csharp
using AnointedAutomation.OpenData.Socrata;

SocrataClient client = new SocrataClient(http, appToken, TimeSpan.FromSeconds(30));
SocrataQuery query = new SocrataQuery(new Uri("https://data.example.gov"), "abcd-1234", "updated_at", null, null, null, 1000);
SocrataPage page = await client.GetPageAsync(query, cancellationToken);
// Save page.LastWatermarkValue and page.LastRowId, then pass them as WatermarkValue and WatermarkRowId for the next page.
```

`GetWhereAsync(domainBase, datasetId, whereClause, limit, ct)` does one filtered read (for example to re-check one record).

## Keyset rule

Pages are ordered by `(watermark field, :id)` and resume with
`(f > 'v') OR (f = 'v' AND :id > 'r')`. A plain `f > 'v'` drops rows that share the boundary value; `:id` is Socrata's
unique row id, so the order is total and no row is skipped or repeated. Values are SoQL string literals with `'` doubled.

## App token

The app token is optional. `new SocrataClient(http, appToken, timeout)` sends it as `X-App-Token` (a blank token throws);
`new SocrataClient(http, timeout)` sends no token. Tokenless requests share a lower IP-based limit, which is fine for a
few small requests a day. Use a token for regular paging, large datasets or many requests:
https://dev.socrata.com/docs/app-tokens.html

## Failures

- HTTP 429 throws `SocrataRateLimitedException` with `RetryAfterSeconds` (null when the header is absent).
- Any other non-success status, or a body that is not a JSON array, throws `SocrataException` with `StatusCode` and the
  first 500 characters of the body.
- The request timeout throws `TimeoutException`; caller cancellation throws `OperationCanceledException`.
- The library never retries and never logs; the caller logs and schedules.
