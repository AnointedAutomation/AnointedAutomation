// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL
{
    /// <summary>Retry policy for REST/JSON requests.</summary>
    public sealed class RestJsonRetryPolicy
    {
        /// <summary>Creates a retry policy.</summary>
        /// <param name="maxRetries">Maximum retries after the first attempt (0 to 10).</param>
        /// <param name="baseDelay">Base delay for exponential backoff.</param>
        /// <param name="maxDelay">Maximum backoff delay.</param>
        public RestJsonRetryPolicy(int maxRetries, TimeSpan baseDelay, TimeSpan maxDelay)
        {
            if (maxRetries < 0 || maxRetries > 10) { throw new ArgumentOutOfRangeException(nameof(maxRetries), "Max retries must be from 0 to 10."); }
            if (baseDelay < TimeSpan.Zero) { throw new ArgumentOutOfRangeException(nameof(baseDelay), "Base delay must not be negative."); }
            if (maxDelay < baseDelay) { throw new ArgumentOutOfRangeException(nameof(maxDelay), "Max delay must be at least the base delay."); }
            MaxRetries = maxRetries;
            BaseDelay = baseDelay;
            MaxDelay = maxDelay;
        }

        /// <summary>Gets the base delay.</summary>
        public TimeSpan BaseDelay { get; }
        /// <summary>Gets the maximum delay.</summary>
        public TimeSpan MaxDelay { get; }
        /// <summary>Gets the maximum retry count.</summary>
        public int MaxRetries { get; }
    }

    /// <summary>Bounded request quota: at most a fixed number of requests per window.</summary>
    public sealed class RestJsonRateQuota
    {
        /// <summary>Creates a quota.</summary>
        /// <param name="maxRequestsPerWindow">Maximum requests in one window (1 or greater).</param>
        /// <param name="window">The quota window.</param>
        public RestJsonRateQuota(int maxRequestsPerWindow, TimeSpan window)
        {
            if (maxRequestsPerWindow < 1) { throw new ArgumentOutOfRangeException(nameof(maxRequestsPerWindow), "Max requests per window must be 1 or greater."); }
            if (window <= TimeSpan.Zero) { throw new ArgumentOutOfRangeException(nameof(window), "The quota window must be positive."); }
            MaxRequestsPerWindow = maxRequestsPerWindow;
            Window = window;
        }

        /// <summary>Gets the maximum requests per window.</summary>
        public int MaxRequestsPerWindow { get; }
        /// <summary>Gets the window.</summary>
        public TimeSpan Window { get; }
    }

    /// <summary>Explicit bounds for a REST/JSON read or write run.</summary>
    public sealed class RestJsonLimits
    {
        /// <summary>Creates limits.</summary>
        /// <param name="maxPages">Maximum pages fetched (1 to 100000).</param>
        /// <param name="maxRows">Maximum rows yielded (1 to 100000000).</param>
        /// <param name="maxResponseBytes">Maximum total response bytes read (1 to 1073741824).</param>
        /// <param name="requestTimeout">Timeout for one request including body read.</param>
        /// <param name="retry">Retry policy.</param>
        /// <param name="quota">Rate quota.</param>
        public RestJsonLimits(int maxPages, int maxRows, long maxResponseBytes, TimeSpan requestTimeout, RestJsonRetryPolicy retry, RestJsonRateQuota quota)
        {
            if (maxPages < 1 || maxPages > 100000) { throw new ArgumentOutOfRangeException(nameof(maxPages), "Max pages must be from 1 to 100000."); }
            if (maxRows < 1 || maxRows > 100000000) { throw new ArgumentOutOfRangeException(nameof(maxRows), "Max rows must be from 1 to 100000000."); }
            if (maxResponseBytes < 1 || maxResponseBytes > 1073741824L) { throw new ArgumentOutOfRangeException(nameof(maxResponseBytes), "Max response bytes must be from 1 to 1073741824."); }
            if (requestTimeout <= TimeSpan.Zero) { throw new ArgumentOutOfRangeException(nameof(requestTimeout), "Request timeout must be positive."); }
            if (retry == null) { throw new ArgumentNullException(nameof(retry)); }
            if (quota == null) { throw new ArgumentNullException(nameof(quota)); }
            MaxPages = maxPages;
            MaxRows = maxRows;
            MaxResponseBytes = maxResponseBytes;
            RequestTimeout = requestTimeout;
            Retry = retry;
            Quota = quota;
        }

        /// <summary>Gets maximum pages.</summary>
        public int MaxPages { get; }
        /// <summary>Gets maximum rows.</summary>
        public int MaxRows { get; }
        /// <summary>Gets maximum total response bytes.</summary>
        public long MaxResponseBytes { get; }
        /// <summary>Gets the rate quota.</summary>
        public RestJsonRateQuota Quota { get; }
        /// <summary>Gets the request timeout.</summary>
        public TimeSpan RequestTimeout { get; }
        /// <summary>Gets the retry policy.</summary>
        public RestJsonRetryPolicy Retry { get; }
    }

    /// <summary>Injectable transport hooks for deterministic tests and custom DNS resolution.</summary>
    public sealed class RestJsonTransportOptions
    {
        /// <summary>Creates transport options.</summary>
        /// <param name="allowPrivateHosts">When true, private/loopback addresses are allowed. False is the secure default.</param>
        /// <param name="resolveHost">DNS resolver for egress validation.</param>
        /// <param name="delayAsync">Async delay used for retries and quota waits.</param>
        /// <param name="timeProvider">Clock used for quota windows, Retry-After dates and approval timestamps.</param>
        public RestJsonTransportOptions(bool allowPrivateHosts, Func<string, CancellationToken, Task<IReadOnlyList<IPAddress>>> resolveHost, Func<TimeSpan, CancellationToken, Task> delayAsync, TimeProvider timeProvider)
        {
            if (resolveHost == null) { throw new ArgumentNullException(nameof(resolveHost)); }
            if (delayAsync == null) { throw new ArgumentNullException(nameof(delayAsync)); }
            if (timeProvider == null) { throw new ArgumentNullException(nameof(timeProvider)); }
            AllowPrivateHosts = allowPrivateHosts;
            ResolveHost = resolveHost;
            DelayAsync = delayAsync;
            TimeProvider = timeProvider;
        }

        /// <summary>Gets whether private hosts are allowed.</summary>
        public bool AllowPrivateHosts { get; }
        /// <summary>Gets the delay function.</summary>
        public Func<TimeSpan, CancellationToken, Task> DelayAsync { get; }
        /// <summary>Gets the DNS resolver.</summary>
        public Func<string, CancellationToken, Task<IReadOnlyList<IPAddress>>> ResolveHost { get; }
        /// <summary>Gets the clock.</summary>
        public TimeProvider TimeProvider { get; }
    }

    /// <summary>Typed safe error for REST/JSON connector failures. Messages never contain secrets or response bodies.</summary>
    public sealed class RestJsonException : Exception
    {
        /// <summary>Creates the exception.</summary>
        /// <param name="code">Stable machine-readable error code.</param>
        /// <param name="message">Safe message with no secret or raw record value.</param>
        public RestJsonException(string code, string message)
            : base(message)
        {
            if (string.IsNullOrWhiteSpace(code)) { throw new ArgumentException("The error code must not be empty.", nameof(code)); }
            if (string.IsNullOrWhiteSpace(message)) { throw new ArgumentException("The message must not be empty.", nameof(message)); }
            Code = code;
        }

        /// <summary>Creates the exception with an inner exception.</summary>
        /// <param name="code">Stable machine-readable error code.</param>
        /// <param name="message">Safe message with no secret or raw record value.</param>
        /// <param name="innerException">Inner cause.</param>
        public RestJsonException(string code, string message, Exception innerException)
            : base(message, innerException)
        {
            if (string.IsNullOrWhiteSpace(code)) { throw new ArgumentException("The error code must not be empty.", nameof(code)); }
            if (string.IsNullOrWhiteSpace(message)) { throw new ArgumentException("The message must not be empty.", nameof(message)); }
            if (innerException == null) { throw new ArgumentNullException(nameof(innerException)); }
            Code = code;
        }

        /// <summary>Gets the stable error code.</summary>
        public string Code { get; }
    }

    /// <summary>Read accounting snapshot for a REST/JSON source run.</summary>
    public sealed class RestJsonReadStats
    {
        /// <summary>Creates a stats snapshot.</summary>
        public RestJsonReadStats(int pagesFetched, int rowsYielded, long bytesReceived, int duplicatesSkipped, int retries, int authRefreshes)
        {
            PagesFetched = pagesFetched;
            RowsYielded = rowsYielded;
            BytesReceived = bytesReceived;
            DuplicatesSkipped = duplicatesSkipped;
            Retries = retries;
            AuthRefreshes = authRefreshes;
        }

        /// <summary>Gets the number of auth refreshes after a 401.</summary>
        public int AuthRefreshes { get; }
        /// <summary>Gets total response bytes received.</summary>
        public long BytesReceived { get; }
        /// <summary>Gets rows skipped because their stable id was already seen.</summary>
        public int DuplicatesSkipped { get; }
        /// <summary>Gets pages fetched.</summary>
        public int PagesFetched { get; }
        /// <summary>Gets retries performed.</summary>
        public int Retries { get; }
        /// <summary>Gets rows yielded.</summary>
        public int RowsYielded { get; }
    }

    /// <summary>Write accounting snapshot for a REST/JSON target run.</summary>
    public sealed class RestJsonWriteStats
    {
        /// <summary>Creates a stats snapshot.</summary>
        public RestJsonWriteStats(int requestsSent, int retries, int authRefreshes)
        {
            RequestsSent = requestsSent;
            Retries = retries;
            AuthRefreshes = authRefreshes;
        }

        /// <summary>Gets the number of auth refreshes after a 401.</summary>
        public int AuthRefreshes { get; }
        /// <summary>Gets requests sent.</summary>
        public int RequestsSent { get; }
        /// <summary>Gets retries performed.</summary>
        public int Retries { get; }
    }

    /// <summary>
    /// Egress validation for REST/JSON connectors: refuses redirects, cross-host next-links, unapproved
    /// paths and non-public IP addresses so the connector cannot become an SSRF proxy.
    /// </summary>
    public static class RestJsonEgressGuard
    {
        private const string HostPrefix = "The host '";
        private static readonly IPNetwork[] BlockedV4 =
        {
            IPNetwork.Parse("0.0.0.0/8"),
            IPNetwork.Parse("10.0.0.0/8"),
            IPNetwork.Parse("100.64.0.0/10"),
            IPNetwork.Parse("127.0.0.0/8"),
            IPNetwork.Parse("169.254.0.0/16"),
            IPNetwork.Parse("172.16.0.0/12"),
            IPNetwork.Parse("192.0.0.0/24"),
            IPNetwork.Parse("192.0.2.0/24"),
            IPNetwork.Parse("192.88.99.0/24"),
            IPNetwork.Parse("192.168.0.0/16"),
            IPNetwork.Parse("198.18.0.0/15"),
            IPNetwork.Parse("198.51.100.0/24"),
            IPNetwork.Parse("203.0.113.0/24"),
            IPNetwork.Parse("224.0.0.0/3"),
        };
        private static readonly IPNetwork[] BlockedV6 =
        {
            IPNetwork.Parse("::/96"),
            IPNetwork.Parse("64:ff9b:1::/48"),
            IPNetwork.Parse("100::/64"),
            IPNetwork.Parse("2001::/32"),
            IPNetwork.Parse("2001:db8::/32"),
            IPNetwork.Parse("fc00::/7"),
            IPNetwork.Parse("fe80::/9"),
            IPNetwork.Parse("ff00::/8"),
        };
        private static readonly HashSet<string> LocalNames = new HashSet<string>(StringComparer.Ordinal)
        {
            "localhost", "localhost.localdomain", "metadata", "ip6-localhost", "ip6-loopback"
        };
        private static readonly string[] LocalSuffixes =
        {
            ".localhost", ".local", ".localdomain", ".internal", ".home.arpa", ".lan"
        };
        private static readonly IPNetwork Nat64 = IPNetwork.Parse("64:ff9b::/96");
        private static readonly IPNetwork SixToFour = IPNetwork.Parse("2002::/16");

        /// <summary>True when the address is not a public internet address.</summary>
        /// <param name="address">The address to classify.</param>
        /// <returns>True when blocked.</returns>
        public static bool IsBlockedAddress(IPAddress address)
        {
            if (address == null) { throw new ArgumentNullException(nameof(address)); }
            IPAddress normalized = address;
            if (normalized.IsIPv4MappedToIPv6)
            {
                normalized = normalized.MapToIPv4();
            }

            if (normalized.AddressFamily == AddressFamily.InterNetwork)
            {
                return InAnyNetwork(normalized, BlockedV4);
            }

            if (normalized.AddressFamily != AddressFamily.InterNetworkV6)
            {
                return true;
            }

            if (Nat64.Contains(normalized))
            {
                return InAnyNetwork(new IPAddress(normalized.GetAddressBytes().AsSpan(12, 4)), BlockedV4);
            }

            if (SixToFour.Contains(normalized))
            {
                return InAnyNetwork(new IPAddress(normalized.GetAddressBytes().AsSpan(2, 4)), BlockedV4);
            }

            return InAnyNetwork(normalized, BlockedV6);
        }

        /// <summary>True for local names that never identify a public site.</summary>
        /// <param name="host">The host name.</param>
        /// <returns>True when local, internal, metadata or blank.</returns>
        public static bool IsBlockedHostName(string host)
        {
            if (host == null) { throw new ArgumentNullException(nameof(host)); }
            string name = host.TrimEnd('.').ToLowerInvariant();
            if (name.Length == 0 || LocalNames.Contains(name))
            {
                return true;
            }

            for (int i = 0; i < LocalSuffixes.Length; i++)
            {
                if (name.EndsWith(LocalSuffixes[i], StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Resolves a host and refuses it when any answer is not public. A resolver failure is a refusal.</summary>
        /// <param name="host">Host name or IP literal.</param>
        /// <param name="allowPrivateHosts">When true, non-public answers are allowed.</param>
        /// <param name="resolver">The resolver.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The validated addresses; never empty.</returns>
        public static async Task<IReadOnlyList<IPAddress>> ResolveAsync(string host, bool allowPrivateHosts, Func<string, CancellationToken, Task<IReadOnlyList<IPAddress>>> resolver, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(host)) { throw new RestJsonException("invalid-host", "The host is empty."); }
            if (resolver == null) { throw new ArgumentNullException(nameof(resolver)); }
            string trimmed = host.Trim('[', ']');
            if (IPAddress.TryParse(trimmed, out IPAddress? literal))
            {
                IPAddress literalAddress = literal;
                if (!allowPrivateHosts && IsBlockedAddress(literalAddress))
                {
                    throw new RestJsonException("blocked-egress", HostPrefix + host + "' is not a public address.");
                }

                return new IPAddress[] { literalAddress };
            }

            if (!allowPrivateHosts && IsBlockedHostName(trimmed))
            {
                throw new RestJsonException("blocked-egress", HostPrefix + host + "' is not a public host name.");
            }

            IReadOnlyList<IPAddress> addresses = await ResolveHostAsync(trimmed, resolver, cancellationToken).ConfigureAwait(false);
            ValidateResolvedAddresses(addresses, host, allowPrivateHosts);
            return addresses;
        }

        /// <summary>Validates that a candidate URL stays on the approved origin and under the approved path prefix.</summary>
        /// <param name="approvedBase">The approved base URL.</param>
        /// <param name="approvedPathPrefix">The approved absolute path prefix (without trailing slash).</param>
        /// <param name="candidate">The candidate URL.</param>
        public static void EnsureApprovedTarget(Uri approvedBase, string approvedPathPrefix, Uri candidate)
        {
            if (approvedBase == null) { throw new ArgumentNullException(nameof(approvedBase)); }
            if (string.IsNullOrWhiteSpace(approvedPathPrefix)) { throw new ArgumentException("The approved path prefix must not be empty.", nameof(approvedPathPrefix)); }
            if (candidate == null) { throw new ArgumentNullException(nameof(candidate)); }
            EnsureSameOrigin(approvedBase, candidate);
            EnsureApprovedPath(approvedPathPrefix, candidate);
        }

        private static void EnsureSameOrigin(Uri approvedBase, Uri candidate)
        {
            if (!candidate.IsAbsoluteUri)
            {
                throw new RestJsonException("unapproved-url", "The URL must be absolute.");
            }

            if (!string.Equals(candidate.Scheme, approvedBase.Scheme, StringComparison.OrdinalIgnoreCase))
            {
                throw new RestJsonException("unapproved-url", "The URL scheme is not approved.");
            }

            if (!string.Equals(candidate.Host, approvedBase.Host, StringComparison.OrdinalIgnoreCase)
                || candidate.Port != approvedBase.Port)
            {
                throw new RestJsonException("cross-host", "The URL host is not the approved host.");
            }

            if (candidate.UserInfo.Length > 0 || candidate.Fragment.Length > 0)
            {
                throw new RestJsonException("unapproved-url", "The URL must not contain credentials or a fragment.");
            }
        }

        private static void EnsureApprovedPath(string approvedPathPrefix, Uri candidate)
        {
            string normalizedPrefix = approvedPathPrefix.TrimEnd('/');
            string path = candidate.AbsolutePath;
            if (normalizedPrefix.Length == 0)
            {
                if (path.StartsWith("/", StringComparison.Ordinal)) { return; }
            }
            else if (string.Equals(path, normalizedPrefix, StringComparison.Ordinal)
                || path.StartsWith(normalizedPrefix + "/", StringComparison.Ordinal))
            {
                return;
            }

            throw new RestJsonException("unapproved-path", "The URL path is outside the approved base path.");
        }

        private static async Task<IReadOnlyList<IPAddress>> ResolveHostAsync(string host, Func<string, CancellationToken, Task<IReadOnlyList<IPAddress>>> resolver, CancellationToken cancellationToken)
        {
            IReadOnlyList<IPAddress>? addresses;
            try
            {
                addresses = await resolver(host, cancellationToken).ConfigureAwait(false);
            }
            catch (SocketException ex)
            {
                LogMessage.Warning("REST/JSON connector could not resolve host '" + host + "'.", ex);
                throw new RestJsonException("dns-failure", HostPrefix + host + "' could not be resolved.", ex);
            }

            if (addresses == null || addresses.Count == 0)
            {
                throw new RestJsonException("dns-failure", HostPrefix + host + "' did not resolve to an address.");
            }

            return addresses;
        }

        private static void ValidateResolvedAddresses(IReadOnlyList<IPAddress> addresses, string host, bool allowPrivateHosts)
        {
            if (allowPrivateHosts) { return; }
            for (int i = 0; i < addresses.Count; i++)
            {
                if (IsBlockedAddress(addresses[i]))
                {
                    throw new RestJsonException("blocked-egress", HostPrefix + host + "' resolves to a non-public address.");
                }
            }
        }

        private static bool InAnyNetwork(IPAddress address, IPNetwork[] networks)
        {
            for (int i = 0; i < networks.Length; i++)
            {
                if (networks[i].Contains(address)) { return true; }
            }

            return false;
        }
    }

    /// <summary>Response returned by the request executor.</summary>
    internal sealed class RestJsonResponse
    {
        public RestJsonResponse(int statusCode, byte[] body, Uri finalUri)
        {
            StatusCode = statusCode;
            Body = body;
            FinalUri = finalUri;
        }

        public byte[] Body { get; }
        public Uri FinalUri { get; }
        public int StatusCode { get; }
    }

    /// <summary>Status evaluation result for one read attempt.</summary>
    internal sealed class RestJsonAttemptDecision
    {
        public RestJsonException? Error { get; set; }
        public bool RefreshAuth { get; set; }
        public bool Retry { get; set; }
    }

    /// <summary>
    /// Shared bounded HTTP executor for the REST/JSON adapters. It enforces approved origin and path,
    /// public DNS egress, timeouts, response byte bounds, rate quota, retry/backoff, 401 refresh once,
    /// redirect refusal and safe error translation. It never logs or returns secrets or response bodies.
    /// </summary>
    internal sealed class RestJsonRequestExecutor
    {
        private readonly string approvedBasePath;
        private readonly ICredentialProvider credentialProvider;
        private readonly HttpClient httpClient;
        private readonly RestJsonLimits limits;
        private readonly RestJsonProfile profile;
        private readonly List<DateTimeOffset> requestTimes = new List<DateTimeOffset>();
        private readonly RestJsonTransportOptions transport;
        private int authRefreshes;
        private int retries;

        public RestJsonRequestExecutor(RestJsonProfile profile, RestJsonLimits limits, RestJsonTransportOptions transport, HttpClient httpClient, ICredentialProvider credentialProvider)
        {
            this.profile = profile;
            this.limits = limits;
            this.transport = transport;
            this.httpClient = httpClient;
            this.credentialProvider = credentialProvider;
            approvedBasePath = profile.BaseUrl.AbsolutePath.TrimEnd('/');
        }

        public int AuthRefreshes
        {
            get { return authRefreshes; }
        }

        public int Retries
        {
            get { return retries; }
        }

        public static string BuildApprovedPath(Uri baseUri, string relativePath)
        {
            return new Uri(baseUri, relativePath).AbsolutePath.TrimEnd('/');
        }

        public Uri BuildApprovedUri(string relativePath, IReadOnlyList<KeyValuePair<string, string>> query)
        {
            Uri baseUri = profile.BaseUrl;
            Uri endpoint = new Uri(baseUri, relativePath);
            RestJsonEgressGuard.EnsureApprovedTarget(baseUri, approvedBasePath, endpoint);
            if (query.Count == 0)
            {
                return endpoint;
            }

            StringBuilder sb = new StringBuilder(endpoint.AbsoluteUri);
            sb.Append('?');
            for (int i = 0; i < query.Count; i++)
            {
                if (i > 0) { sb.Append('&'); }
                sb.Append(Uri.EscapeDataString(query[i].Key));
                sb.Append('=');
                sb.Append(Uri.EscapeDataString(query[i].Value));
            }

            return new Uri(sb.ToString(), UriKind.Absolute);
        }

        public async Task<RestJsonResponse> SendReadAsync(HttpMethod method, Uri uri, long remainingBytes, CancellationToken cancellationToken)
        {
            EnsureApproved(uri);
            await EnsureEgressAsync(uri, cancellationToken).ConfigureAwait(false);
            string secret = await ResolveSecretAsync(cancellationToken).ConfigureAwait(false);
            int attempt = 0;
            int backoffAttempt = 0;
            bool authRefreshUsed = false;
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await WaitForQuotaAsync(cancellationToken).ConfigureAwait(false);
                using HttpRequestMessage request = CreateRequest(method, uri, secret, null);
                using HttpResponseMessage response = await SendOnceAsync(request, uri, cancellationToken).ConfigureAwait(false);
                int status = (int)response.StatusCode;
                RestJsonAttemptDecision decision = EvaluateReadStatus(status, authRefreshUsed);
                if (decision.Error != null)
                {
                    throw decision.Error;
                }

                if (decision.RefreshAuth)
                {
                    authRefreshUsed = true;
                    authRefreshes++;
                    secret = await ResolveSecretAsync(cancellationToken).ConfigureAwait(false);
                    continue;
                }

                if (decision.Retry)
                {
                    if (attempt >= limits.Retry.MaxRetries)
                    {
                        throw new RestJsonException("http-" + status.ToString(CultureInfo.InvariantCulture), "The server returned HTTP " + status.ToString(CultureInfo.InvariantCulture) + " after retries.");
                    }

                    TimeSpan delay = NextRetryDelay(status, response, ref backoffAttempt);
                    attempt++;
                    retries++;
                    await transport.DelayAsync(delay, cancellationToken).ConfigureAwait(false);
                    continue;
                }

                byte[] body = await ReadBoundedBodyAsync(response, remainingBytes, cancellationToken).ConfigureAwait(false);
                return new RestJsonResponse(status, body, uri);
            }
        }

        public async Task<RestJsonResponse> SendWriteAsync(HttpMethod method, Uri uri, string? jsonBody, string? idempotencyHeader, string? idempotencyValue, CancellationToken cancellationToken)
        {
            EnsureApproved(uri);
            await EnsureEgressAsync(uri, cancellationToken).ConfigureAwait(false);
            string secret = await ResolveSecretAsync(cancellationToken).ConfigureAwait(false);
            int attempt = 0;
            int backoffAttempt = 0;
            bool authRefreshUsed = false;
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await WaitForQuotaAsync(cancellationToken).ConfigureAwait(false);
                using HttpRequestMessage request = CreateRequest(method, uri, secret, jsonBody);
                if (idempotencyHeader != null && idempotencyValue != null)
                {
                    request.Headers.TryAddWithoutValidation(idempotencyHeader, idempotencyValue);
                }

                using HttpResponseMessage response = await SendOnceAsync(request, uri, cancellationToken).ConfigureAwait(false);
                int status = (int)response.StatusCode;
                if (status >= 300 && status < 400)
                {
                    return new RestJsonResponse(status, Array.Empty<byte>(), uri);
                }

                if (status == 401 && !authRefreshUsed)
                {
                    authRefreshUsed = true;
                    authRefreshes++;
                    secret = await ResolveSecretAsync(cancellationToken).ConfigureAwait(false);
                    continue;
                }

                if (status != 429 || attempt >= limits.Retry.MaxRetries)
                {
                    return new RestJsonResponse(status, Array.Empty<byte>(), uri);
                }

                TimeSpan delay = NextRetryDelay(status, response, ref backoffAttempt);
                attempt++;
                retries++;
                await transport.DelayAsync(delay, cancellationToken).ConfigureAwait(false);
            }
        }

        public async Task<string> ResolveSecretAsync(CancellationToken cancellationToken)
        {
            string secret;
            try
            {
                secret = await credentialProvider.ResolveAsync(profile.Auth.Credential!, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogMessage.Warning("REST/JSON credential resolution failed for provider '" + profile.Auth.Credential!.ProviderId + "'.", ex);
                throw new RestJsonException("credential-resolution-failed", "The credential could not be resolved for provider '" + profile.Auth.Credential.ProviderId + "'.");
            }

            if (string.IsNullOrWhiteSpace(secret))
            {
                throw new RestJsonException("credential-resolution-failed", "The resolved credential is empty.");
            }

            return secret;
        }

        public static JsonNode? Navigate(JsonNode? root, string path)
        {
            if (path.Length == 0) { return root; }
            string[] parts = path.Split('.');
            JsonNode? current = root;
            for (int i = 0; i < parts.Length; i++)
            {
                if (current is not JsonObject obj) { return null; }
                if (!obj.TryGetPropertyValue(parts[i], out JsonNode? next))
                {
                    next = obj.Where(prop => string.Equals(prop.Key, parts[i], StringComparison.Ordinal)).Select(prop => prop.Value).FirstOrDefault();
                    if (next == null) { return null; }
                }
                current = next;
            }

            return current;
        }

        private static RestJsonAttemptDecision EvaluateReadStatus(int status, bool authRefreshUsed)
        {
            RestJsonAttemptDecision decision = new RestJsonAttemptDecision();
            if (status >= 300 && status < 400)
            {
                decision.Error = new RestJsonException("redirect-blocked", "The server returned a redirect; redirects are not followed.");
                return decision;
            }

            if (status == 401 && !authRefreshUsed)
            {
                decision.RefreshAuth = true;
                return decision;
            }

            if (status == 429 || status == 503)
            {
                decision.Retry = true;
                return decision;
            }

            if (status < 200 || status >= 300)
            {
                decision.Error = new RestJsonException("http-" + status.ToString(CultureInfo.InvariantCulture), "The server returned HTTP " + status.ToString(CultureInfo.InvariantCulture) + ".");
            }

            return decision;
        }

        private async Task<HttpResponseMessage> SendOnceAsync(HttpRequestMessage request, Uri uri, CancellationToken cancellationToken)
        {
            HttpResponseMessage response;
            try
            {
                response = await SendWithTimeoutAsync(request, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                LogMessage.Warning("REST/JSON request to host '" + uri.Host + "' timed out.", ex);
                throw new RestJsonException("request-timeout", "The request to '" + uri.Host + "' timed out and its outcome is unknown.");
            }
            catch (HttpRequestException ex)
            {
                LogMessage.Warning("REST/JSON request to host '" + uri.Host + "' failed.", ex);
                throw new RestJsonException("transport-failure", "The request to '" + uri.Host + "' failed and its outcome is unknown.", ex);
            }

            EnsureSameOrigin(uri, response);
            return response;
        }

        private void EnsureApproved(Uri uri)
        {
            RestJsonEgressGuard.EnsureApprovedTarget(profile.BaseUrl, approvedBasePath, uri);
        }

        private async Task EnsureEgressAsync(Uri uri, CancellationToken cancellationToken)
        {
            await RestJsonEgressGuard.ResolveAsync(uri.Host, transport.AllowPrivateHosts, transport.ResolveHost, cancellationToken).ConfigureAwait(false);
        }

        private static void EnsureSameOrigin(Uri requested, HttpResponseMessage response)
        {
            if (response.RequestMessage == null || response.RequestMessage.RequestUri == null)
            {
                return;
            }

            Uri final = response.RequestMessage.RequestUri;
            bool same = string.Equals(final.Host, requested.Host, StringComparison.OrdinalIgnoreCase)
                && final.Port == requested.Port
                && string.Equals(final.Scheme, requested.Scheme, StringComparison.OrdinalIgnoreCase);
            if (!same)
            {
                throw new RestJsonException("cross-host", "The response came from a different host than the approved host.");
            }
        }

        private async Task WaitForQuotaAsync(CancellationToken cancellationToken)
        {
            PruneRequestTimes();
            while (requestTimes.Count >= limits.Quota.MaxRequestsPerWindow)
            {
                TimeSpan wait = requestTimes[0].Add(limits.Quota.Window).Subtract(transport.TimeProvider.GetUtcNow());
                if (wait < TimeSpan.Zero) { wait = TimeSpan.Zero; }
                await transport.DelayAsync(wait, cancellationToken).ConfigureAwait(false);
                PruneRequestTimes();
            }

            requestTimes.Add(transport.TimeProvider.GetUtcNow());
        }

        private void PruneRequestTimes()
        {
            DateTimeOffset cutoff = transport.TimeProvider.GetUtcNow().Subtract(limits.Quota.Window);
            requestTimes.RemoveAll(t => t <= cutoff);
        }

        private TimeSpan NextRetryDelay(int status, HttpResponseMessage response, ref int backoffAttempt)
        {
            if (status == 429)
            {
                TimeSpan? retryAfter = ParseRetryAfter(response);
                if (retryAfter.HasValue)
                {
                    return retryAfter.Value;
                }
            }

            TimeSpan delay = ComputeBackoff(backoffAttempt);
            backoffAttempt++;
            return delay;
        }

        private TimeSpan? ParseRetryAfter(HttpResponseMessage response)
        {
            if (!response.Headers.TryGetValues("Retry-After", out IEnumerable<string>? values))
            {
                return null;
            }

            using IEnumerator<string> enumerator = values.GetEnumerator();
            if (!enumerator.MoveNext())
            {
                return null;
            }

            string header = enumerator.Current.Trim();
            if (int.TryParse(header, NumberStyles.Integer, CultureInfo.InvariantCulture, out int seconds) && seconds >= 0)
            {
                return TimeSpan.FromSeconds(seconds);
            }

            if (DateTimeOffset.TryParse(header, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTimeOffset date))
            {
                TimeSpan wait = date.Subtract(transport.TimeProvider.GetUtcNow());
                return wait < TimeSpan.Zero ? TimeSpan.Zero : wait;
            }

            return null;
        }

        private TimeSpan ComputeBackoff(int attempt)
        {
            double factor = Math.Pow(2d, attempt);
            double ticks = limits.Retry.BaseDelay.Ticks * factor;
            if (ticks > limits.Retry.MaxDelay.Ticks) { ticks = limits.Retry.MaxDelay.Ticks; }
            if (ticks < 0) { ticks = 0; }
            return TimeSpan.FromTicks((long)ticks);
        }

        private HttpRequestMessage CreateRequest(HttpMethod method, Uri uri, string secret, string? jsonBody)
        {
            HttpRequestMessage request = new HttpRequestMessage(method, uri);
            string value = profile.Auth.Scheme.Length == 0 ? secret : profile.Auth.Scheme + " " + secret;
            request.Headers.TryAddWithoutValidation(profile.Auth.HeaderName!, value);
            if (jsonBody != null)
            {
                request.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
            }

            return request;
        }

        private async Task<HttpResponseMessage> SendWithTimeoutAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            using CancellationTokenSource timeoutSource = new CancellationTokenSource();
            timeoutSource.CancelAfter(limits.RequestTimeout);
            using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutSource.Token);
            return await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, linked.Token).ConfigureAwait(false);
        }

        private static async Task<byte[]> ReadBoundedBodyAsync(HttpResponseMessage response, long remainingBytes, CancellationToken cancellationToken)
        {
            if (remainingBytes < 1)
            {
                throw new RestJsonException("response-too-large", "The response exceeds the configured byte limit.");
            }

            long? contentLength = response.Content.Headers.ContentLength;
            if (contentLength.HasValue && contentLength.Value > remainingBytes)
            {
                throw new RestJsonException("response-too-large", "The response exceeds the configured byte limit.");
            }

            using Stream stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            using MemoryStream buffer = new MemoryStream();
            byte[] chunk = new byte[8192];
            long total = 0;
            while (true)
            {
                int read = await stream.ReadAsync(chunk.AsMemory(0, chunk.Length), cancellationToken).ConfigureAwait(false);
                if (read == 0) { break; }
                total += read;
                if (total > remainingBytes)
                {
                    throw new RestJsonException("response-too-large", "The response exceeds the configured byte limit.");
                }

                await buffer.WriteAsync(chunk.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
            }

            return buffer.ToArray();
        }
    }
}
