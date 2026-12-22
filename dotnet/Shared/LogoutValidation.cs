// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

#if NETFRAMEWORK
namespace AnointedAutomation.SSO.Owin
#else
namespace AnointedAutomation.SSO
#endif
{
    /// <summary>
    /// What a Logout Token must satisfy. Built for you by <c>UseAnointedAutomation</c>; construct it yourself only
    /// when using <see cref="AnointedLogoutTokenValidator"/> directly.
    /// </summary>
    public class AnointedLogoutValidationOptions
    {
        /// <summary>Your client_id; it must be in <c>aud</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string? ClientId { get; set; }

        /// <summary>Allowed clock skew for <c>iat</c> and <c>exp</c>. Default 60 seconds.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public TimeSpan ClockSkew { get; set; } = TimeSpan.FromSeconds(60);

        /// <summary>The exact expected <c>iss</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string? Issuer { get; set; }

        /// <summary>How old a token may be, measured from <c>iat</c>. Default 5 minutes.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public TimeSpan MaxTokenAge { get; set; } = TimeSpan.FromMinutes(5);

        /// <summary>Throws <see cref="InvalidOperationException"/> when a setting is missing or invalid.</summary>
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(Issuer))
            {
                throw new InvalidOperationException("AnointedLogoutValidationOptions.Issuer is required.");
            }
            if (string.IsNullOrWhiteSpace(ClientId))
            {
                throw new InvalidOperationException("AnointedLogoutValidationOptions.ClientId is required.");
            }
            if (MaxTokenAge <= TimeSpan.Zero)
            {
                throw new InvalidOperationException("AnointedLogoutValidationOptions.MaxTokenAge must be positive.");
            }
            if (ClockSkew < TimeSpan.Zero)
            {
                throw new InvalidOperationException("AnointedLogoutValidationOptions.ClockSkew must not be negative.");
            }
        }
    }
}
