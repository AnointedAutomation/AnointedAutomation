// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.APIMiddleware.BotDefense.WebBotAuth
{
    /// <summary>
    /// One public key from an agent's key directory: a JWK reduced to what signature verification needs. Every
    /// member mirrors the wire name of its JWK field, so the C# name is PascalCase and the JSON name is not derived
    /// from it.
    /// </summary>
    public sealed class WebBotAuthKey
    {
        /// <summary>Creates a key from JWK members.</summary>
        /// <param name="kty">The key type, for example EC, RSA or OKP.</param>
        /// <param name="crv">The curve for EC and OKP keys.</param>
        /// <param name="x">The X coordinate (EC) or public key (OKP), base64url.</param>
        /// <param name="y">The Y coordinate for EC keys, base64url.</param>
        /// <param name="n">The RSA modulus, base64url.</param>
        /// <param name="e">The RSA exponent, base64url.</param>
        /// <param name="kid">The key id, matched against the signature's keyid parameter.</param>
        /// <param name="alg">The algorithm the directory says this key uses, when it says.</param>
        public WebBotAuthKey(string kty, string? crv, string? x, string? y, string? n, string? e, string? kid, string? alg)
        {
            Kty = kty;
            Crv = crv;
            X = x;
            Y = y;
            N = n;
            E = e;
            Kid = kid;
            Alg = alg;
        }

        /// <summary>The key type: EC, RSA or OKP.</summary>
        public string Kty { get; }

        /// <summary>The curve for EC and OKP keys.</summary>
        public string? Crv { get; }

        /// <summary>The X coordinate (EC) or public key (OKP), base64url.</summary>
        public string? X { get; }

        /// <summary>The Y coordinate for EC keys, base64url.</summary>
        public string? Y { get; }

        /// <summary>The RSA modulus, base64url.</summary>
        public string? N { get; }

        /// <summary>The RSA exponent, base64url.</summary>
        public string? E { get; }

        /// <summary>The key id.</summary>
        public string? Kid { get; }

        /// <summary>The algorithm the directory says this key uses, when it says.</summary>
        public string? Alg { get; }

        /// <summary>Reads one JWK from JSON.</summary>
        /// <param name="json">The JWK object.</param>
        /// <returns>The key, or null when it has no usable key type.</returns>
        public static WebBotAuthKey? FromJson(JsonElement json)
        {
            if (json.ValueKind != JsonValueKind.Object)
            {
                return null;
            }
            string? kty = ReadString(json, "kty");
            if (string.IsNullOrEmpty(kty))
            {
                return null;
            }
            return new WebBotAuthKey(
                kty!,
                ReadString(json, "crv"),
                ReadString(json, "x"),
                ReadString(json, "y"),
                ReadString(json, "n"),
                ReadString(json, "e"),
                ReadString(json, "kid"),
                ReadString(json, "alg"));
        }

        private static string? ReadString(JsonElement json, string name)
        {
            JsonElement value;
            return json.TryGetProperty(name, out value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
        }
    }

    /// <summary>An agent's published key set, with the agent origin it was fetched from.</summary>
    public sealed class WebBotAuthKeySet
    {
        /// <summary>Creates a key set.</summary>
        /// <param name="agent">The agent origin.</param>
        /// <param name="keys">The published keys.</param>
        /// <exception cref="ArgumentNullException"><paramref name="agent"/> or <paramref name="keys"/> is null.</exception>
        public WebBotAuthKeySet(string agent, IReadOnlyList<WebBotAuthKey> keys)
        {
            Agent = agent ?? throw new ArgumentNullException(nameof(agent));
            Keys = keys ?? throw new ArgumentNullException(nameof(keys));
        }

        /// <summary>The agent origin the keys were fetched from.</summary>
        public string Agent { get; }

        /// <summary>The published keys.</summary>
        public IReadOnlyList<WebBotAuthKey> Keys { get; }
    }

    /// <summary>Fetches and caches an agent's key directory. Injected so tests and hosts can replace transport and caching.</summary>
    public interface IWebBotAuthKeyDirectoryClient
    {
        /// <summary>Gets the key set for an agent origin.</summary>
        /// <param name="agent">The agent origin named by Signature-Agent.</param>
        /// <param name="cancellationToken">Cancellation.</param>
        /// <returns>The key set, or null when the agent publishes none.</returns>
        Task<WebBotAuthKeySet?> GetAsync(string agent, CancellationToken cancellationToken);
    }

    /// <summary>
    /// Default directory client: GETs <c>{agent}{KeyDirectoryPath}</c> over HTTPS, reads a bounded body, parses the
    /// JWK Set and caches it for <see cref="WebBotAuthOptions.KeyDirectoryCacheFor"/>. A failed fetch is not cached,
    /// so an agent that was down is retried on the next request.
    /// </summary>
    public sealed class HttpWebBotAuthKeyDirectoryClient : IWebBotAuthKeyDirectoryClient
    {
        private sealed class CacheEntry
        {
            public CacheEntry(DateTimeOffset expires, WebBotAuthKeySet keys)
            {
                this.expires = expires;
                KeySet = keys;
            }

            public DateTimeOffset expires { get; }

            public WebBotAuthKeySet KeySet { get; }
        }

        private static readonly JsonDocumentOptions DocumentOptions = new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip };
        private readonly HttpClient _http;
        private readonly WebBotAuthOptions _options;
        private readonly Func<DateTimeOffset> _clock;
        private readonly ConcurrentDictionary<string, CacheEntry> _cache = new ConcurrentDictionary<string, CacheEntry>(StringComparer.Ordinal);

        /// <summary>Creates the client.</summary>
        /// <param name="http">The HTTP client used for directory fetches.</param>
        /// <param name="options">The options.</param>
        /// <exception cref="ArgumentNullException"><paramref name="http"/> or <paramref name="options"/> is null.</exception>
        public HttpWebBotAuthKeyDirectoryClient(HttpClient http, WebBotAuthOptions options)
            : this(http, options, () => DateTimeOffset.UtcNow)
        {
        }

        /// <summary>Creates the client with an injectable clock (tests).</summary>
        /// <param name="http">The HTTP client used for directory fetches.</param>
        /// <param name="options">The options.</param>
        /// <param name="clock">The clock.</param>
        /// <exception cref="ArgumentNullException">A parameter is null.</exception>
        public HttpWebBotAuthKeyDirectoryClient(HttpClient http, WebBotAuthOptions options, Func<DateTimeOffset> clock)
        {
            _http = http ?? throw new ArgumentNullException(nameof(http));
            _options = options ?? throw new ArgumentNullException(nameof(options));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _options.Validate();
        }

        /// <summary>The most directories cached; exposed for tests and metrics.</summary>
        public int CacheCount
        {
            get { return _cache.Count; }
        }

        /// <inheritdoc />
        public async Task<WebBotAuthKeySet?> GetAsync(string agent, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(agent))
            {
                throw new ArgumentException("An agent origin is required.", nameof(agent));
            }
            DateTimeOffset now = _clock();
            CacheEntry cached;
            if (_cache.TryGetValue(agent, out cached!) && cached.expires > now)
            {
                return cached.KeySet;
            }
            string url = agent.TrimEnd('/') + _options.KeyDirectoryPath;
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Accept.ParseAdd("application/json");
            using HttpResponseMessage response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }
            using Stream stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            byte[] body = await ReadBoundedAsync(stream, _options.MaxKeyDirectoryBytes, cancellationToken).ConfigureAwait(false);
            WebBotAuthKeySet? keys = Parse(agent, body);
            if (keys != null)
            {
                Remember(agent, keys, now);
            }
            return keys;
        }

        /// <summary>Parses a JWK Set body. Exposed so a host can reuse the parser for a stored directory.</summary>
        /// <param name="agent">The agent origin.</param>
        /// <param name="body">The UTF-8 JSON body.</param>
        /// <returns>The key set, or null when the body is not a JWK Set with at least one key.</returns>
        public static WebBotAuthKeySet? Parse(string agent, byte[] body)
        {
            try
            {
                using JsonDocument document = JsonDocument.Parse(body, DocumentOptions);
                JsonElement keysElement;
                if (!document.RootElement.TryGetProperty("keys", out keysElement) || keysElement.ValueKind != JsonValueKind.Array)
                {
                    return null;
                }
                List<WebBotAuthKey> keys = new List<WebBotAuthKey>();
                foreach (JsonElement element in keysElement.EnumerateArray())
                {
                    WebBotAuthKey? key = WebBotAuthKey.FromJson(element);
                    if (key != null)
                    {
                        keys.Add(key);
                    }
                }
                return keys.Count == 0 ? null : new WebBotAuthKeySet(agent, keys);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private void Remember(string agent, WebBotAuthKeySet keys, DateTimeOffset now)
        {
            if (_cache.Count >= _options.MaxCachedDirectories && !_cache.ContainsKey(agent))
            {
                string? oldest = null;
                DateTimeOffset oldestExpiry = DateTimeOffset.MaxValue;
                foreach (KeyValuePair<string, CacheEntry> entry in _cache)
                {
                    if (entry.Value.expires < oldestExpiry)
                    {
                        oldestExpiry = entry.Value.expires;
                        oldest = entry.Key;
                    }
                }
                if (oldest != null)
                {
                    CacheEntry removed;
                    _cache.TryRemove(oldest, out removed!);
                }
                if (_cache.Count >= _options.MaxCachedDirectories)
                {
                    return;
                }
            }
            _cache[agent] = new CacheEntry(now + _options.KeyDirectoryCacheFor, keys);
        }

        private static async Task<byte[]> ReadBoundedAsync(Stream stream, int limit, CancellationToken cancellationToken)
        {
            using MemoryStream buffer = new MemoryStream();
            byte[] chunk = new byte[8192];
            int read;
            while ((read = await stream.ReadAsync(chunk.AsMemory(0, chunk.Length), cancellationToken).ConfigureAwait(false)) > 0)
            {
                if (buffer.Length + read > limit)
                {
                    throw new InvalidOperationException("The key directory is larger than " + limit + " bytes.");
                }
                buffer.Write(chunk, 0, read);
            }
            return buffer.ToArray();
        }
    }
}
