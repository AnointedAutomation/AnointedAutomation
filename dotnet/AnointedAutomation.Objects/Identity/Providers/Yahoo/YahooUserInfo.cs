// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using Newtonsoft.Json;

namespace AnointedAutomation.Objects.Yahoo
{
    /// <summary>
    /// Yahoo OpenID Connect claims (<c>https://developer.yahoo.com/oauth2/guide/openid_connect/</c>). The claim set is
    /// Yahoo's discovery document <c>claims_supported</c> (<c>https://api.login.yahoo.com/.well-known/openid-configuration</c>:
    /// aud, email, email_verified, birthdate, exp, family_name, given_name, iat, iss, locale, name, sub, auth_time)
    /// plus the id_token's <c>nonce</c> / <c>at_hash</c> from the getting started sample and the standard OIDC
    /// <c>picture</c> / <c>nickname</c>. Times are UNIX epoch seconds. Profile claims need the <c>profile</c> scope,
    /// email ones the <c>email</c> scope.
    /// </summary>
    public class YahooUserInfo
    {
        /// <summary>Hash of the access token, when issued alongside one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        [JsonProperty("at_hash", Order = 7)]
        public string? AtHash { get; set; }

        /// <summary>Audience: our client id.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [JsonProperty("aud", Order = 2)]
        public string? Aud { get; set; }

        /// <summary>Time the user authenticated, epoch seconds.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [JsonProperty("auth_time", Order = 5)]
        public long? AuthTime { get; set; }

        /// <summary>Birth date as Yahoo sends it (OIDC <c>YYYY-MM-DD</c> or <c>YYYY</c>).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(14)]
        [JsonProperty("birthdate", Order = 14)]
        public string? Birthdate { get; set; }

        /// <summary>The user's email address.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(12)]
        [JsonProperty("email", Order = 12)]
        public string? Email { get; set; }

        /// <summary>Whether Yahoo has verified the email address.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(13)]
        [JsonProperty("email_verified", Order = 13)]
        public bool? EmailVerified { get; set; }

        /// <summary>Expiry, epoch seconds.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [JsonProperty("exp", Order = 3)]
        public long? Exp { get; set; }

        /// <summary>Last name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        [JsonProperty("family_name", Order = 10)]
        public string? FamilyName { get; set; }

        /// <summary>First name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        [JsonProperty("given_name", Order = 9)]
        public string? GivenName { get; set; }

        /// <summary>Issued-at, epoch seconds.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [JsonProperty("iat", Order = 4)]
        public long? Iat { get; set; }

        /// <summary>Issuer (<c>https://api.login.yahoo.com</c>).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [JsonProperty("iss", Order = 1)]
        public string? Iss { get; set; }

        /// <summary>Locale (e.g. <c>en-US</c>).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(15)]
        [JsonProperty("locale", Order = 15)]
        public string? Locale { get; set; }

        /// <summary>Full name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        [JsonProperty("name", Order = 8)]
        public string? Name { get; set; }

        /// <summary>Nickname.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(11)]
        [JsonProperty("nickname", Order = 11)]
        public string? Nickname { get; set; }

        /// <summary>The nonce from the authentication request.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        [JsonProperty("nonce", Order = 6)]
        public string? Nonce { get; set; }

        /// <summary>Profile picture URL.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(16)]
        [JsonProperty("picture", Order = 16)]
        public string? Picture { get; set; }

        /// <summary>The user's stable Yahoo identifier (the GUID, same as <c>xoauth_yahoo_guid</c>).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [JsonProperty("sub", Order = 0)]
        public string? Sub { get; set; }
    }
}
