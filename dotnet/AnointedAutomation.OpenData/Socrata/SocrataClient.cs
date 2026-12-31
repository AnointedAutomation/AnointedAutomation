// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.OpenData.Socrata
{
    /// <summary>Reads public Socrata (SODA) datasets. Never retries and never logs: failures surface as exceptions.</summary>
    public sealed class SocrataClient
    {
        /// <summary>The header that carries the app token.</summary>
        public const string AppTokenHeader = "X-App-Token";

        private readonly TimeSpan _timeout;
        private readonly string? _appToken;
        private readonly HttpClient _http;

        /// <summary>Uses a caller-owned HTTP client and sends no app token (Socrata allows this under a lower shared limit).</summary>
        /// <param name="http">The HTTP client that sends each request.</param>
        /// <param name="requestTimeout">The timeout for one request, including the body.</param>
        /// <exception cref="ArgumentNullException"><paramref name="http"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="requestTimeout"/> is zero or negative.</exception>
        public SocrataClient(HttpClient http, TimeSpan requestTimeout)
        {
            ArgumentNullException.ThrowIfNull(http);
            if (requestTimeout <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(requestTimeout), "The request timeout must be positive.");
            }

            _http = http;
            _appToken = null;
            _timeout = requestTimeout;
        }

        /// <summary>Uses a caller-owned HTTP client and sends the app token on every request.</summary>
        /// <param name="http">The HTTP client that sends each request.</param>
        /// <param name="appToken">The Socrata app token (https://dev.socrata.com/docs/app-tokens.html).</param>
        /// <param name="requestTimeout">The timeout for one request, including the body.</param>
        /// <exception cref="ArgumentNullException"><paramref name="http"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="appToken"/> is blank.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="requestTimeout"/> is zero or negative.</exception>
        public SocrataClient(HttpClient http, string appToken, TimeSpan requestTimeout)
        {
            ArgumentNullException.ThrowIfNull(http);
            ArgumentException.ThrowIfNullOrWhiteSpace(appToken);
            if (requestTimeout <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(requestTimeout), "The request timeout must be positive.");
            }

            _http = http;
            _appToken = appToken;
            _timeout = requestTimeout;
        }

        /// <summary>Reads one keyset page.</summary>
        /// <param name="query">The page request.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The rows and the watermark of the last row.</returns>
        /// <exception cref="SocrataRateLimitedException">HTTP 429.</exception>
        /// <exception cref="SocrataException">Another non-success status, or a body that is not a JSON array.</exception>
        /// <exception cref="TimeoutException">The request timeout passed.</exception>
        public async Task<SocrataPage> GetPageAsync(SocrataQuery query, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(query);
            query.Validate();
            Uri uri = new Uri(query.DomainBase, query.BuildRelativeUrl());
            IReadOnlyList<JsonElement> rows = await GetRowsAsync(uri, cancellationToken).ConfigureAwait(false);
            if (rows.Count == 0)
            {
                return new SocrataPage(rows, null, null);
            }

            JsonElement last = rows[rows.Count - 1];
            return new SocrataPage(rows, ReadString(last, query.WatermarkField), ReadString(last, ":id"));
        }

        /// <summary>One filtered read, used to re-check a single record.</summary>
        /// <param name="domainBase">The portal base, an absolute https URI.</param>
        /// <param name="datasetId">The four-by-four dataset id.</param>
        /// <param name="whereClause">The SoQL filter.</param>
        /// <param name="limit">Rows to return, 1 to 50000.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The matching rows.</returns>
        /// <exception cref="SocrataRateLimitedException">HTTP 429.</exception>
        /// <exception cref="SocrataException">Another non-success status, or a body that is not a JSON array.</exception>
        /// <exception cref="TimeoutException">The request timeout passed.</exception>
        public Task<IReadOnlyList<JsonElement>> GetWhereAsync(Uri domainBase, string datasetId, string whereClause, int limit, CancellationToken cancellationToken)
        {
            SocrataQuery.ValidateDomain(domainBase);
            SocrataQuery.ValidateDatasetId(datasetId);
            ArgumentException.ThrowIfNullOrWhiteSpace(whereClause);
            SocrataQuery.ValidateLimit(limit);
            string relative = $"/resource/{datasetId}.json?$select={Uri.EscapeDataString(":id,*")}&$where={Uri.EscapeDataString(whereClause)}&$order={Uri.EscapeDataString(":id ASC")}&$limit={limit.ToString(CultureInfo.InvariantCulture)}";
            return GetRowsAsync(new Uri(domainBase, relative), cancellationToken);
        }

        /// <summary>Sends one request within the timeout and returns the rows of the response.</summary>
        /// <param name="uri">The request address.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The rows.</returns>
        private async Task<IReadOnlyList<JsonElement>> GetRowsAsync(Uri uri, CancellationToken cancellationToken)
        {
            using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(_timeout);
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, uri);
            if (_appToken != null)
            {
                request.Headers.Add(AppTokenHeader, _appToken);
            }
            try
            {
                using HttpResponseMessage response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token).ConfigureAwait(false);
                string body = await response.Content.ReadAsStringAsync(timeout.Token).ConfigureAwait(false);
                if (response.StatusCode == HttpStatusCode.TooManyRequests)
                {
                    throw new SocrataRateLimitedException(ReadRetryAfterSeconds(response));
                }
                if (!response.IsSuccessStatusCode)
                {
                    throw new SocrataException((int)response.StatusCode, body);
                }

                return ParseRows((int)response.StatusCode, body);
            }
            catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
            {
                throw new TimeoutException($"Socrata request timed out after {_timeout.TotalSeconds.ToString(CultureInfo.InvariantCulture)} seconds.", exception);
            }
        }

        /// <summary>Parses a response body as a JSON array of rows.</summary>
        /// <param name="statusCode">The response status code, used in errors.</param>
        /// <param name="body">The response body.</param>
        /// <returns>The rows.</returns>
        private static IReadOnlyList<JsonElement> ParseRows(int statusCode, string body)
        {
            try
            {
                using JsonDocument document = JsonDocument.Parse(body);
                if (document.RootElement.ValueKind != JsonValueKind.Array)
                {
                    throw new SocrataException(statusCode, body);
                }

                List<JsonElement> rows = new List<JsonElement>(document.RootElement.GetArrayLength());
                foreach (JsonElement row in document.RootElement.EnumerateArray())
                {
                    rows.Add(row.Clone());
                }

                return rows;
            }
            catch (JsonException exception)
            {
                throw new SocrataException(statusCode, body, exception);
            }
        }

        /// <summary>Reads the retry delay of a response.</summary>
        /// <param name="response">The response.</param>
        /// <returns>The delay in seconds, or null when the response gives none.</returns>
        private static int? ReadRetryAfterSeconds(HttpResponseMessage response)
        {
            if (response.Headers.RetryAfter == null || !response.Headers.RetryAfter.Delta.HasValue)
            {
                return null;
            }

            return (int)response.Headers.RetryAfter.Delta.Value.TotalSeconds;
        }

        /// <summary>Reads a field of a row as text.</summary>
        /// <param name="row">The row.</param>
        /// <param name="field">The field name.</param>
        /// <returns>The string value, the raw JSON for other kinds, or null when absent.</returns>
        private static string? ReadString(JsonElement row, string field)
        {
            if (row.ValueKind != JsonValueKind.Object || !row.TryGetProperty(field, out JsonElement value) || value.ValueKind == JsonValueKind.Null)
            {
                return null;
            }

            return value.ValueKind == JsonValueKind.String ? value.GetString() : value.GetRawText();
        }
    }
}
