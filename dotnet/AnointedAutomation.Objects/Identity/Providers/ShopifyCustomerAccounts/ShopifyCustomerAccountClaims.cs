// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using Newtonsoft.Json;

namespace AnointedAutomation.Objects.ShopifyCustomerAccounts
{
    /// <summary>
    /// Shopify Customer Account API OIDC id_token claims (<c>https://shopify.dev/docs/api/customer</c>,
    /// <c>https://shopify.dev/docs/storefronts/headless/building-with-the-customer-account-api</c>). The shop's
    /// discovery document (<c>https://shopify.com/authentication/{shopId}/.well-known/openid-configuration</c>) lists
    /// <c>claims_supported</c>: iss, sub, aud, exp, iat, nonce, sid, email, email_verified. <c>given_name</c> /
    /// <c>family_name</c> are not in that list and stay null unless Shopify sends them (the Customer Account API
    /// <c>customer { firstName lastName }</c> query is the documented source). Times are UNIX epoch seconds.
    /// </summary>
    public class ShopifyCustomerAccountClaims
    {
        /// <summary>Audience: our Customer Account API client id.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [JsonProperty("aud", Order = 2)]
        public string? Aud { get; set; }

        /// <summary>The customer's email (<c>email</c> scope).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        [JsonProperty("email", Order = 7)]
        public string? Email { get; set; }

        /// <summary>Whether Shopify has verified the email.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        [JsonProperty("email_verified", Order = 8)]
        public bool? EmailVerified { get; set; }

        /// <summary>Expiry, epoch seconds.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [JsonProperty("exp", Order = 3)]
        public long? Exp { get; set; }

        /// <summary>The customer's last name, when sent.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        [JsonProperty("family_name", Order = 10)]
        public string? FamilyName { get; set; }

        /// <summary>The customer's first name, when sent.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        [JsonProperty("given_name", Order = 9)]
        public string? GivenName { get; set; }

        /// <summary>Issued-at, epoch seconds.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [JsonProperty("iat", Order = 4)]
        public long? Iat { get; set; }

        /// <summary>Issuer (<c>https://shopify.com/authentication/{shopId}</c>).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [JsonProperty("iss", Order = 0)]
        public string? Iss { get; set; }

        /// <summary>The nonce from the authorization request.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [JsonProperty("nonce", Order = 5)]
        public string? Nonce { get; set; }

        /// <summary>The Shopify session id (used for logout).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        [JsonProperty("sid", Order = 6)]
        public string? Sid { get; set; }

        /// <summary>The customer's stable id for this shop.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [JsonProperty("sub", Order = 1)]
        public string? Sub { get; set; }
    }
}
