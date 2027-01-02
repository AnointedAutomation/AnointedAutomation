// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//Stewarded by Alexander Fields

using System;
using Newtonsoft.Json;

namespace AnointedAutomation.Objects.GitHub
{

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
