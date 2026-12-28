// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using System;
using Newtonsoft.Json;

namespace AnointedAutomation.Objects.GitHub
{
    /// <summary>
    /// GitHub's "Private User" object as <c>GET /user</c> returns it
    /// (<c>https://docs.github.com/en/rest/users/users#get-the-authenticated-user</c>). Field names follow GitHub's
    /// snake_case wire JSON. A token without <c>read:user</c> gets the "Public User" shape, so every private-only
    /// field is nullable and null when GitHub omits it.
    /// </summary>
    public class GitHubUser
    {
        /// <summary>The avatar URL.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [JsonProperty("avatar_url", Order = 4)]
        public string? AvatarUrl { get; set; }

        /// <summary>The bio, or null.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(26)]
        [JsonProperty("bio", Order = 26)]
        public string? Bio { get; set; }

        /// <summary>The blog URL, or null.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(21)]
        [JsonProperty("blog", Order = 21)]
        public string? Blog { get; set; }

        /// <summary>Whether the user is on GitHub Enterprise Cloud with data residency.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(41)]
        [JsonProperty("business_plus", Order = 41)]
        public bool? BusinessPlus { get; set; }

        /// <summary>Number of collaborators (private user only).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(38)]
        [JsonProperty("collaborators", Order = 38)]
        public int? Collaborators { get; set; }

        /// <summary>The company, or null.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(20)]
        [JsonProperty("company", Order = 20)]
        public string? Company { get; set; }

        /// <summary>When the account was created (UTC).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(32)]
        [JsonProperty("created_at", Order = 32)]
        public DateTime? CreatedAt { get; set; }

        /// <summary>Disk usage in KB (private user only).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(37)]
        [JsonProperty("disk_usage", Order = 37)]
        public int? DiskUsage { get; set; }

        /// <summary>The PUBLIC profile email, or null. Not proof of verification; see <see cref="GitHubLogin.VerifiedPrimaryEmail"/>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(23)]
        [JsonProperty("email", Order = 23)]
        public string? Email { get; set; }

        /// <summary>The events API URL template.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(15)]
        [JsonProperty("events_url", Order = 15)]
        public string? EventsUrl { get; set; }

        /// <summary>Number of followers.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(30)]
        [JsonProperty("followers", Order = 30)]
        public int? Followers { get; set; }

        /// <summary>The followers API URL.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        [JsonProperty("followers_url", Order = 8)]
        public string? FollowersUrl { get; set; }

        /// <summary>Number of accounts followed.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(31)]
        [JsonProperty("following", Order = 31)]
        public int? Following { get; set; }

        /// <summary>The following API URL template.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        [JsonProperty("following_url", Order = 9)]
        public string? FollowingUrl { get; set; }

        /// <summary>The gists API URL template.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        [JsonProperty("gists_url", Order = 10)]
        public string? GistsUrl { get; set; }

        /// <summary>The Gravatar id, or null.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [JsonProperty("gravatar_id", Order = 5)]
        public string? GravatarId { get; set; }

        /// <summary>Whether the user is hireable, or null.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(25)]
        [JsonProperty("hireable", Order = 25)]
        public bool? Hireable { get; set; }

        /// <summary>The profile page URL.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        [JsonProperty("html_url", Order = 7)]
        public string? HtmlUrl { get; set; }

        /// <summary>The user's numeric id (int64), stable across renames.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [JsonProperty("id", Order = 1)]
        public long? Id { get; set; }

        /// <summary>The LDAP distinguished name (GitHub Enterprise Server).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(42)]
        [JsonProperty("ldap_dn", Order = 42)]
        public string? LdapDn { get; set; }

        /// <summary>The location, or null.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(22)]
        [JsonProperty("location", Order = 22)]
        public string? Location { get; set; }

        /// <summary>The user's login (username).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [JsonProperty("login", Order = 0)]
        public string? Login { get; set; }

        /// <summary>The display name, or null.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(19)]
        [JsonProperty("name", Order = 19)]
        public string? Name { get; set; }

        /// <summary>The GraphQL node id.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [JsonProperty("node_id", Order = 3)]
        public string? NodeId { get; set; }

        /// <summary>The notification email, or null.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(24)]
        [JsonProperty("notification_email", Order = 24)]
        public string? NotificationEmail { get; set; }

        /// <summary>The organizations API URL.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(13)]
        [JsonProperty("organizations_url", Order = 13)]
        public string? OrganizationsUrl { get; set; }

        /// <summary>Owned private repositories (private user only).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(36)]
        [JsonProperty("owned_private_repos", Order = 36)]
        public int? OwnedPrivateRepos { get; set; }

        /// <summary>The user's plan (private user only).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(40)]
        [JsonProperty("plan", Order = 40)]
        public GitHubPlan? Plan { get; set; }

        /// <summary>Number of private gists (private user only).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(34)]
        [JsonProperty("private_gists", Order = 34)]
        public int? PrivateGists { get; set; }

        /// <summary>Number of public gists.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(29)]
        [JsonProperty("public_gists", Order = 29)]
        public int? PublicGists { get; set; }

        /// <summary>Number of public repositories.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(28)]
        [JsonProperty("public_repos", Order = 28)]
        public int? PublicRepos { get; set; }

        /// <summary>The received events API URL.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(16)]
        [JsonProperty("received_events_url", Order = 16)]
        public string? ReceivedEventsUrl { get; set; }

        /// <summary>The repositories API URL.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(14)]
        [JsonProperty("repos_url", Order = 14)]
        public string? ReposUrl { get; set; }

        /// <summary>Whether the user is a GitHub site administrator.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(18)]
        [JsonProperty("site_admin", Order = 18)]
        public bool? SiteAdmin { get; set; }

        /// <summary>The starred API URL template.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(11)]
        [JsonProperty("starred_url", Order = 11)]
        public string? StarredUrl { get; set; }

        /// <summary>The subscriptions API URL.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(12)]
        [JsonProperty("subscriptions_url", Order = 12)]
        public string? SubscriptionsUrl { get; set; }

        /// <summary>Total private repositories (private user only).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(35)]
        [JsonProperty("total_private_repos", Order = 35)]
        public int? TotalPrivateRepos { get; set; }

        /// <summary>The Twitter username, or null.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(27)]
        [JsonProperty("twitter_username", Order = 27)]
        public string? TwitterUsername { get; set; }

        /// <summary>Whether two-factor authentication is on (private user only).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(39)]
        [JsonProperty("two_factor_authentication", Order = 39)]
        public bool? TwoFactorAuthentication { get; set; }

        /// <summary>The account type (e.g. <c>User</c>).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(17)]
        [JsonProperty("type", Order = 17)]
        public string? Type { get; set; }

        /// <summary>When the account was last updated (UTC).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(33)]
        [JsonProperty("updated_at", Order = 33)]
        public DateTime? UpdatedAt { get; set; }

        /// <summary>The API URL of the user.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        [JsonProperty("url", Order = 6)]
        public string? Url { get; set; }

        /// <summary>The user view type (<c>public</c> or <c>private</c>).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [JsonProperty("user_view_type", Order = 2)]
        public string? UserViewType { get; set; }
    }

    /// <summary>The <c>plan</c> object of a GitHub private user.</summary>
    public class GitHubPlan
    {
        /// <summary>Number of collaborators the plan allows.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [JsonProperty("collaborators", Order = 0)]
        public int? Collaborators { get; set; }

        /// <summary>The plan name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [JsonProperty("name", Order = 1)]
        public string? Name { get; set; }

        /// <summary>Number of private repositories the plan allows.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [JsonProperty("private_repos", Order = 3)]
        public int? PrivateRepos { get; set; }

        /// <summary>The plan's storage space.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [JsonProperty("space", Order = 2)]
        public long? Space { get; set; }
    }
}
