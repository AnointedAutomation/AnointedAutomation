// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using Newtonsoft.Json;

namespace AnointedAutomation.Objects.Amazon
{
    /// <summary>
    /// The Login with Amazon customer profile
    /// (<c>https://developer.amazon.com/docs/login-with-amazon/obtain-customer-profile.html</c>). Which fields are
    /// present depends on the requested scope (<c>profile</c>, <c>profile:user_id</c>, <c>postal_code</c>); absent
    /// fields stay null. Amazon returns no email-verified flag.
    /// </summary>
    public class AmazonProfile
    {
        /// <summary>The customer's email address.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [JsonProperty("email", Order = 2)]
        public string? Email { get; set; }

        /// <summary>The customer's name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [JsonProperty("name", Order = 1)]
        public string? Name { get; set; }

        /// <summary>The customer's postal code (<c>postal_code</c> scope).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [JsonProperty("postal_code", Order = 3)]
        public string? PostalCode { get; set; }

        /// <summary>Unique identifier for the customer's Amazon account (e.g. <c>amznl.account.K2LI23KL2LK2</c>).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [JsonProperty("user_id", Order = 0)]
        public string? UserId { get; set; }
    }
}
