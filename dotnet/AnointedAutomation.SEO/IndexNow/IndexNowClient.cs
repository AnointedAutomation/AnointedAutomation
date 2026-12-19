// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.SEO.IndexNow
{
    /// <summary>
    /// Submits changed URLs to the IndexNow endpoint (api.indexnow.org by default, or a host override for Bing or
    /// Yandex). The key file and the submission share one key. A non-2xx answer, an unreachable endpoint or a timeout
    /// becomes a typed <see cref="IndexNowResult"/>: <see cref="SubmitAsync"/> never throws for those.
    /// </summary>
    public sealed class IndexNowClient : IDisposable
    {

        private readonly bool _ownsClient;
        private readonly HttpClient _client;
        private readonly string _key;
        private readonly IndexNowOptions _options;

        /// <summary>Creates a client.</summary>
        /// <param name="options">Endpoint, key and optional key location/host. Validated here.</param>
        /// <param name="handler">Transport to use, so a test needs no network. When null a default handler is used.</param>
        /// <exception cref="ArgumentNullException"><paramref name="options"/> is null.</exception>
        /// <exception cref="ArgumentException">The options are not valid (see <see cref="IndexNowOptions.Validate"/>).</exception>
        public IndexNowClient(IndexNowOptions options, HttpMessageHandler? handler = null)
            : this(options, handler == null ? new HttpClient() : new HttpClient(handler), handler == null)
        {
        }

        /// <summary>Creates a client over an existing <see cref="HttpClient"/>.</summary>
        /// <param name="options">Endpoint, key and optional key location/host. Validated here.</param>
        /// <param name="client">The HTTP client to submit with.</param>
        /// <param name="ownsClient">True when this client created <paramref name="client"/> and should dispose it.</param>
        /// <exception cref="ArgumentNullException"><paramref name="options"/> or <paramref name="client"/> is null.</exception>
        /// <exception cref="ArgumentException">The options are not valid (see <see cref="IndexNowOptions.Validate"/>).</exception>
        public IndexNowClient(IndexNowOptions options, HttpClient client, bool ownsClient = false)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }
            if (client == null)
            {
                throw new ArgumentNullException(nameof(client));
            }
            options.Validate();
            string? key = options.Key;
            if (!IsValidKey(key))
            {
                throw new ArgumentException("An IndexNow key is 8 to 128 letters, digits or dashes.", nameof(options));
            }
            _key = key;
            _options = options;
            _client = client;
            _ownsClient = ownsClient;
        }

        /// <summary>The key, for the key file this client expects at the host root.</summary>
        public string Key { get { return _key; } }

        /// <summary>
        /// The body of one IndexNow submission, so a host can log or sign off on exactly what is sent.
        /// </summary>
        /// <param name="urls">The URLs of this batch.</param>
        /// <returns>The JSON request body.</returns>
        /// <exception cref="ArgumentException">The list is null or empty, or a URL is not absolute.</exception>
        public string CreatePayload(IReadOnlyList<string> urls)
        {
            if (urls == null)
            {
                throw new ArgumentNullException(nameof(urls));
            }
            if (urls.Count == 0)
            {
                throw new ArgumentException("An IndexNow submission needs at least one URL.", nameof(urls));
            }

            string host = string.IsNullOrWhiteSpace(_options.Host) ? ResolveHost(urls[0]) : _options.Host;
            StringBuilder builder = new StringBuilder();
            builder.Append('{');
            builder.Append("\"host\":\"").Append(JsonEscape(host)).Append("\",");
            builder.Append("\"key\":\"").Append(JsonEscape(_key)).Append('"');
            if (!string.IsNullOrWhiteSpace(_options.KeyLocation))
            {
                builder.Append(",\"keyLocation\":\"").Append(JsonEscape(_options.KeyLocation)).Append('"');
            }
            builder.Append(",\"urlList\":[");
            for (int i = 0; i < urls.Count; i++)
            {
                string url = urls[i];
                if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri)
                    || (!string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal) && !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal)))
                {
                    throw new ArgumentException("Every submitted URL must be an absolute http or https URL.", nameof(urls));
                }
                if (i > 0)
                {
                    builder.Append(',');
                }
                builder.Append('"').Append(JsonEscape(url)).Append('"');
            }
            builder.Append("]}");
            return builder.ToString();
        }

        /// <summary>Disposes the HTTP client when this instance owns it.</summary>
        public void Dispose()
        {
            if (_ownsClient)
            {
                _client.Dispose();
            }
        }

        /// <summary>True when a string is a usable IndexNow key: 8 to 128 letters, digits or dashes.</summary>
        /// <param name="key">The candidate key.</param>
        /// <returns>True when the key can be published and submitted.</returns>
        public static bool IsValidKey([NotNullWhen(true)] string? key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return false;
            }
            if (key.Length < 8 || key.Length > 128)
            {
                return false;
            }
            for (int i = 0; i < key.Length; i++)
            {
                if (!IsKeyCharacter(key[i]))
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>Maps an HTTP status to the typed answer.</summary>
        /// <param name="statusCode">The HTTP status.</param>
        /// <returns>The typed answer.</returns>
        public static IndexNowStatus MapStatus(int statusCode)
        {
            switch (statusCode)
            {
                case 200:
                    return IndexNowStatus.Ok;
                case 202:
                    return IndexNowStatus.Accepted;
                case 400:
                    return IndexNowStatus.BadRequest;
                case 403:
                    return IndexNowStatus.Forbidden;
                case 422:
                    return IndexNowStatus.Unprocessable;
                case 429:
                    return IndexNowStatus.TooManyRequests;
                default:
                    return IndexNowStatus.Failed;
            }
        }

        /// <summary>Returns the host of an absolute URL, without the scheme or path.</summary>
        /// <param name="url">The URL.</param>
        /// <returns>The bare host.</returns>
        /// <exception cref="ArgumentException">The URL is not absolute http or https.</exception>
        public static string ResolveHost(string url)
        {
            if (string.IsNullOrWhiteSpace(url)
                || !Uri.TryCreate(url, UriKind.Absolute, out Uri? uri)
                || (!string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal) && !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal)))
            {
                throw new ArgumentException("A submitted URL must be an absolute http or https URL.", nameof(url));
            }
            return uri.Authority.ToLowerInvariant();
        }

        /// <summary>
        /// Submits the URLs, splitting them into batches of at most
        /// <see cref="IndexNowOptions.MaxUrlsPerCall"/>. A non-2xx answer never throws.
        /// </summary>
        /// <param name="urls">The changed URLs. Empty submits nothing and answers an empty result.</param>
        /// <param name="cancellationToken">Cancels the submission.</param>
        /// <returns>One answer per batch.</returns>
        public async Task<IndexNowResult> SubmitAsync(IEnumerable<string> urls, CancellationToken cancellationToken = default)
        {
            if (urls == null)
            {
                throw new ArgumentNullException(nameof(urls));
            }

            List<string> pending = new List<string>(urls);
            if (pending.Count == 0)
            {
                return new IndexNowResult();
            }

            List<IndexNowBatchResult> results = new List<IndexNowBatchResult>();
            for (int offset = 0; offset < pending.Count; offset += IndexNowOptions.MaxUrlsPerCall)
            {
                int count = Math.Min(IndexNowOptions.MaxUrlsPerCall, pending.Count - offset);
                List<string> batch = pending.GetRange(offset, count);
                results.Add(await SubmitBatchAsync(batch, cancellationToken).ConfigureAwait(false));
            }
            return new IndexNowResult(results);
        }

        /// <summary>
        /// Submits the same URLs to several engines in one call (api.indexnow.org, Bing and Yandex by default). Each
        /// engine gets its own batches and its own typed result; a failure at one engine never stops the others.
        /// </summary>
        /// <param name="urls">The changed URLs.</param>
        /// <param name="engines">The engines; null uses <see cref="IndexNowOptions.DefaultEngines"/>.</param>
        /// <param name="cancellationToken">Cancels the submission.</param>
        /// <returns>One answer per engine.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="urls"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="engines"/> is empty or names no absolute endpoint.</exception>
        public async Task<IReadOnlyList<IndexNowEngineResult>> SubmitToEnginesAsync(
            IEnumerable<string> urls,
            IEnumerable<KeyValuePair<string, string>>? engines = null,
            CancellationToken cancellationToken = default)
        {
            if (urls == null)
            {
                throw new ArgumentNullException(nameof(urls));
            }
            List<KeyValuePair<string, string>> list = engines == null
                ? new List<KeyValuePair<string, string>>(IndexNowOptions.DefaultEngines)
                : new List<KeyValuePair<string, string>>(engines);
            if (list.Count == 0)
            {
                throw new ArgumentException("A multi-engine submission needs at least one engine.", nameof(engines));
            }

            List<string> pending = new List<string>(urls);
            List<IndexNowEngineResult> answers = new List<IndexNowEngineResult>(list.Count);
            for (int i = 0; i < list.Count; i++)
            {
                KeyValuePair<string, string> engine = list[i];
                if (string.IsNullOrWhiteSpace(engine.Key)
                    || !Uri.TryCreate(engine.Value, UriKind.Absolute, out Uri? endpoint)
                    || (!string.Equals(endpoint.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal) && !string.Equals(endpoint.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal)))
                {
                    throw new ArgumentException("An engine needs a name and an absolute http or https endpoint.", nameof(engines));
                }
                IndexNowOptions options = new IndexNowOptions
                {
                    Key = _options.Key,
                    KeyLocation = _options.KeyLocation,
                    Host = _options.Host,
                    Endpoint = engine.Value
                };
                IndexNowClient client = new IndexNowClient(options, _client, ownsClient: false);
                answers.Add(new IndexNowEngineResult(engine.Key, engine.Value, await client.SubmitAsync(pending, cancellationToken).ConfigureAwait(false)));
            }
            return answers;
        }

        private static bool IsKeyCharacter(char character)
        {
            bool letter = (character >= 'a' && character <= 'z') || (character >= 'A' && character <= 'Z');
            bool digit = character >= '0' && character <= '9';
            return letter || digit || character == '-';
        }

        private static string JsonEscape(string value)
        {
            StringBuilder builder = new StringBuilder(value.Length + 8);
            for (int i = 0; i < value.Length; i++)
            {
                char character = value[i];
                switch (character)
                {
                    case '"':
                        builder.Append("\\\"");
                        break;
                    case '\\':
                        builder.Append("\\\\");
                        break;
                    case '\n':
                        builder.Append("\\n");
                        break;
                    case '\r':
                        builder.Append("\\r");
                        break;
                    case '\t':
                        builder.Append("\\t");
                        break;
                    default:
                        if (character < ' ')
                        {
                            builder.Append("\\u").Append(((int)character).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            builder.Append(character);
                        }
                        break;
                }
            }
            return builder.ToString();
        }

        private async Task<IndexNowBatchResult> SubmitBatchAsync(List<string> urls, CancellationToken cancellationToken)
        {
            string payload;
            try
            {
                payload = CreatePayload(urls);
            }
            catch (ArgumentException exception)
            {
                LogMessage.Warning("An IndexNow batch of " + urls.Count.ToString(CultureInfo.InvariantCulture) + " URL(s) was rejected before it was sent.", exception);
                return new IndexNowBatchResult(IndexNowStatus.BadRequest, 0, urls.Count, exception.Message);
            }

            using (HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, _options.ResolveEndpoint()))
            {
                request.Content = new StringContent(payload, Encoding.UTF8, "application/json");

                try
                {
                    using (HttpResponseMessage response = await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false))
                    {
                        int code = (int)response.StatusCode;
                        string body = string.Empty;
                        string? readFailure = null;
                        try
                        {
                            body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                        }
                        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                        {
                            throw;
                        }
                        catch (Exception exception) when (exception.GetType() != typeof(OutOfMemoryException))
                        {
                            LogMessage.Warning("The IndexNow response body could not be read (HTTP " + code.ToString(CultureInfo.InvariantCulture) + ").", exception);
                            Exception? inner = exception.InnerException;
                            readFailure = "The response body could not be read: " + exception.Message
                                + (inner == null ? string.Empty : " (" + inner.Message + ")");
                        }

                        string message;
                        if (readFailure != null)
                        {
                            message = readFailure;
                        }
                        else if (string.IsNullOrWhiteSpace(body))
                        {
                            message = response.ReasonPhrase == null ? string.Empty : response.ReasonPhrase;
                        }
                        else
                        {
                            message = body.Trim();
                        }
                        return new IndexNowBatchResult(MapStatus(code), code, urls.Count, Truncate(message));
                    }
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception exception) when (exception.GetType() != typeof(OutOfMemoryException))
                {
                    LogMessage.Warning("An IndexNow batch of " + urls.Count.ToString(CultureInfo.InvariantCulture) + " URL(s) could not be sent.", exception);
                    return new IndexNowBatchResult(IndexNowStatus.NetworkError, 0, urls.Count, exception.Message);
                }
            }
        }

        private static string Truncate(string value)
        {
            const int Limit = 500;
            if (value.Length <= Limit)
            {
                return value;
            }
            return value.Substring(0, Limit);
        }

    }
}
