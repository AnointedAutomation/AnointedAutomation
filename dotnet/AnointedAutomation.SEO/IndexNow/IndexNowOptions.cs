// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace AnointedAutomation.SEO.IndexNow
{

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
}
