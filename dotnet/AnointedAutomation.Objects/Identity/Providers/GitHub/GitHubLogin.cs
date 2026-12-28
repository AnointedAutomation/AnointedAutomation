// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using System.Collections.Generic;

namespace AnointedAutomation.Objects.GitHub
{
    /// <summary>
    /// What GitHub sign-in gives us: the <c>GET /user</c> user plus the <c>GET /user/emails</c> list. Stored at
    /// <c>User.SSO.GitHub</c>. Never holds an access token.
    /// </summary>
    public class GitHubLogin
    {
        /// <summary>The <c>GET /user/emails</c> response (needs the <c>user:email</c> scope).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [Newtonsoft.Json.JsonProperty(Order = 2)]
        public List<GitHubEmail>? Emails { get; set; }

        /// <summary>The <c>GET /user</c> response.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [Newtonsoft.Json.JsonProperty(Order = 0)]
        public GitHubUser? User { get; set; }

        /// <summary>
        /// The address from <c>GET /user/emails</c> that is BOTH <c>primary</c> and <c>verified</c>, null when there is none.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [Newtonsoft.Json.JsonProperty(Order = 1)]
        public string? VerifiedPrimaryEmail { get; set; }
    }
}
