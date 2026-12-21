// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace AnointedAutomation.SEO.IndexNow
{
    /// <summary>
    /// Typed answer of one IndexNow submission. <see cref="None"/> is the undetermined value (the enum convention for
    /// value 0); every other member is one of the protocol answers.
    /// </summary>
    public enum IndexNowStatus
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>200: the URLs were submitted.</summary>
        Ok = 1,

        /// <summary>202: accepted, the key is being validated.</summary>
        Accepted = 2,

        /// <summary>400: the request is malformed.</summary>
        BadRequest = 3,

        /// <summary>403: the key is not valid for the host.</summary>
        Forbidden = 4,

        /// <summary>422: the URLs do not belong to the host, or the key does not match.</summary>
        Unprocessable = 5,

        /// <summary>429: too many requests.</summary>
        TooManyRequests = 6,

        /// <summary>Any other non-success answer, including a 5xx.</summary>
        Failed = 7,

        /// <summary>The request never reached the endpoint.</summary>
        NetworkError = 8
    }

    /// <summary>
    /// Settings for <see cref="IndexNowClient"/>. The endpoint, key and optional key location come from the host;
    /// <see cref="Validate"/> rejects a bad configuration at startup.
    /// </summary>
    public sealed class IndexNowOptions
    {
        /// <summary>Bing's own IndexNow endpoint.</summary>
        public const string BingEndpoint = "https://www.bing.com/indexnow";

        /// <summary>The public endpoint every search engine behind IndexNow shares.</summary>
        public const string DefaultEndpoint = "https://api.indexnow.org/indexnow";

        /// <summary>The protocol maximum of URLs in one submission.</summary>
        public const int MaxUrlsPerCall = 10000;

        /// <summary>Yandex's own IndexNow endpoint.</summary>
        public const string YandexEndpoint = "https://yandex.com/indexnow";

        /// <summary>The three built-in engines, so one call can notify all of them.</summary>
        public static readonly IReadOnlyList<KeyValuePair<string, string>> DefaultEngines = new KeyValuePair<string, string>[]
        {
            new KeyValuePair<string, string>("indexnow", DefaultEndpoint),
            new KeyValuePair<string, string>("bing", BingEndpoint),
            new KeyValuePair<string, string>("yandex", YandexEndpoint)
        };

        /// <summary>Submission endpoint; defaults to <see cref="DefaultEndpoint"/>. Optional.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string? Endpoint { get; set; }

        /// <summary>
        /// The host the URLs belong to. Defaults to the host of the first submitted URL. Optional.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string? Host { get; set; }

        /// <summary>The key (8 to 128 letters, digits or dashes), published at <c>/{key}.txt</c>. Required.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string? Key { get; set; }

        /// <summary>Full URL of the key file, when it is not at the root of the host. Optional.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string? KeyLocation { get; set; }

        /// <summary>The endpoint to submit to (the default when unset).</summary>
        public string ResolveEndpoint()
        {
            return string.IsNullOrWhiteSpace(Endpoint) ? DefaultEndpoint : Endpoint;
        }

        /// <summary>Throws when the configuration cannot work, so a bad host config fails at startup.</summary>
        /// <exception cref="ArgumentException">The key is missing or invalid, or the endpoint is not an absolute http(s) URL.</exception>
        public void Validate()
        {
            ValidateSettings(Key, KeyLocation, Host, Endpoint);
        }

        private static bool IsHttpUrl(string? value)
        {
            return !string.IsNullOrWhiteSpace(value)
                && Uri.TryCreate(value, UriKind.Absolute, out Uri? uri)
                && (string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal) || string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal));
        }

        private static void ValidateSettings(string? Key, string? KeyLocation, string? Host, string? Endpoint)
        {
            if (!IndexNowClient.IsValidKey(Key))
            {
                throw new ArgumentException("An IndexNow key is 8 to 128 letters, digits or dashes.", nameof(Key));
            }
            if (!string.IsNullOrWhiteSpace(KeyLocation) && !IsHttpUrl(KeyLocation))
            {
                throw new ArgumentException("The key location must be an absolute http or https URL.", nameof(KeyLocation));
            }
            if (!string.IsNullOrWhiteSpace(Host) && Host.IndexOf('/') >= 0)
            {
                throw new ArgumentException("The host is a bare host name, without a scheme or path.", nameof(Host));
            }
            if (!string.IsNullOrWhiteSpace(Endpoint) && !IsHttpUrl(Endpoint))
            {
                throw new ArgumentException("The endpoint must be an absolute http or https URL.", nameof(Endpoint));
            }
        }
    }

    /// <summary>One engine's answer in a multi-engine submission.</summary>
    public sealed class IndexNowEngineResult
    {
        /// <summary>Creates an engine answer.</summary>
        /// <param name="engine">The engine name (indexnow, bing or yandex).</param>
        /// <param name="endpoint">The endpoint that was called.</param>
        /// <param name="result">The engine's batch answers.</param>
        public IndexNowEngineResult(string engine, string endpoint, IndexNowResult result)
        {
            this.engine = engine;
            this.endpoint = endpoint;
            Result = result;
        }

        /// <summary>True when every batch was accepted.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public bool Accepted { get { return Result.Accepted; } }

        /// <summary>The endpoint that was called.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string endpoint { get; }

        /// <summary>The engine name (indexnow, bing or yandex).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string engine { get; }

        /// <summary>The engine's batch answers.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public IndexNowResult Result { get; }
    }

    /// <summary>The answer to one batch of at most <see cref="IndexNowOptions.MaxUrlsPerCall"/> URLs.</summary>
    public sealed class IndexNowBatchResult
    {
        /// <summary>Creates a batch answer.</summary>
        /// <param name="statusCode">The typed answer.</param>
        /// <param name="httpStatusCode">The HTTP status; 0 when the request never reached the endpoint.</param>
        /// <param name="count">How many URLs the batch held.</param>
        /// <param name="message">The endpoint's body or the transport error, when there is one.</param>
        public IndexNowBatchResult(IndexNowStatus statusCode, int httpStatusCode, int count, string? message = null)
        {
            this.statusCode = statusCode;
            this.httpStatusCode = httpStatusCode;
            this.count = count;
            Message = message;
        }

        /// <summary>True for <see cref="IndexNowStatus.Ok"/> and <see cref="IndexNowStatus.Accepted"/>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public bool Accepted { get { return statusCode == IndexNowStatus.Ok || statusCode == IndexNowStatus.Accepted; } }

        /// <summary>How many URLs the batch held.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int count { get; }

        /// <summary>The HTTP status; 0 when the request never reached the endpoint.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int httpStatusCode { get; }

        /// <summary>The endpoint's body or the transport error, when there is one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string? Message { get; }

        /// <summary>The typed answer.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public IndexNowStatus statusCode { get; }
    }

    /// <summary>
    /// The answers to a whole submission, including one <see cref="IndexNowBatchResult"/> per batch when the URL list
    /// was split.
    /// </summary>
    public sealed class IndexNowResult
    {
        private readonly List<IndexNowBatchResult> _batches;

        /// <summary>Creates a result from its batches.</summary>
        /// <param name="batches">The batch answers. A null list is treated as empty.</param>
        /// <exception cref="ArgumentException">A batch is null.</exception>
        public IndexNowResult(IEnumerable<IndexNowBatchResult>? batches = null)
        {
            _batches = new List<IndexNowBatchResult>();
            if (batches == null)
            {
                return;
            }
            foreach (IndexNowBatchResult batch in batches)
            {
                if (batch == null)
                {
                    throw new ArgumentException("A batch result is null.", nameof(batches));
                }
                _batches.Add(batch);
            }
        }

        /// <summary>True when every batch was accepted.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public bool Accepted
        {
            get
            {
                for (int i = 0; i < _batches.Count; i++)
                {
                    if (!_batches[i].Accepted)
                    {
                        return false;
                    }
                }
                return _batches.Count > 0;
            }
        }

        /// <summary>One answer per submitted batch, in order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public IReadOnlyList<IndexNowBatchResult> Batches { get { return _batches; } }

        /// <summary>The first message that is set, when there is one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string? Message
        {
            get
            {
                for (int i = 0; i < _batches.Count; i++)
                {
                    if (!string.IsNullOrWhiteSpace(_batches[i].Message))
                    {
                        return _batches[i].Message;
                    }
                }
                return null;
            }
        }

        /// <summary>
        /// The overall answer: the first failing batch, else <see cref="IndexNowStatus.Accepted"/> when any batch was
        /// accepted and <see cref="IndexNowStatus.Ok"/> when every batch was.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public IndexNowStatus statusCode
        {
            get
            {
                IndexNowStatus status = IndexNowStatus.None;
                for (int i = 0; i < _batches.Count; i++)
                {
                    if (!_batches[i].Accepted)
                    {
                        return _batches[i].statusCode;
                    }
                    status = _batches[i].statusCode == IndexNowStatus.Accepted ? IndexNowStatus.Accepted : IndexNowStatus.Ok;
                }
                return status;
            }
        }

        /// <summary>How many URLs were submitted in total.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int UrlCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _batches.Count; i++)
                {
                    count += _batches[i].count;
                }
                return count;
            }
        }

        /// <summary>Renders every batch answer on one line, for a log or a console tool.</summary>
        /// <returns>The readable summary.</returns>
        public override string ToString()
        {
            StringBuilder builder = new StringBuilder();
            builder.Append(Accepted ? "accepted" : "not accepted");
            builder.Append(" (").Append(UrlCount.ToString(CultureInfo.InvariantCulture)).Append(" URL(s) in ");
            builder.Append(_batches.Count.ToString(CultureInfo.InvariantCulture)).Append(" batch(es))");
            for (int i = 0; i < _batches.Count; i++)
            {
                IndexNowBatchResult batch = _batches[i];
                builder.Append('\n').Append("  batch ").Append((i + 1).ToString(CultureInfo.InvariantCulture));
                builder.Append(": ").Append(batch.statusCode.ToString());
                builder.Append(" (").Append(batch.httpStatusCode.ToString(CultureInfo.InvariantCulture)).Append(')');
            }
            return builder.ToString();
        }
    }

    /// <summary>Creates and checks IndexNow keys.</summary>
    public static class IndexNowKey
    {
        /// <summary>Creates a random key of <c>a</c>-<c>f</c> and <c>0</c>-<c>9</c>, ready to publish.</summary>
        /// <param name="length">Key length, 8 to 128. Defaults to 32.</param>
        /// <returns>The key.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The length is outside 8 to 128.</exception>
        public static string Create(int length = 32)
        {
            if (length < 8 || length > 128)
            {
                throw new ArgumentOutOfRangeException(nameof(length), "An IndexNow key is 8 to 128 characters.");
            }

            const string Alphabet = "0123456789abcdef";
            StringBuilder builder = new StringBuilder(length);
            byte[] buffer = new byte[length];
            RandomNumberGenerator.Fill(buffer);
            for (int i = 0; i < length; i++)
            {
                builder.Append(Alphabet[buffer[i] & 15]);
            }
            return builder.ToString();
        }

        /// <summary>
        /// The content of the key file, published at <c>https://{host}/{key}.txt</c>: the key itself.
        /// </summary>
        /// <param name="key">A valid key.</param>
        /// <returns>The file content, ending with a newline.</returns>
        /// <exception cref="ArgumentException">The key is not valid.</exception>
        public static string FileContent(string? key)
        {
            if (!IndexNowClient.IsValidKey(key))
            {
                throw new ArgumentException("An IndexNow key is 8 to 128 letters, digits or dashes.", nameof(key));
            }
            return key + "\n";
        }
    }
}
