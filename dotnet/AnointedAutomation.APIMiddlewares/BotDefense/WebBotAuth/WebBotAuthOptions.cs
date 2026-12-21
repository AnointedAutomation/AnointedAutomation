// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace AnointedAutomation.APIMiddleware.BotDefense.WebBotAuth
{
    /// <summary>
    /// Outcome of verifying a Web Bot Auth signed request. <see cref="None"/> is the undetermined value (the enum
    /// convention for value 0) and is never returned.
    /// </summary>
    public enum WebBotAuthStatus
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>The signature verified against the agent's published key directory.</summary>
        Verified = 1,

        /// <summary>The request carried no Signature-Input or Signature header.</summary>
        Unsigned = 2,

        /// <summary>The signature was present but did not verify, or did not cover the required components.</summary>
        InvalidSignature = 3,

        /// <summary>The signature used an algorithm this build cannot verify (Ed25519 without a host verifier).</summary>
        UnsupportedAlgorithm = 4,

        /// <summary>The agent's key directory could not be fetched or parsed.</summary>
        DirectoryUnavailable = 5,

        /// <summary>The signature headers were present but could not be parsed.</summary>
        Malformed = 6
    }

    /// <summary>
    /// The result of one verification: a status, a human readable reason, and the agent and key when they were
    /// identified.
    /// </summary>
    public sealed class WebBotAuthResult
    {
        private WebBotAuthResult(WebBotAuthStatus status, string reason, string? keyId, string? agent)
        {
            this.status = status;
            Reason = reason;
            KeyId = keyId;
            Agent = agent;
        }

        /// <summary>The agent origin named by Signature-Agent, when it was readable.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string? Agent { get; }

        /// <summary>The key id that verified, when one did.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string? KeyId { get; }

        /// <summary>Why the verification ended that way.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Reason { get; }

        /// <summary>How the verification ended.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public WebBotAuthStatus status { get; }

        /// <summary>True only when <see cref="status"/> is <see cref="WebBotAuthStatus.Verified"/>.</summary>
        public bool verified
        {
            get { return status == WebBotAuthStatus.Verified; }
        }

        /// <summary>A key directory that could not be fetched or parsed.</summary>
        /// <param name="reason">Why it was unavailable.</param>
        /// <param name="agent">The agent origin, when known.</param>
        /// <returns>The result.</returns>
        public static WebBotAuthResult DirectoryUnavailable(string reason, string? agent = null)
        {
            return new WebBotAuthResult(WebBotAuthStatus.DirectoryUnavailable, reason, null, agent);
        }

        /// <summary>A signature that did not verify.</summary>
        /// <param name="reason">Why it failed.</param>
        /// <param name="keyId">The key id that was tried, when known.</param>
        /// <param name="agent">The agent origin, when known.</param>
        /// <returns>The result.</returns>
        public static WebBotAuthResult Invalid(string reason, string? keyId = null, string? agent = null)
        {
            return new WebBotAuthResult(WebBotAuthStatus.InvalidSignature, reason, keyId, agent);
        }

        /// <summary>Signature headers that could not be parsed.</summary>
        /// <param name="reason">What was wrong.</param>
        /// <param name="agent">The agent origin, when known.</param>
        /// <returns>The result.</returns>
        public static WebBotAuthResult Malformed(string reason, string? agent = null)
        {
            return new WebBotAuthResult(WebBotAuthStatus.Malformed, reason, null, agent);
        }

        /// <summary>Renders <c>status: reason</c>.</summary>
        /// <returns>The readable line.</returns>
        public override string ToString()
        {
            return status + ": " + Reason;
        }

        /// <summary>A request with no signature headers.</summary>
        /// <param name="reason">Why it counts as unsigned.</param>
        /// <returns>The result.</returns>
        public static WebBotAuthResult Unsigned(string reason)
        {
            return new WebBotAuthResult(WebBotAuthStatus.Unsigned, reason, null, null);
        }

        /// <summary>An algorithm this build cannot verify.</summary>
        /// <param name="reason">Which algorithm and how to support it.</param>
        /// <param name="keyId">The key id, when known.</param>
        /// <param name="agent">The agent origin, when known.</param>
        /// <returns>The result.</returns>
        public static WebBotAuthResult Unsupported(string reason, string? keyId = null, string? agent = null)
        {
            return new WebBotAuthResult(WebBotAuthStatus.UnsupportedAlgorithm, reason, keyId, agent);
        }

        /// <summary>A verified request.</summary>
        /// <param name="keyId">The key id that verified.</param>
        /// <param name="agent">The agent origin.</param>
        /// <returns>The result.</returns>
        public static WebBotAuthResult Verified(string keyId, string agent)
        {
            return new WebBotAuthResult(WebBotAuthStatus.Verified, "Signature verified with key '" + keyId + "'.", keyId, agent);
        }
    }

    /// <summary>
    /// A transport-neutral request to verify: method, absolute target URI and headers. Keeping it out of
    /// <see cref="HttpRequest"/> lets the verifier run in tests and outside ASP.NET Core. Header lookup is
    /// case-insensitive.
    /// </summary>
    public sealed class WebBotAuthRequest
    {
        private readonly Dictionary<string, string> _headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Creates a request to verify.</summary>
        /// <param name="method">The HTTP method, for example GET.</param>
        /// <param name="targetUri">The absolute target URI as the server received it.</param>
        /// <param name="headers">The request headers; names are matched case-insensitively.</param>
        /// <exception cref="ArgumentException">The method or target URI is null or blank.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="headers"/> is null.</exception>
        public WebBotAuthRequest(string method, string targetUri, IReadOnlyDictionary<string, string> headers)
        {
            if (string.IsNullOrWhiteSpace(method))
            {
                throw new ArgumentException("A request needs a method.", nameof(method));
            }
            if (string.IsNullOrWhiteSpace(targetUri))
            {
                throw new ArgumentException("A request needs a target URI.", nameof(targetUri));
            }
            if (headers == null)
            {
                throw new ArgumentNullException(nameof(headers));
            }
            Method = method;
            TargetUri = targetUri;
            foreach (KeyValuePair<string, string> header in headers)
            {
                _headers[header.Key] = header.Value;
            }
        }

        /// <summary>The headers, matched case-insensitively.</summary>
        public IReadOnlyDictionary<string, string> Headers
        {
            get { return _headers; }
        }

        /// <summary>The HTTP method.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Method { get; }

        /// <summary>The absolute target URI.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string TargetUri { get; }

        /// <summary>Builds the verifier input from an ASP.NET Core request.</summary>
        /// <param name="request">The request.</param>
        /// <returns>The transport-neutral request.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="request"/> is null.</exception>
        public static WebBotAuthRequest FromHttpRequest(HttpRequest request)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }
            Dictionary<string, string> headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, Microsoft.Extensions.Primitives.StringValues> header in request.Headers)
            {
                headers[header.Key] = header.Value.ToString();
            }
            string targetUri = request.Scheme + "://" + request.Host.Value + request.PathBase.Value + request.Path.Value + request.QueryString.Value;
            return new WebBotAuthRequest(request.Method, targetUri, headers);
        }

        /// <summary>Reads one header, or null when it is absent.</summary>
        /// <param name="name">The header name (case-insensitive).</param>
        /// <returns>The header value, or null.</returns>
        public string? Header(string name)
        {
            string? value;
            return _headers.TryGetValue(name, out value) ? value : null;
        }
    }

    /// <summary>
    /// Limits for Web Bot Auth verification. The defaults follow the IETF Web Bot Auth draft: a key directory is
    /// cached for an hour, and a signature made more than five minutes ago is stale (allow for clock skew).
    /// </summary>
    public sealed class WebBotAuthOptions
    {
        /// <summary>
        /// When true, a key directory may be fetched from loopback or a private network. Off by default, so a
        /// Signature-Agent header chosen by an attacker cannot make the server probe its own network. Turn it on
        /// only for an agent you host yourself.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        public bool AllowPrivateHosts { get; set; }

        /// <summary>How far a created/expires time may be off before it counts as invalid.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public TimeSpan ClockSkew { get; set; } = TimeSpan.FromMinutes(5);

        /// <summary>How long a fetched key directory is reused.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public TimeSpan KeyDirectoryCacheFor { get; set; } = TimeSpan.FromHours(1);

        /// <summary>The well-known path appended to a Signature-Agent origin.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public string KeyDirectoryPath { get; set; } = "/.well-known/http-message-signatures-directory";

        /// <summary>The most key directories cached; beyond it the oldest entry is dropped.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int MaxCachedDirectories { get; set; } = 500;

        /// <summary>The most bytes read from one key directory.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public int MaxKeyDirectoryBytes { get; set; } = 256 * 1024;

        /// <summary>How old a signature may be. <see cref="TimeSpan.Zero"/> disables the age check; expires still applies.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public TimeSpan MaxSignatureAge { get; set; } = TimeSpan.FromMinutes(5);

        /// <summary>The most nonces the replay guard remembers per signer (agent origin plus key id).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public int ReplayCapacity { get; set; } = 10000;

        /// <summary>Whether a nonce is remembered and replayed nonces are rejected. Off by default.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public bool ReplayGuardEnabled { get; set; }

        /// <summary>Whether Signature-Agent must be an https origin. On by default.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public bool RequireHttps { get; set; } = true;

        /// <summary>Resolves a key directory host for the guard. Defaults to the system resolver; tests replace it.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        public Func<string, CancellationToken, Task<IReadOnlyList<IPAddress>>>? ResolveHost { get; set; }

        /// <summary>Throws when the options cannot work, so a bad configuration fails at startup.</summary>
        /// <exception cref="InvalidOperationException">A value is out of range.</exception>
        public void Validate()
        {
            if (KeyDirectoryCacheFor <= TimeSpan.Zero)
            {
                throw new InvalidOperationException("WebBotAuth KeyDirectoryCacheFor must be positive.");
            }
            if (ClockSkew < TimeSpan.Zero)
            {
                throw new InvalidOperationException("WebBotAuth ClockSkew must not be negative.");
            }
            if (MaxSignatureAge < TimeSpan.Zero)
            {
                throw new InvalidOperationException("WebBotAuth MaxSignatureAge must not be negative.");
            }
            if (MaxCachedDirectories < 1 || ReplayCapacity < 1 || MaxKeyDirectoryBytes < 1)
            {
                throw new InvalidOperationException("WebBotAuth limits must be positive.");
            }
            if (KeyDirectoryPath.Length == 0 || !KeyDirectoryPath.StartsWith("/", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("WebBotAuth KeyDirectoryPath must start with \"/\".");
            }
        }
    }
}
