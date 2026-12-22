// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;

using AnointedAutomation.Logging;

#if NETFRAMEWORK
namespace AnointedAutomation.SSO.Owin
#else
namespace AnointedAutomation.SSO
#endif
{
    public partial class AnointedLogoutTokenValidator
    {

        /// <summary>Reads a non-empty string claim.</summary>
        /// <param name="payload">The token payload.</param>
        /// <param name="name">The exact claim name.</param>
        /// <returns>The value, or null when absent, empty or not a string.</returns>
        private static string? GetString(JsonElement payload, string name)
        {
            if (!payload.TryGetProperty(name, out JsonElement element) || element.ValueKind != JsonValueKind.String)
            {
                return null;
            }
            string? value = element.GetString();
            if (string.IsNullOrEmpty(value))
            {
                return null;
            }
            return value;
        }

        private static bool HasLogoutEvent(JsonElement payload)
        {
            return payload.TryGetProperty("events", out JsonElement events)
                && events.ValueKind == JsonValueKind.Object
                && events.TryGetProperty(AnointedAutomationDefaults.BackchannelLogoutEvent, out JsonElement logoutEvent)
                && logoutEvent.ValueKind == JsonValueKind.Object;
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

        /// <summary>Reads a numeric claim as whole seconds.</summary>
        /// <param name="payload">The token payload.</param>
        /// <param name="name">The exact claim name.</param>
        /// <param name="value">The value when present.</param>
        /// <returns>True when the claim is a number.</returns>
        private static bool TryGetLong(JsonElement payload, string name, out long value)
        {
            value = 0;
            if (!payload.TryGetProperty(name, out JsonElement element) || element.ValueKind != JsonValueKind.Number)
            {
                return false;
            }
            if (element.TryGetInt64(out value))
            {
                return true;
            }
            if (element.TryGetDouble(out double floating))
            {
                value = (long)floating;
                return true;
            }
            return false;
        }

        /// <summary>Applies the Logout Token claim rules to an already signature-checked token.</summary>
        /// <param name="jwt">The token.</param>
        /// <returns>The validated logout or the first rule that failed.</returns>
        private AnointedLogoutValidationResult ValidateClaims(JsonWebToken jwt)
        {
            string payloadJson = Base64UrlEncoder.Decode(jwt.EncodedPayload);
            using (JsonDocument document = JsonDocument.Parse(payloadJson))
            {
                JsonElement payload = document.RootElement;
                long now = _timeProvider.GetUtcNow().ToUnixTimeSeconds();
                long skew = (long)_options.ClockSkew.TotalSeconds;

                if (!TryGetLong(payload, "iat", out long iat))
                {
                    return AnointedLogoutValidationResult.Failure("iat is missing");
                }
                if (iat - skew > now)
                {
                    return AnointedLogoutValidationResult.Failure("token was issued in the future");
                }
                if (now - iat > (long)_options.MaxTokenAge.TotalSeconds + skew)
                {
                    return AnointedLogoutValidationResult.Failure("token is too old");
                }
                if (!TryGetLong(payload, "exp", out long exp))
                {
                    return AnointedLogoutValidationResult.Failure("exp is missing");
                }
                if (now > exp + skew)
                {
                    return AnointedLogoutValidationResult.Failure("token is expired");
                }
                if (!HasLogoutEvent(payload))
                {
                    return AnointedLogoutValidationResult.Failure("events does not carry the back-channel logout event");
                }
                if (payload.TryGetProperty("nonce", out JsonElement _))
                {
                    return AnointedLogoutValidationResult.Failure("a logout token must not carry a nonce");
                }
                string? jti = GetString(payload, "jti");
                if (jti == null)
                {
                    return AnointedLogoutValidationResult.Failure("jti is missing");
                }
                return ReadLogout(payload, exp, jti);
            }
        }
        private static AnointedLogoutValidationResult? ValidateHeader(JsonWebToken jwt)
        {
            if (!string.Equals(jwt.Alg, AnointedAutomationDefaults.SigningAlgorithm, StringComparison.Ordinal))
            {
                return AnointedLogoutValidationResult.Failure("alg " + jwt.Alg + " is not allowed");
            }
            if (!string.Equals(jwt.Typ, AnointedAutomationDefaults.LogoutTokenType, StringComparison.Ordinal))
            {
                return AnointedLogoutValidationResult.Failure("typ is not logout+jwt");
            }

            return null;
        }
    }
}
