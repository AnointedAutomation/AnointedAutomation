// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System.Collections.Generic;

namespace AnointedAutomation.Objects.Common
{
    /// <summary>
    /// Shared create-job body for a durable queued bulk operation: a list of items plus an optional
    /// human comment shown in status/list views. Collapses identical per-provider create requests into
    /// one generic; <typeparamref name="TItem"/> is the provider-specific item type.
    /// </summary>
    /// <typeparam name="TItem">The provider-specific work item type.</typeparam>
    public class BulkCallCreateRequest<TItem>
    {
        /// <summary>An optional human comment shown in the job's status and list views.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [Newtonsoft.Json.JsonProperty(Order = 1)]
        public string? Comment { get; set; }

        /// <summary>The work items to enqueue.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [Newtonsoft.Json.JsonProperty(Order = 0)]
        public List<TItem> Items { get; set; } = new List<TItem>();
    }
}
