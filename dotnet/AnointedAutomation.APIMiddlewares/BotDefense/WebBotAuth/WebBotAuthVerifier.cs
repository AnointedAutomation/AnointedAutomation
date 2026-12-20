// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.APIMiddleware.BotDefense.WebBotAuth
{
    /// <summary>
    /// Verifies an HTTP Message Signature from an automated agent the way the IETF Web Bot Auth draft describes:
    /// the Signature-Agent header names the agent's origin, the agent's published key directory supplies the public
    /// key, and the signature must cover both <c>@authority</c> and <c>@target-uri</c> so it cannot be replayed
    /// against another host or path. A <c>created</c> parameter is required and is checked against
    /// <see cref="WebBotAuthOptions.MaxSignatureAge"/>; <c>expires</c> is honoured when present. An optional nonce
    /// guard rejects a captured signature sent twice.
    /// </summary>
    public sealed class WebBotAuthVerifier
    {
        private static readonly string[] RequiredComponents = new string[] { "@authority", "@target-uri" };
        private readonly Func<DateTimeOffset> _clock;
        private readonly IWebBotAuthKeyDirectoryClient _directories;
        private readonly WebBotAuthNonceGuard? _nonces;
        private readonly IReadOnlyList<IWebBotAuthSignatureVerifier> _signatures;

        /// <summary>Creates a verifier with the base class library signature support.</summary>
        /// <param name="directories">The key directory client.</param>
        /// <param name="options">The options (validated here).</param>
        /// <exception cref="ArgumentNullException">A parameter is null.</exception>
        public WebBotAuthVerifier(IWebBotAuthKeyDirectoryClient directories, WebBotAuthOptions options)
            : this(directories, new IWebBotAuthSignatureVerifier[] { new BclWebBotAuthSignatureVerifier() }, options, null, null)
        {
        }

        /// <summary>Creates a verifier with the base class library signature support and a nonce guard.</summary>
        /// <param name="directories">The key directory client.</param>
        /// <param name="options">The options (validated here).</param>
        /// <param name="nonces">The replay guard, or null for none.</param>
        /// <exception cref="ArgumentNullException">A parameter is null.</exception>
        public WebBotAuthVerifier(IWebBotAuthKeyDirectoryClient directories, WebBotAuthOptions options, WebBotAuthNonceGuard? nonces)
            : this(directories, new IWebBotAuthSignatureVerifier[] { new BclWebBotAuthSignatureVerifier() }, options, nonces, null)
        {
        }

        /// <summary>Creates a verifier with explicit signature verifiers.</summary>
        /// <param name="directories">The key directory client.</param>
        /// <param name="signatures">The verifiers, tried in order (register an Ed25519 verifier first to support it).</param>
        /// <param name="options">The options (validated here).</param>
        /// <exception cref="ArgumentNullException">A parameter is null.</exception>
        public WebBotAuthVerifier(IWebBotAuthKeyDirectoryClient directories, IEnumerable<IWebBotAuthSignatureVerifier> signatures, WebBotAuthOptions options)
            : this(directories, signatures, options, null, null)
        {
        }

        /// <summary>Creates a verifier with explicit signature verifiers, a nonce guard and an injectable clock.</summary>
        /// <param name="directories">The key directory client.</param>
        /// <param name="signatures">The verifiers, tried in order.</param>
        /// <param name="options">The options (validated here).</param>
        /// <param name="nonces">The replay guard, or null for none.</param>
        /// <param name="clock">The clock, or null for the system clock.</param>
        /// <exception cref="ArgumentNullException">A parameter is null.</exception>
        public WebBotAuthVerifier(IWebBotAuthKeyDirectoryClient directories, IEnumerable<IWebBotAuthSignatureVerifier> signatures, WebBotAuthOptions options, WebBotAuthNonceGuard? nonces, Func<DateTimeOffset>? clock)
        {
            if (directories == null)
            {
                throw new ArgumentNullException(nameof(directories));
            }
            _directories = directories;
            if (signatures == null)
            {
                throw new ArgumentNullException(nameof(signatures));
            }
            List<IWebBotAuthSignatureVerifier> list = new List<IWebBotAuthSignatureVerifier>(signatures);
            if (list.Count == 0)
            {
                throw new ArgumentException("At least one signature verifier is required.", nameof(signatures));
            }
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }
            Options = options;
            Options.Validate();
            _signatures = list;
            _nonces = nonces;
            Func<DateTimeOffset>? effectiveClock = clock;
            if (effectiveClock == null)
            {
                effectiveClock = () => DateTimeOffset.UtcNow;
            }
            _clock = effectiveClock;
        }

        /// <summary>The options in effect.</summary>
        public WebBotAuthOptions Options { get; }

        /// <summary>Verifies a request.</summary>
        /// <param name="request">The request to verify.</param>
        /// <param name="cancellationToken">Cancellation.</param>
        /// <returns>The outcome; inspect <see cref="WebBotAuthResult.verified"/>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="request"/> is null.</exception>
        public async Task<WebBotAuthResult> VerifyAsync(WebBotAuthRequest request, CancellationToken cancellationToken = default)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }
            string? signatureInput = request.Header("Signature-Input");
            string? signatureHeader = request.Header("Signature");
            WebBotAuthResult? headerFailure = CheckSignatureHeaders(signatureInput, signatureHeader);
            if (headerFailure != null)
            {
                return headerFailure;
            }
            string? agent;
            try
            {
                agent = WebBotAuthSignatureParser.ParseSignatureAgent(request.Header("Signature-Agent"));
            }
            catch (FormatException ex)
            {
                LogMalformed("Signature-Agent", null, null, ex);
                return WebBotAuthResult.Malformed(ex.Message);
            }
            if (agent == null)
            {
                return WebBotAuthResult.Malformed("Signature-Agent is required and names the agent's key directory.");
            }
            if (Options.RequireHttps && agent.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            {
                return WebBotAuthResult.Malformed("Signature-Agent must be an https origin.", agent);
            }
            IReadOnlyList<WebBotAuthSignatureInput> inputs;
            IReadOnlyDictionary<string, byte[]> signatures;
            try
            {
                inputs = WebBotAuthSignatureParser.ParseSignatureInput(signatureInput!);
                signatures = WebBotAuthSignatureParser.ParseSignatures(signatureHeader!);
            }
            catch (FormatException ex)
            {
                LogMalformed("Signature-Input or Signature", agent, null, ex);
                return WebBotAuthResult.Malformed(ex.Message, agent);
            }
            (WebBotAuthKeySet? keySet, WebBotAuthResult? directoryFailure) = await LoadKeySetAsync(agent, cancellationToken).ConfigureAwait(false);
            if (directoryFailure != null)
            {
                return directoryFailure;
            }
            if (keySet == null)
            {
                return WebBotAuthResult.DirectoryUnavailable("The key directory at " + agent + " is unavailable or empty.", agent);
            }
            return VerifyInputs(request, inputs, signatures, keySet, agent);
        }

        private static WebBotAuthResult? CheckSignatureHeaders(string? signatureInput, string? signatureHeader)
        {
            if (string.IsNullOrWhiteSpace(signatureInput) && string.IsNullOrWhiteSpace(signatureHeader))
            {
                return WebBotAuthResult.Unsigned("The request carries no Signature-Input and no Signature header.");
            }
            if (string.IsNullOrWhiteSpace(signatureInput) || string.IsNullOrWhiteSpace(signatureHeader))
            {
                return WebBotAuthResult.Malformed("Signature-Input and Signature must be sent together.");
            }
            return null;
        }

        private static string InferAlgorithm(WebBotAuthKey key)
        {
            if (string.Equals(key.Kty, "EC", StringComparison.OrdinalIgnoreCase))
            {
                if (string.Equals(key.Crv, "P-256", StringComparison.OrdinalIgnoreCase))
                {
                    return "ecdsa-p256-sha256";
                }
                if (string.Equals(key.Crv, "P-384", StringComparison.OrdinalIgnoreCase))
                {
                    return "ecdsa-p384-sha384";
                }
            }
            if (string.Equals(key.Kty, "RSA", StringComparison.OrdinalIgnoreCase))
            {
                return "rsa-v1_5-sha256";
            }
            if (string.Equals(key.Kty, "OKP", StringComparison.OrdinalIgnoreCase) && string.Equals(key.Crv, "Ed25519", StringComparison.OrdinalIgnoreCase))
            {
                return "ed25519";
            }
            return string.Empty;
        }

        private async Task<(WebBotAuthKeySet? KeySet, WebBotAuthResult? Failure)> LoadKeySetAsync(string agent, CancellationToken cancellationToken)
        {
            try
            {
                return (await _directories.GetAsync(agent, cancellationToken).ConfigureAwait(false), null);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (ex.GetType() != typeof(OutOfMemoryException))
            {
                IPBlacklistMiddleware.AddLog(LogMessage.Warning("Web Bot Auth could not read the key directory at " + agent + ".", ex));
                return (null, WebBotAuthResult.DirectoryUnavailable("The key directory at " + agent + " could not be read: " + ex.Message, agent));
            }
        }

        private static void LogMalformed(string part, string? agent, string? keyId, Exception ex)
        {
            IPBlacklistMiddleware.AddLog(LogMessage.Warning(
                "Web Bot Auth could not parse " + part + " (agent " + (agent == null ? "none" : agent) + ", keyid " + (keyId == null ? "none" : keyId) + "); the request is malformed.",
                ex));
        }

        /// <summary>
        /// How long a nonce is remembered: until the signature could no longer be accepted, which is the signer's
        /// expires (plus clock skew) when it sent one, and never past created + MaxSignatureAge + ClockSkew, the
        /// moment the age check starts refusing it (at most now + MaxSignatureAge + twice the skew, because created
        /// may sit one skew in the future). The cap matters because expires is chosen by the signer: a signature
        /// expiring in 2100 must not pin a guard slot for decades. When MaxSignatureAge is zero (the age check is
        /// off) the signer's expires is the only bound.
        /// </summary>
        private DateTimeOffset NonceRetention(DateTimeOffset now, DateTimeOffset createdAt, string? expiresValue)
        {
            DateTimeOffset until;
            long expires;
            if (expiresValue != null && long.TryParse(expiresValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out expires) && expires >= 0)
            {
                until = DateTimeOffset.FromUnixTimeSeconds(expires) + Options.ClockSkew;
            }
            else
            {
                until = now + Options.MaxSignatureAge + Options.ClockSkew;
            }
            if (Options.MaxSignatureAge > TimeSpan.Zero)
            {
                DateTimeOffset cap = createdAt + Options.MaxSignatureAge + Options.ClockSkew;
                if (until > cap)
                {
                    until = cap;
                }
            }
            return until;
        }

        private WebBotAuthResult? RecordNonce(WebBotAuthSignatureInput input, WebBotAuthKey key, string agent, DateTimeOffset now)
        {
            if (!Options.ReplayGuardEnabled || _nonces == null)
            {
                return null;
            }
            string? nonce = input.Parameter("nonce");
            if (nonce == null || nonce.Length == 0)
            {
                return null;
            }
            string createdValue = input.Parameter("created") ?? throw new FormatException("The created parameter is required.");
            long created = long.Parse(createdValue, NumberStyles.Integer, CultureInfo.InvariantCulture);
            DateTimeOffset createdAt = DateTimeOffset.FromUnixTimeSeconds(created);
            DateTimeOffset until = NonceRetention(now, createdAt, input.Parameter("expires"));
            return _nonces.TryAccept(agent, key.Kid, nonce, until)
                ? null
                : WebBotAuthResult.Invalid("The nonce was already used; this is a replayed request.", key.Kid, agent);
        }

        private static string ResolveAlgorithm(string? declared, WebBotAuthKey key)
        {
            if (declared != null && BclWebBotAuthSignatureVerifier.Normalize(declared).Length > 0)
            {
                return declared.Trim();
            }
            if (key.Alg != null && BclWebBotAuthSignatureVerifier.Normalize(key.Alg).Length > 0)
            {
                return key.Alg.Trim();
            }
            return InferAlgorithm(key);
        }

        private static WebBotAuthKey? SelectKey(WebBotAuthKeySet keySet, string? keyId)
        {
            if (!string.IsNullOrEmpty(keyId))
            {
                return keySet.Keys.FirstOrDefault(key => string.Equals(key.Kid, keyId, StringComparison.Ordinal));
            }
            return keySet.Keys.Count > 0 ? keySet.Keys[0] : null;
        }

        private static bool TryBuildSignatureBase(WebBotAuthRequest request, WebBotAuthSignatureInput input, string agent, string? keyId, out byte[] signatureBase, out WebBotAuthResult? failure)
        {
            signatureBase = Array.Empty<byte>();
            failure = null;
            try
            {
                signatureBase = WebBotAuthSignatureParser.BuildSignatureBase(request, input);
                return true;
            }
            catch (FormatException ex)
            {
                LogMalformed("the signature base", agent, keyId, ex);
                failure = WebBotAuthResult.Malformed(ex.Message, agent);
                return false;
            }
        }

        private bool TryReadCreated(WebBotAuthSignatureInput input, string agent, out DateTimeOffset now, out DateTimeOffset createdAt, out WebBotAuthResult? failure)
        {
            now = default;
            createdAt = default;
            failure = null;
            string? createdValue = input.Parameter("created");
            if (string.IsNullOrEmpty(createdValue))
            {
                failure = WebBotAuthResult.Invalid("The signature has no created parameter.", null, agent);
                return false;
            }
            long created;
            if (!long.TryParse(createdValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out created) || created < 0)
            {
                failure = WebBotAuthResult.Malformed("The created parameter is not a Unix time.", agent);
                return false;
            }
            now = _clock();
            DateTimeOffset createdAt = DateTimeOffset.FromUnixTimeSeconds(created);
            if (createdAt > now + Options.ClockSkew)
            {
                failure = WebBotAuthResult.Invalid("The signature was created in the future.", null, agent);
                return false;
            }
            if (Options.MaxSignatureAge > TimeSpan.Zero && now - createdAt > Options.MaxSignatureAge + Options.ClockSkew)
            {
                failure = WebBotAuthResult.Invalid("The signature is older than " + Options.MaxSignatureAge + ".", null, agent);
                return false;
            }
            return true;
        }

        private static WebBotAuthResult? ValidateExpires(WebBotAuthSignatureInput input, DateTimeOffset now, string agent)
        {
            string? expiresValue = input.Parameter("expires");
            if (string.IsNullOrEmpty(expiresValue))
            {
                return null;
            }
            long expires;
            if (!long.TryParse(expiresValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out expires) || expires < 0)
            {
                return WebBotAuthResult.Malformed("The expires parameter is not a Unix time.", agent);
            }
            if (now - Options.ClockSkew > DateTimeOffset.FromUnixTimeSeconds(expires))
            {
                return WebBotAuthResult.Invalid("The signature has expired.", null, agent);
            }
            return null;
        }

        private static WebBotAuthResult? ValidateRequirements(WebBotAuthSignatureInput input, string agent)
        {
            string? missing = RequiredComponents.FirstOrDefault(required => !input.Covers(required));
            if (missing != null)
            {
                return WebBotAuthResult.Invalid("The signature does not cover " + missing + ", so it could be replayed against another target.", null, agent);
            }
            string? tag = input.Parameter("tag");
            if (!string.Equals(tag, "web-bot-auth", StringComparison.OrdinalIgnoreCase))
            {
                return WebBotAuthResult.Invalid("The signature must carry tag=\"web-bot-auth\"; this request names another signature use.", null, agent);
            }
            return null;
        }

        private WebBotAuthResult VerifyInputs(WebBotAuthRequest request, IReadOnlyList<WebBotAuthSignatureInput> inputs, IReadOnlyDictionary<string, byte[]> signatures, WebBotAuthKeySet keySet, string agent)
        {
            WebBotAuthResult? failure = null;
            foreach (WebBotAuthSignatureInput input in inputs)
            {
                byte[]? signature;
                if (!signatures.TryGetValue(input.Label, out signature))
                {
                    if (failure == null)
                    {
                        failure = WebBotAuthResult.Invalid("Signature-Input labels '" + input.Label + "' but Signature has no such label.", null, agent);
                    }
                    continue;
                }
                WebBotAuthResult result = VerifyOne(request, input, signature, keySet, agent);
                if (result.verified)
                {
                    return result;
                }
                if (failure == null)
                {
                    failure = result;
                }
            }
            if (failure == null)
            {
                return WebBotAuthResult.Invalid("No signature could be verified.", null, agent);
            }
            return failure;
        }

        private WebBotAuthResult VerifyOne(WebBotAuthRequest request, WebBotAuthSignatureInput input, byte[] signature, WebBotAuthKeySet keySet, string agent)
        {
            WebBotAuthResult? failure = ValidateRequirements(input, agent);
            if (failure != null)
            {
                return failure;
            }
            if (!TryReadCreated(input, agent, out DateTimeOffset now, out failure))
            {
                return failure!;
            }
            failure = ValidateExpires(input, now, agent);
            if (failure != null)
            {
                return failure;
            }
            string? keyId = input.Parameter("keyid");
            WebBotAuthKey? key = SelectKey(keySet, keyId);
            if (key == null)
            {
                return WebBotAuthResult.Invalid(
                    keyId == null ? "The key directory publishes no usable key." : "The key directory has no key '" + keyId + "'.",
                    keyId,
                    agent);
            }
            string algorithm = ResolveAlgorithm(input.Parameter("alg"), key);
            if (algorithm.Length == 0)
            {
                return WebBotAuthResult.Unsupported("The signature names no algorithm and the key type cannot be inferred; send an alg parameter.", key.Kid, agent);
            }
            if (!TryBuildSignatureBase(request, input, agent, key.Kid, out byte[] signatureBase, out failure))
            {
                return failure!;
            }
            return VerifyWithVerifiers(input, signature, algorithm, key, signatureBase, agent, now, createdAt);
        }

        private WebBotAuthResult VerifyWithVerifiers(WebBotAuthSignatureInput input, byte[] signature, string algorithm, WebBotAuthKey key, byte[] signatureBase, string agent, DateTimeOffset now)
        {
            bool sawInvalid = false;
            foreach (IWebBotAuthSignatureVerifier verifier in _signatures)
            {
                WebBotAuthSignatureCheck check = verifier.Verify(algorithm, key, signatureBase, signature);
                if (check == WebBotAuthSignatureCheck.Valid)
                {
                    WebBotAuthResult? replayFailure = RecordNonce(input, key, agent, now);
                    if (replayFailure != null)
                    {
                        return replayFailure;
                    }
                    return WebBotAuthResult.Verified(key.Kid == null ? "unknown" : key.Kid, agent);
                }
                if (check == WebBotAuthSignatureCheck.Invalid)
                {
                    sawInvalid = true;
                }
            }
            if (sawInvalid)
            {
                return WebBotAuthResult.Invalid("The signature does not match the request and the published key.", key.Kid, agent);
            }
            return WebBotAuthResult.Unsupported(
                "Algorithm '" + algorithm + "' is not supported by the registered verifiers. .NET has no Ed25519; register an IWebBotAuthSignatureVerifier for EdDSA.",
                key.Kid,
                agent);
        }
    }
}
