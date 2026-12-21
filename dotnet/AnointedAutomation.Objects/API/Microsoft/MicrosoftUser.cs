// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using Newtonsoft.Json;

namespace AnointedAutomation.Objects.Microsoft
{
    /// <summary>
    /// A Microsoft (Entra ID / personal Microsoft account) identity, built from the verified id_token claims.
    /// Member names follow the Microsoft Graph <c>User</c> resource so it reads like Graph, but only the
    /// members the id_token actually carries are modeled, and it takes no dependency on the Graph SDK.
    /// Stored at <c>User.SSO.Microsoft</c>.
    /// </summary>
    public class MicrosoftUser
    {
        /// <summary>Display name (<c>name</c> claim).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [JsonProperty("displayName", Order = 1)]
        public string? DisplayName { get; set; }

        /// <summary>Given name (<c>given_name</c> claim).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [JsonProperty("givenName", Order = 4)]
        public string? GivenName { get; set; }

        /// <summary>The object id (<c>oid</c> claim), falling back to <c>sub</c> when <c>oid</c> is absent.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [JsonProperty("id", Order = 0)]
        public string? Id { get; set; }

        /// <summary>The identity provider that authenticated the user (<c>idp</c> claim), e.g. <c>live.com</c> for personal accounts.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        [JsonProperty("identityProvider", Order = 7)]
        public string? IdentityProvider { get; set; }

        /// <summary>Email (<c>email</c> claim), absent when the email scope or claim was not granted.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [JsonProperty("mail", Order = 2)]
        public string? Mail { get; set; }

        /// <summary>Surname (<c>family_name</c> claim).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [JsonProperty("surname", Order = 5)]
        public string? Surname { get; set; }

        /// <summary>The directory tenant id (<c>tid</c> claim). Personal accounts carry 9188040d-6c67-4c5b-b112-36a304b66dad.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        [JsonProperty("tenantId", Order = 6)]
        public string? TenantId { get; set; }

        /// <summary>Sign-in name (<c>preferred_username</c> claim).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [JsonProperty("userPrincipalName", Order = 3)]
        public string? UserPrincipalName { get; set; }
    }
}
