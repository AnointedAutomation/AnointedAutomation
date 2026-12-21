// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Optimization.Logging;
using AnointedAutomation.Shared;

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
        /// <param name="identity">The optional key id and algorithm.</param>
        public WebBotAuthKey(string kty, string? crv, string? x, string? y, string? n, string? e, WebBotKeyIdentity identity)
        {
            Kty = kty;
            Crv = crv;
            X = x;
            Y = y;
            N = n;
            E = e;
            Kid = identity.Kid;
            Alg = identity.Alg;
        }

        /// <summary>The algorithm the directory says this key uses, when it says.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public string? Alg { get; }

        /// <summary>The curve for EC and OKP keys.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string? Crv { get; }

        /// <summary>The RSA exponent, base64url.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public string? E { get; }

        /// <summary>The key id.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public string? Kid { get; }

        /// <summary>The key type: EC, RSA or OKP.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Kty { get; }

        /// <summary>The RSA modulus, base64url.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string? N { get; }

        /// <summary>The X coordinate (EC) or public key (OKP), base64url.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string? X { get; }

        /// <summary>The Y coordinate for EC keys, base64url.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string? Y { get; }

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
            if (kty == null || kty.Length == 0)
            {
                return null;
            }
            return new WebBotAuthKey(
                kty,
                ReadString(json, "crv"),
                ReadString(json, "x"),
                ReadString(json, "y"),
                ReadString(json, "n"),
                ReadString(json, "e"),
                new WebBotKeyIdentity(ReadString(json, "kid"), ReadString(json, "alg")));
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
            if (agent == null)
            {
                throw new ArgumentNullException(nameof(agent));
            }
            if (keys == null)
            {
                throw new ArgumentNullException(nameof(keys));
            }
            Agent = agent;
            Keys = keys;
        }

        /// <summary>The agent origin the keys were fetched from.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Agent { get; }

        /// <summary>The published keys.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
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
    /// JWK Set and caches it for <see cref="WebBotAuthOptions.KeyDirectoryCacheFor"/>. The origin is validated
    /// before the request: only an https origin, with a public literal address or public resolved addresses, is
    /// fetched. Redirects are refused, the body is read as a stream up to the limit, and a failure is cached briefly
    /// so one dead agent cannot make every request wait for its timeout.
    /// </summary>
    public sealed class HttpWebBotAuthKeyDirectoryClient : IWebBotAuthKeyDirectoryClient
    {
        private const string DirectoryPrefix = "The key directory at ";
        private static readonly JsonDocumentOptions DocumentOptions = new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip };

        private static readonly TimeSpan FailureCacheFor = TimeSpan.FromSeconds(30);
        private readonly ConcurrentDictionary<string, CacheEntry> _cache = new ConcurrentDictionary<string, CacheEntry>(StringComparer.Ordinal);
        private readonly Func<DateTimeOffset> _clock;
        private readonly ConcurrentDictionary<string, DateTimeOffset> _failures = new ConcurrentDictionary<string, DateTimeOffset>(StringComparer.Ordinal);
        private readonly HttpClient _http;
        private readonly ConcurrentDictionary<string, Task<WebBotAuthKeySet?>> _inflight = new ConcurrentDictionary<string, Task<WebBotAuthKeySet?>>(StringComparer.Ordinal);
        private readonly WebBotAuthOptions _options;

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
            if (http == null)
            {
                throw new ArgumentNullException(nameof(http));
            }
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }
            if (clock == null)
            {
                throw new ArgumentNullException(nameof(clock));
            }
            _http = http;
            _options = options;
            _clock = clock;
            _options.Validate();
        }

        /// <summary>The most directories cached; exposed for tests and metrics.</summary>
        public int CacheCount
        {
            get { return _cache.Count; }
        }

        /// <summary>The reason the last fetch failed, or null after a success.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string? LastFailure { get; private set; }

        /// <summary>
        /// Creates the HttpClient the default registration uses: no automatic redirects, and a connect callback that
        /// resolves the origin, refuses private or unresolvable addresses, and connects to the address it validated.
        /// </summary>
        /// <param name="options">The options.</param>
        /// <returns>The client; the caller owns it.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="options"/> is null.</exception>
        public static HttpClient CreateHttpClient(WebBotAuthOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }
            SocketsHttpHandler handler = HostGuard.CreateHandler(options.AllowPrivateHosts, options.ResolveHost, IPBlacklistMiddleware.AddLog);
            return new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(10) };
        }

        /// <inheritdoc />
        public async Task<WebBotAuthKeySet?> GetAsync(string agent, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(agent))
            {
                throw new ArgumentException("An agent origin is required.", nameof(agent));
            }
            DateTimeOffset now = _clock();
            CacheEntry? cached;
            if (_cache.TryGetValue(agent, out cached) && cached.expires > now)
            {
                return cached.KeySet;
            }
            DateTimeOffset retryAfter;
            if (_failures.TryGetValue(agent, out retryAfter) && retryAfter > now)
            {
                return null;
            }

            Task<WebBotAuthKeySet?> fetch = _inflight.GetOrAdd(agent, key => FetchAsync(key));
            try
            {
                return await fetch.WaitAsync(cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                if (fetch.IsCompleted)
                {
                    Task<WebBotAuthKeySet?>? removed;
                    _inflight.TryRemove(agent, out removed);
                }
            }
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
            catch (JsonException ex)
            {
                IPBlacklistMiddleware.AddLog(LogMessage.Warning("The Web Bot Auth key directory from " + agent + " is not valid JSON.", ex));
                return null;
            }
        }

        private async Task<WebBotAuthKeySet?> FetchAsync(string agent)
        {
            DateTimeOffset now = _clock();
            CacheEntry? cached;
            if (_cache.TryGetValue(agent, out cached) && cached.expires > now)
            {
                return cached.KeySet;
            }
            DateTimeOffset retryAfter;
            if (_failures.TryGetValue(agent, out retryAfter) && retryAfter > now)
            {
                return null;
            }
            try
            {
                WebBotAuthKeySet? keys = await FetchCoreAsync(agent, now).ConfigureAwait(false);
                if (keys == null)
                {
                    RememberFailure(agent, now);
                    return null;
                }
                LastFailure = null;
                return keys;
            }
            catch (Exception ex) when (ExceptionPolicy.CanRecover(ex))
            {
                RememberFailure(agent, now);
                LastFailure = DirectoryPrefix + agent + " could not be read: " + ex.Message;
                IPBlacklistMiddleware.AddLog(LogMessage.Warning("Web Bot Auth key directory " + agent + " could not be read.", ex));
                return null;
            }
        }

        private async Task<WebBotAuthKeySet?> FetchCoreAsync(string agent, DateTimeOffset now)
        {
            Uri? origin;
            if (!TryValidateAgent(agent, out origin))
            {
                LastFailure = "The Signature-Agent origin " + agent + " is not a public https origin.";
                IPBlacklistMiddleware.AddLog(LogMessage.Warning("Web Bot Auth refused the Signature-Agent origin " + agent + " because it is not a public https origin."));
                return null;
            }

            // Throws when the origin is private or does not resolve; FetchAsync logs it and caches the failure.
            await HostGuard.ResolveAsync(origin.DnsSafeHost.Trim('[', ']'), _options.AllowPrivateHosts, _options.ResolveHost, CancellationToken.None).ConfigureAwait(false);

            string path = _options.KeyDirectoryPath;
            string url = origin.GetLeftPart(UriPartial.Authority) + path;
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Accept.ParseAdd("application/json");
            using HttpResponseMessage response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, CancellationToken.None).ConfigureAwait(false);
            if (IsRedirect((int)response.StatusCode))
            {
                LastFailure = DirectoryPrefix + url + " answered a redirect, which is not followed.";
                return null;
            }
            if (!response.IsSuccessStatusCode)
            {
                LastFailure = DirectoryPrefix + url + " answered " + (int)response.StatusCode + ".";
                return null;
            }
            Uri? finalUri = response.RequestMessage == null ? null : response.RequestMessage.RequestUri;
            if (finalUri == null || !SameOriginAndPath(finalUri, origin, path))
            {
                LastFailure = DirectoryPrefix + url + " was served from another origin or path.";
                return null;
            }
            using Stream stream = await response.Content.ReadAsStreamAsync(CancellationToken.None).ConfigureAwait(false);
            byte[] body = await ReadBoundedAsync(stream, _options.MaxKeyDirectoryBytes, CancellationToken.None).ConfigureAwait(false);
            WebBotAuthKeySet? keys = Parse(agent, body);
            if (keys == null)
            {
                LastFailure = DirectoryPrefix + url + " is not a JWK Set with at least one usable key.";
                return null;
            }
            Remember(agent, keys, now);
            return keys;
        }

        private bool IsAllowedOrigin(Uri parsed)
        {
            bool https = string.Equals(parsed.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal);
            bool http = string.Equals(parsed.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal);
            if (!https && (!http || _options.RequireHttps))
            {
                return false;
            }
            if (parsed.UserInfo.Length != 0 || parsed.Query.Length != 0 || parsed.Fragment.Length != 0 || !string.Equals(parsed.AbsolutePath, "/", StringComparison.Ordinal))
            {
                return false;
            }
            return true;
        }

        private static bool IsRedirect(int statusCode)
        {
            return statusCode == 301 || statusCode == 302 || statusCode == 303 || statusCode == 307 || statusCode == 308;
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
                await buffer.WriteAsync(chunk.AsMemory(0, read), CancellationToken.None).ConfigureAwait(false);
            }
            return buffer.ToArray();
        }

        private void Remember(string agent, WebBotAuthKeySet keys, DateTimeOffset now)
        {
            DateTimeOffset ignored;
            _failures.TryRemove(agent, out ignored);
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
                    CacheEntry? removed;
                    _cache.TryRemove(oldest, out removed);
                }
                if (_cache.Count >= _options.MaxCachedDirectories)
                {
                    return;
                }
            }
            _cache[agent] = new CacheEntry(now + _options.KeyDirectoryCacheFor, keys);
        }

        private void RememberFailure(string agent, DateTimeOffset now)
        {
            if (_failures.Count >= _options.MaxCachedDirectories && !_failures.ContainsKey(agent))
            {
                foreach (KeyValuePair<string, DateTimeOffset> entry in _failures)
                {
                    if (entry.Value <= now)
                    {
                        DateTimeOffset removed;
                        _failures.TryRemove(entry.Key, out removed);
                    }
                }
                if (_failures.Count >= _options.MaxCachedDirectories)
                {
                    return;
                }
            }
            _failures[agent] = now + FailureCacheFor;
        }

        private static bool SameOriginAndPath(Uri finalUri, Uri origin, string path)
        {
            return string.Equals(finalUri.Scheme, origin.Scheme, StringComparison.OrdinalIgnoreCase)
                && string.Equals(finalUri.Host, origin.Host, StringComparison.OrdinalIgnoreCase)
                && finalUri.Port == origin.Port
                && string.Equals(finalUri.AbsolutePath, path, StringComparison.Ordinal);
        }

        private bool TryValidateAgent(string agent, [NotNullWhen(true)] out Uri? origin)
        {
            origin = null;
            Uri? parsed;
            if (!Uri.TryCreate(agent, UriKind.Absolute, out parsed))
            {
                return false;
            }
            if (!IsAllowedOrigin(parsed))
            {
                return false;
            }
            string host = parsed.DnsSafeHost.Trim('[', ']');
            if (host.Length == 0 || (!_options.AllowPrivateHosts && HostGuard.IsBlockedHostName(host)))
            {
                return false;
            }
            IPAddress? literal;
            if (IPAddress.TryParse(host, out literal) && !_options.AllowPrivateHosts && HostGuard.IsBlockedAddress(literal))
            {
                return false;
            }
            origin = parsed;
            return true;
        }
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
    }
}
