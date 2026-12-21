// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using System.Runtime.Serialization;
using AnointedAutomation.Objects.Amazon;
using AnointedAutomation.Objects.Apple;
using AnointedAutomation.Objects.Discord;
using AnointedAutomation.Objects.Facebook;
using AnointedAutomation.Objects.GitHub;
using AnointedAutomation.Objects.Google;
using AnointedAutomation.Objects.LinkedIn;
using AnointedAutomation.Objects.Microsoft;
using AnointedAutomation.Objects.Reddit;
using AnointedAutomation.Objects.ShopifyCustomerAccounts;
using AnointedAutomation.Objects.Twitch;
using AnointedAutomation.Objects.Yahoo;

namespace AnointedAutomation.Objects.Account
{
    /// <summary>
    /// Groups every external identity linked to a <see cref="User"/> under one object. Each slot is modeled
    /// on what THAT provider actually returns, never forced into one shared shape: <c>AnointedAutomation.Shopify.Customer</c> (the
    /// Shopify Admin REST customer) for Shopify, and hand-built types modeled on each provider's own
    /// reference (Microsoft Graph <c>User</c> naming, Meta's Business SDK <c>User</c>, Apple's docs) for
    /// Microsoft, Facebook and Apple, with the existing <see cref="GoogleObjects"/> for Google. A null slot means the user has never signed in with (or been linked to) that provider.
    /// The property that carries it is <c>User.SSO</c> and its BSON element key is <c>SSO</c>.
    /// </summary>
    [System.Serializable]
    public class Sso
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Sso"/> class.
        /// </summary>
        public Sso()
        { }

        /// <summary>The user's Login with Amazon identity (the customer profile), null if never linked.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        [Newtonsoft.Json.JsonProperty(Order = 9)]
        [DataMember]
        public AmazonLogin? Amazon { get; set; }

        /// <summary>The user's Sign in with Apple identity, null if never linked.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [Newtonsoft.Json.JsonProperty(Order = 2)]
        [DataMember]
        public AppleSignIn? Apple { get; set; }

        /// <summary>The user's Discord identity (the OAuth2 <c>/users/@me</c> user), null if never linked.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [Newtonsoft.Json.JsonProperty(Order = 4)]
        [DataMember]
        public DiscordLogin? Discord { get; set; }

        /// <summary>The user's Facebook Login identity, null if never linked.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [Newtonsoft.Json.JsonProperty(Order = 3)]
        [DataMember]
        public FacebookLogin? Facebook { get; set; }

        /// <summary>The user's GitHub identity (<c>GET /user</c> + <c>GET /user/emails</c>), null if never linked.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [Newtonsoft.Json.JsonProperty(Order = 5)]
        [DataMember]
        public GitHubLogin? GitHub { get; set; }

        /// <summary>The user's Google identity (token info + profile), null if never linked.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [Newtonsoft.Json.JsonProperty(Order = 0)]
        [DataMember]
        public GoogleObjects? Google { get; set; }

        /// <summary>The user's LinkedIn identity (the OIDC userinfo), null if never linked.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        [Newtonsoft.Json.JsonProperty(Order = 6)]
        [DataMember]
        public LinkedInLogin? LinkedIn { get; set; }

        /// <summary>
        /// The user's Microsoft (Entra ID / personal account) identity built from the verified id_token
        /// claims, null if never linked.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [Newtonsoft.Json.JsonProperty(Order = 1)]
        [DataMember]
        public MicrosoftUser? Microsoft { get; set; }

        /// <summary>The user's Reddit identity (the <c>/api/v1/me</c> user, no email), null if never linked.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        [Newtonsoft.Json.JsonProperty(Order = 10)]
        [DataMember]
        public RedditLogin? Reddit { get; set; }

        /// <summary>
        /// The user's Shopify customer as the Admin REST <c>Customer</c>, null if not linked. Its
        /// <c>Id</c> is the source of truth for the Shopify customer id; the legacy
        /// <c>Meta["ShopifyCustomerId"]</c> key is kept as a back-compat mirror only.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(12)]
        [Newtonsoft.Json.JsonProperty(Order = 12)]
        [DataMember]
        public global::AnointedAutomation.Shopify.Customer? Shopify { get; set; }

        /// <summary>
        /// The user's Shopify Customer Account API sign-in (the OIDC id_token claims), null if never signed in that
        /// way. Separate from <see cref="Shopify"/>, which is the store's Admin customer link.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(11)]
        [Newtonsoft.Json.JsonProperty(Order = 11)]
        [DataMember]
        public ShopifyCustomerAccountLogin? ShopifyCustomerAccount { get; set; }

        /// <summary>The user's Twitch identity (Get Users user + OIDC claims), null if never linked.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        [Newtonsoft.Json.JsonProperty(Order = 7)]
        [DataMember]
        public TwitchLogin? Twitch { get; set; }

        /// <summary>The user's Yahoo identity (the OIDC claims), null if never linked.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        [Newtonsoft.Json.JsonProperty(Order = 8)]
        [DataMember]
        public YahooLogin? Yahoo { get; set; }
    }
}
