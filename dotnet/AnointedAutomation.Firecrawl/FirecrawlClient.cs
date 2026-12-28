// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Firecrawl
{
    /// <summary>Firecrawl v2 client. The caller controls quotas and retry decisions.</summary>
    public sealed class FirecrawlClient
    {
        /// <summary>Firecrawl team credit usage endpoint.</summary>
        public const string CreditUsageEndpoint = "https://api.firecrawl.dev/v2/team/credit-usage";

        private const int MaxSearchLimit = 20;

        private const int MaxSearchQueryLength = 500;

        /// <summary>Firecrawl scrape endpoint.</summary>
        public const string ScrapeEndpoint = "https://api.firecrawl.dev/v2/scrape";

        /// <summary>Firecrawl web search endpoint.</summary>
        public const string SearchEndpoint = "https://api.firecrawl.dev/v2/search";

        /// <summary>The default timeout for one request, including the response body.</summary>
        public static readonly TimeSpan DefaultRequestTimeout = TimeSpan.FromSeconds(60);

        private readonly TimeSpan _timeout;
        private readonly HttpClient _http;
        private readonly string _key;

        /// <summary>Uses a caller-owned HTTP client.</summary>
        /// <param name="http">The HTTP client that sends each request.</param>
        /// <param name="apiKey">The server-side Firecrawl API key.</param>
        /// <param name="requestTimeout">The timeout for one request, or null for <see cref="DefaultRequestTimeout"/>.</param>
        /// <exception cref="ArgumentNullException"><paramref name="http"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="apiKey"/> is blank.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="requestTimeout"/> is zero or negative.</exception>
        public FirecrawlClient(HttpClient http, string apiKey, TimeSpan? requestTimeout = null)
        {
            ArgumentNullException.ThrowIfNull(http);
            ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);
            TimeSpan timeout = requestTimeout.HasValue ? requestTimeout.Value : DefaultRequestTimeout;
            if (timeout <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(requestTimeout), "The request timeout must be positive.");
            }

            _http = http;
            _key = apiKey;
            _timeout = timeout;
        }

        /// <summary>Reads the current team balance.</summary>
        /// <param name="ct">The cancellation token.</param>
        /// <returns>The team balance and billing window.</returns>
        /// <exception cref="FirecrawlException">The request failed or the response was invalid.</exception>
        public async Task<FirecrawlCreditUsage> GetCreditUsageAsync(CancellationToken ct = default)
        {
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, CreditUsageEndpoint);
            JsonElement data = await SendAsync(request, ct).ConfigureAwait(false);
            if (!data.TryGetProperty("remainingCredits", out _))
            {
                throw new FirecrawlException(FirecrawlFailure.Permanent);
            }

            FirecrawlCreditUsage? usage;
            try
            {
                usage = data.Deserialize<FirecrawlCreditUsage>(JsonSerializerOptions.Web);
            }
            catch (JsonException exception)
            {
                LogMessage.Warning(FormatFailure(request, FirecrawlFailure.Permanent, exception));
                throw new FirecrawlException(FirecrawlFailure.Permanent, null, exception);
            }
            if (usage == null)
            {
                throw new FirecrawlException(FirecrawlFailure.Permanent);
            }

            return usage;
        }

        /// <summary>Requests deterministic product extraction only. No automatic retries.</summary>
        /// <param name="url">The public HTTPS product URL.</param>
        /// <param name="ct">The cancellation token.</param>
        /// <returns>The product and the reported credit usage.</returns>
        /// <exception cref="ArgumentException"><paramref name="url"/> is not a public HTTPS URL.</exception>
        /// <exception cref="FirecrawlException">The request failed or the response was invalid.</exception>
        public async Task<FirecrawlProductResult> ScrapeProductAsync(string url, CancellationToken ct = default)
        {
            ValidateUrl(url);
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, ScrapeEndpoint)
            {
                Content = JsonContent.Create(new { url, formats = new[] { "product" } })
            };
            JsonElement data = await SendAsync(request, ct).ConfigureAwait(false);
            int cost = ReadCreditsUsed(data);
            if (!data.TryGetProperty("product", out JsonElement product) || product.ValueKind != JsonValueKind.Object)
            {
                throw new FirecrawlException(FirecrawlFailure.Permanent);
            }
            if (!product.TryGetProperty("variants", out JsonElement variants) || variants.ValueKind != JsonValueKind.Array)
            {
                throw new FirecrawlException(FirecrawlFailure.Permanent);
            }
            if (!product.TryGetProperty("title", out JsonElement titleElement) || titleElement.ValueKind != JsonValueKind.String)
            {
                throw new FirecrawlException(FirecrawlFailure.Permanent);
            }

            string? title = titleElement.GetString();
            if (title == null)
            {
                throw new FirecrawlException(FirecrawlFailure.Permanent);
            }

            FirecrawlVariant[]? parsedVariants;
            try
            {
                parsedVariants = variants.Deserialize<FirecrawlVariant[]>(JsonSerializerOptions.Web);
            }
            catch (JsonException exception)
            {
                LogMessage.Warning(FormatFailure(request, FirecrawlFailure.Permanent, exception));
                throw new FirecrawlException(FirecrawlFailure.Permanent, null, exception);
            }
            if (parsedVariants == null)
            {
                throw new FirecrawlException(FirecrawlFailure.Permanent);
            }

            return new FirecrawlProductResult(title, parsedVariants, cost);
        }

        /// <summary>Searches the web, optionally scraping each result page as markdown. No automatic retries.</summary>
        /// <param name="query">The search query, 1 to 500 characters.</param>
        /// <param name="limit">The maximum number of results, 1 to 20.</param>
        /// <param name="scrapeMarkdown">True to also return each page as markdown (costs scrape credits).</param>
        /// <param name="ct">The cancellation token.</param>
        /// <returns>The web results in the order Firecrawl returned them; results without a URL are skipped.</returns>
        /// <exception cref="ArgumentException"><paramref name="query"/> is blank or longer than 500 characters.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="limit"/> is outside 1 to 20.</exception>
        /// <exception cref="FirecrawlException">The request failed or the response was invalid.</exception>
        public async Task<IReadOnlyList<FirecrawlSearchResult>> SearchAsync(string query, int limit, bool scrapeMarkdown, CancellationToken ct)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(query);
            if (query.Length > MaxSearchQueryLength)
            {
                throw new ArgumentException("The query must be at most 500 characters.", nameof(query));
            }
            if (limit < 1 || limit > MaxSearchLimit)
            {
                throw new ArgumentOutOfRangeException(nameof(limit), "The limit must be from 1 to 20.");
            }

            object body = scrapeMarkdown
                ? new { query, limit, scrapeOptions = new { formats = new[] { new { type = "markdown" } } } }
                : new { query, limit };
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, SearchEndpoint)
            {
                Content = JsonContent.Create(body)
            };
            JsonElement data = await SendAsync(request, ct).ConfigureAwait(false);
            if (!data.TryGetProperty("web", out JsonElement web) || web.ValueKind != JsonValueKind.Array)
            {
                throw new FirecrawlException(FirecrawlFailure.Permanent);
            }

            List<FirecrawlSearchResult> results = new List<FirecrawlSearchResult>(web.GetArrayLength());
            foreach (JsonElement item in web.EnumerateArray())
            {
                string? url = ReadString(item, "url");
                if (string.IsNullOrWhiteSpace(url))
                {
                    continue;
                }

                string? title = ReadString(item, "title");
                results.Add(new FirecrawlSearchResult(url, title == null ? string.Empty : title, ReadString(item, "description"), ReadString(item, "markdown")));
            }

            return results;
        }

        /// <summary>Maps a non-success HTTP status to a failure class.</summary>
        /// <param name="status">The response status.</param>
        /// <returns>The failure class.</returns>
        private static FirecrawlFailure FailureForStatus(HttpStatusCode status)
        {
            if (status == HttpStatusCode.PaymentRequired)
            {
                return FirecrawlFailure.PaymentRequired;
            }
            if (status == HttpStatusCode.TooManyRequests)
            {
                return FirecrawlFailure.RateLimited;
            }
            if ((int)status >= 500)
            {
                return FirecrawlFailure.Transient;
            }

            return FirecrawlFailure.Permanent;
        }

        /// <summary>Use only fixed endpoints and diagnostic metadata. Exception messages can contain request or page data.</summary>
        private static string FormatFailure(HttpRequestMessage request, FirecrawlFailure failure, Exception exception)
        {
            Uri? uri = request.RequestUri;
            string endpoint = uri == null ? request.Method.Method : uri.AbsoluteUri;
            return $"Firecrawl {endpoint} {failure} failure ({exception.GetType().FullName}). {exception.StackTrace}";
        }

        /// <summary>Reads the reported credit usage from the product metadata.</summary>
        /// <param name="data">The response data object.</param>
        /// <returns>The reported credit count.</returns>
        /// <exception cref="FirecrawlException">The metadata or credit count is missing.</exception>
        private static int ReadCreditsUsed(JsonElement data)
        {
            if (!data.TryGetProperty("metadata", out JsonElement metadata) || metadata.ValueKind != JsonValueKind.Object)
            {
                throw new FirecrawlException(FirecrawlFailure.Permanent);
            }
            if (!metadata.TryGetProperty("creditsUsed", out JsonElement credits) || !credits.TryGetInt32(out int used))
            {
                throw new FirecrawlException(FirecrawlFailure.Permanent);
            }

            return used;
        }

        /// <summary>Reads the Retry-After delta or date.</summary>
        /// <param name="response">The response carrying the header.</param>
        /// <returns>The delay, when the header is present.</returns>
        private static TimeSpan? ReadRetryAfter(HttpResponseMessage response)
        {
            RetryConditionHeaderValue? hint = response.Headers.RetryAfter;
            if (hint == null)
            {
                return null;
            }
            if (hint.Delta.HasValue)
            {
                return hint.Delta.Value;
            }
            if (hint.Date.HasValue)
            {
                TimeSpan delay = hint.Date.Value - DateTimeOffset.UtcNow;
                return delay < TimeSpan.Zero ? TimeSpan.Zero : delay;
            }

            return null;
        }

        /// <summary>Reads an optional string property.</summary>
        /// <param name="item">The JSON object.</param>
        /// <param name="name">The property name.</param>
        /// <returns>The string, or null when absent or not a string.</returns>
        private static string? ReadString(JsonElement item, string name)
        {
            if (item.ValueKind != JsonValueKind.Object || !item.TryGetProperty(name, out JsonElement value) || value.ValueKind != JsonValueKind.String)
            {
                return null;
            }

            return value.GetString();
        }

        /// <summary>Sends one authenticated request and unwraps the response data.</summary>
        /// <param name="request">The request to send.</param>
        /// <param name="ct">The caller cancellation token.</param>
        /// <returns>The <c>data</c> object of a successful response.</returns>
        /// <exception cref="FirecrawlException">The request failed or the response was invalid.</exception>
        private async Task<JsonElement> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _key);
            using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(_timeout);
            try
            {
                using HttpResponseMessage response = await _http.SendAsync(request, timeout.Token).ConfigureAwait(false);
                if (!response.IsSuccessStatusCode)
                {
                    throw new FirecrawlException(FailureForStatus(response.StatusCode), ReadRetryAfter(response));
                }

                JsonElement root = await response.Content.ReadFromJsonAsync<JsonElement>(timeout.Token).ConfigureAwait(false);
                if (root.ValueKind != JsonValueKind.Object)
                {
                    throw new FirecrawlException(FirecrawlFailure.Permanent);
                }
                if (!root.TryGetProperty("success", out JsonElement success) || success.ValueKind != JsonValueKind.True
                    || !root.TryGetProperty("data", out JsonElement data) || data.ValueKind != JsonValueKind.Object)
                {
                    throw new FirecrawlException(FirecrawlFailure.Permanent);
                }

                return data;
            }
            catch (HttpRequestException exception)
            {
                LogMessage.Warning(FormatFailure(request, FirecrawlFailure.Transient, exception));
                throw new FirecrawlException(FirecrawlFailure.Transient, null, exception);
            }
            catch (OperationCanceledException exception) when (!ct.IsCancellationRequested)
            {
                LogMessage.Warning(FormatFailure(request, FirecrawlFailure.Transient, exception));
                throw new FirecrawlException(FirecrawlFailure.Transient, null, exception);
            }
            catch (JsonException exception)
            {
                LogMessage.Warning(FormatFailure(request, FirecrawlFailure.Permanent, exception));
                throw new FirecrawlException(FirecrawlFailure.Permanent, null, exception);
            }
        }

        /// <summary>Rejects a URL that is not a public HTTPS address.</summary>
        /// <param name="url">The URL to validate.</param>
        /// <exception cref="ArgumentException"><paramref name="url"/> is missing, uses another scheme, is loopback or carries user info.</exception>
        private static void ValidateUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                throw new ArgumentException("Expected a public HTTPS URL.", nameof(url));
            }
            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri)
                || !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
                || uri.IsLoopback
                || uri.UserInfo.Length > 0)
            {
                throw new ArgumentException("Expected a public HTTPS URL.", nameof(url));
            }
        }
    }
}
