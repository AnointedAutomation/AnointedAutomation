// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using AnointedAutomation.Logging;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.SSO.Owin
{
    /// <summary>
    /// Validates an OpenID Connect Back-Channel Logout 1.0 Logout Token: RS256 only, signature against the
    /// provider's JWKS (refetched once on an unknown <c>kid</c>), <c>typ</c> logout+jwt, exact <c>iss</c>,
    /// <c>aud</c> containing the client_id, <c>iat</c> within the max age, <c>exp</c> not passed, the
    /// back-channel event present, a <c>jti</c>, <c>sub</c> and/or <c>sid</c>, and NO <c>nonce</c>.
    /// Usable without HTTP; replay tracking is the caller's job (the endpoint does it).
    /// </summary>
    public partial class AnointedLogoutTokenValidator
    {
        private readonly IConfigurationManager<OpenIdConnectConfiguration> _configurationManager;

        private readonly JsonWebTokenHandler _handler = new JsonWebTokenHandler();

        private readonly AnointedLogoutValidationOptions _options;

        private readonly TimeProvider _timeProvider;

        /// <summary>Creates a validator.</summary>
        /// <param name="options">What the token must satisfy; validated here.</param>
        /// <param name="configurationManager">Source of the provider's signing keys.</param>
        /// <param name="timeProvider">The clock.</param>
        public AnointedLogoutTokenValidator(AnointedLogoutValidationOptions options, IConfigurationManager<OpenIdConnectConfiguration> configurationManager, TimeProvider timeProvider)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }
            if (configurationManager == null)
            {
                throw new ArgumentNullException(nameof(configurationManager));
            }
            if (timeProvider == null)
            {
                throw new ArgumentNullException(nameof(timeProvider));
            }
            options.Validate();
            _options = options;
            _configurationManager = configurationManager;
            _timeProvider = timeProvider;
        }

        /// <summary>The rules this validator applies.</summary>
        public AnointedLogoutValidationOptions Options
        {
            get { return _options; }
        }

        /// <summary>
        /// Validates a Logout Token. An invalid token returns a failed result; a failure to read the provider's
        /// keys throws, since the token was not proven invalid (answer 500 so the provider retries).
        /// </summary>
        /// <param name="logoutToken">The raw <c>logout_token</c> value.</param>
        /// <param name="cancellationToken">Cancels the key lookup.</param>
        /// <returns>The validated logout or the first rule that failed.</returns>
        public async Task<AnointedLogoutValidationResult> ValidateAsync(string? logoutToken, CancellationToken cancellationToken)
        {
            if (logoutToken == null || string.IsNullOrWhiteSpace(logoutToken))
            {
                return AnointedLogoutValidationResult.Failure("logout_token is missing");
            }

            JsonWebToken? jwt = ReadToken(logoutToken);
            if (jwt == null)
            {
                return AnointedLogoutValidationResult.Failure("logout_token is not a compact JWS");
            }
            if (!string.Equals(jwt.Alg, AnointedAutomationDefaults.SigningAlgorithm, StringComparison.Ordinal))
            {
                return AnointedLogoutValidationResult.Failure("alg " + jwt.Alg + " is not allowed");
            }
            if (!string.Equals(jwt.Typ, AnointedAutomationDefaults.LogoutTokenType, StringComparison.Ordinal))
            {
                return AnointedLogoutValidationResult.Failure("typ is not logout+jwt");
            }

            OpenIdConnectConfiguration configuration = await GetConfigurationAsync(jwt.Kid, cancellationToken).ConfigureAwait(false);

            TokenValidationParameters parameters = new TokenValidationParameters
            {
                ValidIssuer = _options.Issuer,
                ValidateIssuer = true,
                ValidAudience = _options.ClientId,
                ValidateAudience = true,
                IssuerSigningKeys = configuration.SigningKeys,
                ValidAlgorithms = new List<string> { AnointedAutomationDefaults.SigningAlgorithm },
                ValidTypes = new List<string> { AnointedAutomationDefaults.LogoutTokenType },
                RequireSignedTokens = true,
                ValidateLifetime = false,
                RequireExpirationTime = false,
            };
            TokenValidationResult validation = await _handler.ValidateTokenAsync(logoutToken, parameters).ConfigureAwait(false);
            if (!validation.IsValid)
            {
                Exception? failure = validation.Exception;
                if (failure == null)
                {
                    return AnointedLogoutValidationResult.Failure("token rejected");
                }
                return AnointedLogoutValidationResult.Failure("token rejected: " + failure.Message);
            }

            return ValidateClaims(jwt);
        }

        private async Task<OpenIdConnectConfiguration> GetConfigurationAsync(string? kid, CancellationToken cancellationToken)
        {
            OpenIdConnectConfiguration configuration = await _configurationManager.GetConfigurationAsync(cancellationToken).ConfigureAwait(false);
            if (kid != null && kid.Length > 0 && !HasKey(configuration, kid))
            {
                _configurationManager.RequestRefresh();
                configuration = await _configurationManager.GetConfigurationAsync(cancellationToken).ConfigureAwait(false);
            }
            return configuration;
        }

        /// <summary>Whether the configuration holds a signing key with this id.</summary>
        /// <param name="configuration">The provider configuration.</param>
        /// <param name="kid">The key id from the token header.</param>
        /// <returns>True when a key matches exactly.</returns>
        private static bool HasKey(OpenIdConnectConfiguration configuration, string kid)
        {
            return configuration.SigningKeys.Any(key => string.Equals(key.KeyId, kid, StringComparison.Ordinal));
        }

        private static bool HasLogoutEvent(JsonElement payload)
        {
            return payload.TryGetProperty("events", out JsonElement events)
                && events.ValueKind == JsonValueKind.Object
                && events.TryGetProperty(AnointedAutomationDefaults.BackchannelLogoutEvent, out JsonElement logoutEvent)
                && logoutEvent.ValueKind == JsonValueKind.Object;
        }

        private static AnointedLogoutValidationResult ReadLogout(JsonElement payload, long exp, string jti)
        {
            string? sub = GetString(payload, "sub");
            string? sid = GetString(payload, "sid");
            if (sub == null && sid == null)
            {
                return AnointedLogoutValidationResult.Failure("neither sub nor sid is present");
            }
            return AnointedLogoutValidationResult.Success(new AnointedLogout(jti)
            {
                Sub = sub,
                Sid = sid,
                ExpiresAt = DateTimeOffset.FromUnixTimeSeconds(exp),
            });
        }

        /// <summary>Parses a compact JWS, or returns null when it is malformed.</summary>
        /// <param name="logoutToken">The raw token.</param>
        /// <returns>The parsed token or null.</returns>
        private JsonWebToken? ReadToken(string logoutToken)
        {
            if (!_handler.CanReadToken(logoutToken))
            {
                return null;
            }
            try
            {
                return _handler.ReadJsonWebToken(logoutToken);
            }
            catch (ArgumentException ex)
            {
                // SecurityTokenMalformedException derives from ArgumentException. The token itself is never logged.
                LogMessage.Warning("Anointed logout token is malformed and was rejected.", ex);
                return null;
            }
        }
    }
}
