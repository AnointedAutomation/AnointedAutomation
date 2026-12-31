// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
using System;

namespace AnointedAutomation.Logging
{
    /// <summary>
    /// Settings for <see cref="ApiLogShipper"/>. The base URL and the client API key are required; the rest have
    /// documented defaults that suit the Anointed log ingest. <see cref="Validate"/> runs when the shipper is created.
    /// </summary>
    public sealed class ApiLogShipperOptions
    {
        /// <summary>The most entries one POST may carry (the API limit).</summary>
        public const int MaxBatchSize = 500;

        /// <summary>The longest message text the API accepts; longer text is clipped.</summary>
        public const int MaxMessageLength = 10000;

        /// <summary>
        /// Creates the options.
        /// </summary>
        /// <param name="baseUrl">The API base URL, such as https://api.example.com; must be an absolute http or https URL.</param>
        /// <param name="clientApiKey">The client API key with the logs:write scope, sent as x-client-api-key.</param>
        public ApiLogShipperOptions(string baseUrl, string clientApiKey)
        {
            BaseUrl = baseUrl;
            ClientApiKey = clientApiKey;
        }

        /// <summary>The wait after the first failed POST; it doubles per failure in a row up to <see cref="backoffMax"/>. Default 10 seconds.</summary>
        public TimeSpan backoffBase { get; set; } = TimeSpan.FromSeconds(10);

        /// <summary>The longest wait between retries, also used while the key is rejected (401/403). Default 60 seconds.</summary>
        public TimeSpan backoffMax { get; set; } = TimeSpan.FromSeconds(60);

        /// <summary>The API base URL; the shipper posts to {BaseUrl}/api/client/logs.</summary>
        public string BaseUrl { get; }

        /// <summary>Entries per POST, 1 to <see cref="MaxBatchSize"/>; this many waiting also flushes early. Default 500.</summary>
        public int batchSize { get; set; } = MaxBatchSize;

        /// <summary>The most entries held in memory; beyond it the oldest is dropped and counted. Default 10000.</summary>
        public int capacity { get; set; } = 10000;

        /// <summary>The client API key (scope logs:write). Never logged.</summary>
        public string ClientApiKey { get; }

        /// <summary>The longest time an entry waits before a flush. Default 5 seconds.</summary>
        public TimeSpan flushInterval { get; set; } = TimeSpan.FromSeconds(5);

        /// <summary>The time limit for one POST. Default 10 seconds.</summary>
        public TimeSpan postTimeout { get; set; } = TimeSpan.FromSeconds(10);

        /// <summary>
        /// Optional redactor applied to every message text right before it is sent (pass the app's secret redactor).
        /// Null sends the text as logged.
        /// </summary>
        public Func<string, string>? Redact { get; set; }

        /// <summary>
        /// Throws when a setting is missing or out of range. Called by the <see cref="ApiLogShipper"/> constructor.
        /// </summary>
        /// <exception cref="ArgumentException">A setting is missing or invalid.</exception>
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(BaseUrl))
            {
                throw new ArgumentException("ApiLogShipperOptions.BaseUrl is required.");
            }
            if (!Uri.TryCreate(BaseUrl, UriKind.Absolute, out Uri? parsed) || (!string.Equals(parsed.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) && !string.Equals(parsed.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)))
            {
                throw new ArgumentException("ApiLogShipperOptions.BaseUrl must be an absolute http or https URL.");
            }
            if (string.IsNullOrWhiteSpace(ClientApiKey))
            {
                throw new ArgumentException("ApiLogShipperOptions.ClientApiKey is required.");
            }
            if (capacity < 1)
            {
                throw new ArgumentException("ApiLogShipperOptions.capacity must be at least 1.");
            }
            if (batchSize < 1 || batchSize > MaxBatchSize)
            {
                throw new ArgumentException("ApiLogShipperOptions.batchSize must be between 1 and " + MaxBatchSize + ".");
            }
            RequirePositive(flushInterval, nameof(flushInterval));
            RequirePositive(postTimeout, nameof(postTimeout));
            RequirePositive(backoffBase, nameof(backoffBase));
            if (backoffMax < backoffBase)
            {
                throw new ArgumentException("ApiLogShipperOptions.backoffMax must not be shorter than backoffBase.");
            }
        }

        /// <summary>Throws when a time setting is zero or negative.</summary>
        /// <param name="value">The setting's value.</param>
        /// <param name="name">The setting's name, used in the error.</param>
        private static void RequirePositive(TimeSpan value, string name)
        {
            if (value <= TimeSpan.Zero)
            {
                throw new ArgumentException("ApiLogShipperOptions." + name + " must be positive.", name);
            }
        }
    }
}
