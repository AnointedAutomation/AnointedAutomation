# AnointedAutomation.Firecrawl

Jesus is King ✝️

A typed Firecrawl v2 client for deterministic product extraction and team credit usage. It has no third-party dependencies beyond .NET, no automatic retries and no fallback defaults for missing data.

## Install

```bash
dotnet add package AnointedAutomation.Firecrawl
```

## Usage

```csharp
using AnointedAutomation.Firecrawl;

using HttpClient http = new HttpClient();
FirecrawlClient client = new FirecrawlClient(http, Environment.GetEnvironmentVariable("FIRECRAWL_API_KEY")!);
FirecrawlCreditUsage usage = await client.GetCreditUsageAsync();
FirecrawlProductResult product = await client.ScrapeProductAsync("https://example.org/product/1");
IReadOnlyList<FirecrawlSearchResult> results = await client.SearchAsync("Example Bakery Portland", 5, true, CancellationToken.None);
foreach (FirecrawlSearchResult result in results)
{
    Console.WriteLine($"{result.Url} {result.Title}: {result.Markdown}");
}
```

`SearchAsync` posts to `https://api.firecrawl.dev/v2/search` with `query` (1 to 500 characters) and `limit` (1 to 20); with `scrapeMarkdown` true it adds `scrapeOptions.formats: [{ "type": "markdown" }]`, which also costs scrape credits. Results come from `data.web[]` in order; a result without `url` is skipped.

`FirecrawlClient` uses `https://api.firecrawl.dev/v2/team/credit-usage` (GET), `https://api.firecrawl.dev/v2/scrape` (POST with `formats: ["product"]`) and `https://api.firecrawl.dev/v2/search` (POST). It sends the API key as a Bearer token on each request. The caller owns the `HttpClient` and decides when to retry.

## Timeouts and failures

Each request has a 60-second timeout by default, covering the response body. Pass a different `TimeSpan` as the third constructor argument to change it. Caller cancellation propagates as `OperationCanceledException`; a timeout is reported as `FirecrawlException` with `kind == FirecrawlFailure.Transient` and the cancellation exception as `InnerException`.

`FirecrawlException.kind` classifies the failure: `PaymentRequired` (402), `RateLimited` (429), `Transient` (5xx, network or timeout) and `Permanent` (other non-success statuses, invalid JSON, `success` not true, or missing required response data). `retryAfter` carries the server's `Retry-After` delta or date, when present. The exception message never includes the API key or response body.

Missing `metadata.creditsUsed`, missing `product`, missing `product.variants` and missing `product.title` throw `FirecrawlException` instead of returning defaults. `FirecrawlAvailability.inStock` is nullable because unknown stock is not the same as sold out.

## License

MIT. Copyright © Anointed Automation Corporation. Stewarded by Alexander Fields.
