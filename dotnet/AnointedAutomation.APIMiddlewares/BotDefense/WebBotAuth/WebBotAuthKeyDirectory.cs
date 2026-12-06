// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Optimization.Logging;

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
    /// JWK Set and caches it for <see cref="WebBotAuthOptions.KeyDirectoryCacheFor"/>. The origin is validated
    /// before the request: only an https origin, with a public literal address or public resolved addresses, is
    /// fetched. Redirects are refused, the body is read as a stream up to the limit, and a failure is cached briefly
    /// so one dead agent cannot make every request wait for its timeout.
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

        private static readonly TimeSpan FailureCacheFor = TimeSpan.FromSeconds(30);
        private static readonly JsonDocumentOptions DocumentOptions = new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip };
        private readonly HttpClient _http;
        private readonly WebBotAuthOptions _options;
        private readonly Func<DateTimeOffset> _clock;
        private readonly ConcurrentDictionary<string, CacheEntry> _cache = new ConcurrentDictionary<string, CacheEntry>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, DateTimeOffset> _failures = new ConcurrentDictionary<string, DateTimeOffset>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, Task<WebBotAuthKeySet?>> _inflight = new ConcurrentDictionary<string, Task<WebBotAuthKeySet?>>(StringComparer.Ordinal);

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
            SocketsHttpHandler handler = new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                ConnectCallback = async (context, cancellationToken) =>
                {
                    IReadOnlyList<IPAddress> addresses = await ResolveGuardedAsync(context.DnsEndPoint.Host, options, cancellationToken).ConfigureAwait(false);
                    Exception? last = null;
                    for (int i = 0; i < addresses.Count; i++)
                    {
                        Socket socket = new Socket(addresses[i].AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                        try
                        {
                            await socket.ConnectAsync(new IPEndPoint(addresses[i], context.DnsEndPoint.Port), cancellationToken).ConfigureAwait(false);
                            return new NetworkStream(socket, ownsSocket: true);
                        }
                        catch (OperationCanceledException)
                        {
                            socket.Dispose();
                            throw;
                        }
                        catch (SocketException ex)
                        {
                            socket.Dispose();
                            last = ex;
                        }
                    }
                    throw new HttpRequestException("No validated address for " + context.DnsEndPoint.Host + " could be reached.", last);
                }
            };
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
            CacheEntry cached;
            if (_cache.TryGetValue(agent, out cached!) && cached.expires > now)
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
                    Task<WebBotAuthKeySet?> removed;
                    _inflight.TryRemove(agent, out removed!);
                }
            }
        }

        private async Task<WebBotAuthKeySet?> FetchAsync(string agent)
        {
            DateTimeOffset now = _clock();
            CacheEntry cached;
            if (_cache.TryGetValue(agent, out cached!) && cached.expires > now)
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
            catch (Exception ex)
            {
                RememberFailure(agent, now);
                LastFailure = "The key directory at " + agent + " could not be read: " + ex.Message;
                IPBlacklistMiddleware.AddLog(LogMessage.Warning("Web Bot Auth key directory " + agent + " could not be read.", ex));
                return null;
            }
        }

        private async Task<WebBotAuthKeySet?> FetchCoreAsync(string agent, DateTimeOffset now)
        {
            Uri origin;
            if (!TryValidateAgent(agent, out origin))
            {
                LastFailure = "The Signature-Agent origin " + agent + " is not a public https origin.";
                IPBlacklistMiddleware.AddLog(LogMessage.Warning("Web Bot Auth refused the Signature-Agent origin " + agent + " because it is not a public https origin."));
                return null;
            }

            IReadOnlyList<IPAddress> addresses = await ResolveGuardedAsync(origin.DnsSafeHost.Trim('[', ']'), _options, CancellationToken.None).ConfigureAwait(false);
            if (addresses.Count == 0)
            {
                LastFailure = "The Signature-Agent origin " + agent + " did not resolve.";
                return null;
            }

            string path = _options.KeyDirectoryPath;
            string url = origin.GetLeftPart(UriPartial.Authority) + path;
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Accept.ParseAdd("application/json");
            using HttpResponseMessage response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, CancellationToken.None).ConfigureAwait(false);
            if (IsRedirect((int)response.StatusCode))
            {
                LastFailure = "The key directory at " + url + " answered a redirect, which is not followed.";
                return null;
            }
            if (!response.IsSuccessStatusCode)
            {
                LastFailure = "The key directory at " + url + " answered " + (int)response.StatusCode + ".";
                return null;
            }
            Uri? finalUri = response.RequestMessage == null ? null : response.RequestMessage.RequestUri;
            if (finalUri == null || !SameOriginAndPath(finalUri, origin, path))
            {
                LastFailure = "The key directory at " + url + " was served from another origin or path.";
                return null;
            }
            using Stream stream = await response.Content.ReadAsStreamAsync(CancellationToken.None).ConfigureAwait(false);
            byte[] body = await ReadBoundedAsync(stream, _options.MaxKeyDirectoryBytes, CancellationToken.None).ConfigureAwait(false);
            WebBotAuthKeySet? keys = Parse(agent, body);
            if (keys == null)
            {
                LastFailure = "The key directory at " + url + " is not a JWK Set with at least one usable key.";
                return null;
            }
            Remember(agent, keys, now);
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
            catch (JsonException ex)
            {
                IPBlacklistMiddleware.AddLog(LogMessage.Warning("The Web Bot Auth key directory from " + agent + " is not valid JSON.", ex));
                return null;
            }
        }

        private bool TryValidateAgent(string agent, out Uri origin)
        {
            origin = null!;
            Uri? parsed;
            if (!Uri.TryCreate(agent, UriKind.Absolute, out parsed))
            {
                return false;
            }
            if (parsed.Scheme != Uri.UriSchemeHttps && (parsed.Scheme != Uri.UriSchemeHttp || _options.RequireHttps))
            {
                return false;
            }
            if (parsed.UserInfo.Length != 0 || parsed.Query.Length != 0 || parsed.Fragment.Length != 0 || !string.Equals(parsed.AbsolutePath, "/", StringComparison.Ordinal))
            {
                return false;
            }
            string host = parsed.DnsSafeHost.Trim('[', ']');
            if (host.Length == 0 || IsBlockedHostName(host))
            {
                return false;
            }
            IPAddress? literal;
            if (IPAddress.TryParse(host, out literal) && !_options.AllowPrivateHosts && IsBlockedAddress(literal))
            {
                return false;
            }
            origin = parsed;
            return true;
        }

        private static bool SameOriginAndPath(Uri finalUri, Uri origin, string path)
        {
            return string.Equals(finalUri.Scheme, origin.Scheme, StringComparison.OrdinalIgnoreCase)
                && string.Equals(finalUri.Host, origin.Host, StringComparison.OrdinalIgnoreCase)
                && finalUri.Port == origin.Port
                && string.Equals(finalUri.AbsolutePath, path, StringComparison.Ordinal);
        }

        private static bool IsRedirect(int statusCode)
        {
            return statusCode == 301 || statusCode == 302 || statusCode == 303 || statusCode == 307 || statusCode == 308;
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

        /// <summary>
        /// Resolves a host and refuses the answer when any address is not public. A resolver failure is a refusal,
        /// never a pass. The connect callback calls this again, so a name that rebinds between the pre-check and the
        /// connection still cannot reach a private address.
        /// </summary>
        /// <param name="host">The host name or literal address.</param>
        /// <param name="options">The options, including the resolver and AllowPrivateHosts.</param>
        /// <param name="cancellationToken">Cancellation.</param>
        /// <returns>The addresses that may be connected to.</returns>
        /// <exception cref="HttpRequestException">The host is private, unresolvable or has no addresses.</exception>
        internal static async Task<IReadOnlyList<IPAddress>> ResolveGuardedAsync(string host, WebBotAuthOptions options, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(host))
            {
                throw new HttpRequestException("The host is empty.");
            }
            IPAddress? literal;
            if (IPAddress.TryParse(host.Trim('[', ']'), out literal))
            {
                if (!options.AllowPrivateHosts && IsBlockedAddress(literal))
                {
                    throw new HttpRequestException("The host " + host + " is not a public address.");
                }
                return new IPAddress[] { literal };
            }
            if (!options.AllowPrivateHosts && IsBlockedHostName(host))
            {
                throw new HttpRequestException("The host " + host + " is not a public host name.");
            }
            IReadOnlyList<IPAddress> addresses;
            try
            {
                addresses = options.ResolveHost != null
                    ? await options.ResolveHost(host, cancellationToken).ConfigureAwait(false)
                    : await Dns.GetHostAddressesAsync(host, cancellationToken).ConfigureAwait(false);
            }
            catch (SocketException ex)
            {
                throw new HttpRequestException("The host " + host + " could not be resolved.", ex);
            }
            catch (ArgumentException ex)
            {
                throw new HttpRequestException("The host " + host + " could not be resolved.", ex);
            }
            if (addresses == null || addresses.Count == 0)
            {
                throw new HttpRequestException("The host " + host + " did not resolve to an address.");
            }
            if (!options.AllowPrivateHosts)
            {
                for (int i = 0; i < addresses.Count; i++)
                {
                    if (IsBlockedAddress(addresses[i]))
                    {
                        throw new HttpRequestException("The host " + host + " resolves to a non-public address.");
                    }
                }
            }
            return addresses;
        }

        /// <summary>True for loopback, private, link-local, multicast and other addresses a fetch must not reach.</summary>
        /// <param name="address">The address to classify.</param>
        /// <returns>True when the address is not a public internet address.</returns>
        internal static bool IsBlockedAddress(IPAddress address)
        {
            if (address.IsIPv4MappedToIPv6)
            {
                address = address.MapToIPv4();
            }
            if (address.AddressFamily == AddressFamily.InterNetwork)
            {
                byte[] octets = address.GetAddressBytes();
                return octets[0] == 0
                    || octets[0] == 10
                    || octets[0] == 127
                    || (octets[0] == 100 && (octets[1] & 0xC0) == 64)
                    || (octets[0] == 169 && octets[1] == 254)
                    || (octets[0] == 172 && (octets[1] & 0xF0) == 16)
                    || (octets[0] == 192 && octets[1] == 168)
                    || (octets[0] == 192 && octets[1] == 0 && (octets[2] == 0 || octets[2] == 2))
                    || (octets[0] == 198 && (octets[1] & 0xFE) == 18)
                    || (octets[0] == 198 && octets[1] == 51 && octets[2] == 100)
                    || (octets[0] == 203 && octets[1] == 0 && octets[2] == 113)
                    || octets[0] >= 224;
            }
            if (address.AddressFamily == AddressFamily.InterNetworkV6)
            {
                byte[] groups = address.GetAddressBytes();
                if (groups[0] == 0 && groups[1] == 0x64 && groups[2] == 0xFF && groups[3] == 0x9B && OnlyZeros(groups, 4, 12))
                {
                    return IsBlockedAddress(new IPAddress(new byte[] { groups[12], groups[13], groups[14], groups[15] }));
                }
                if (groups[0] == 0x20 && groups[1] == 0x02)
                {
                    return IsBlockedAddress(new IPAddress(new byte[] { groups[2], groups[3], groups[4], groups[5] }));
                }
                if (OnlyZeros(groups, 0, 12))
                {
                    return true;
                }
                if (address.Equals(IPAddress.IPv6Loopback) || address.Equals(IPAddress.IPv6Any))
                {
                    return true;
                }
                return (groups[0] & 0xFE) == 0xFC
                    || (groups[0] == 0xFE && (groups[1] & 0xC0) == 0x80)
                    || (groups[0] == 0xFE && (groups[1] & 0xC0) == 0xC0)
                    || groups[0] == 0xFF;
            }
            return true;
        }

        private static bool OnlyZeros(byte[] bytes, int start, int end)
        {
            for (int i = start; i < end; i++)
            {
                if (bytes[i] != 0)
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>True for names that never identify a public site.</summary>
        internal static bool IsBlockedHostName(string host)
        {
            string name = host.TrimEnd('.').ToLowerInvariant();
            if (name.Length == 0)
            {
                return true;
            }
            if (string.Equals(name, "localhost", StringComparison.Ordinal) || string.Equals(name, "localhost.localdomain", StringComparison.Ordinal) || string.Equals(name, "ip6-localhost", StringComparison.Ordinal) || string.Equals(name, "ip6-loopback", StringComparison.Ordinal) || string.Equals(name, "metadata", StringComparison.Ordinal))
            {
                return true;
            }
            return name.EndsWith(".localhost", StringComparison.Ordinal)
                || name.EndsWith(".local", StringComparison.Ordinal)
                || name.EndsWith(".localdomain", StringComparison.Ordinal)
                || name.EndsWith(".internal", StringComparison.Ordinal)
                || name.EndsWith(".home.arpa", StringComparison.Ordinal)
                || name.EndsWith(".lan", StringComparison.Ordinal);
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
