// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify shopify payments dispute evidence update.</summary>
public class ShopifyPaymentsDisputeEvidenceUpdate
{
    /// <summary>Gets or sets the access activity log.</summary>
    [JsonProperty("access_activity_log")]
    public string? AccessActivityLog { get; set; }

    /// <summary>Gets or sets the cancellation policy disclosure.</summary>
    [JsonProperty("cancellation_policy_disclosure")]
    public string? CancellationPolicyDisclosure { get; set; }

    /// <summary>Gets or sets the cancellation rebuttal.</summary>
    [JsonProperty("cancellation_rebuttal")]
    public string? CancellationRebuttal { get; set; }

    /// <summary>Gets or sets the customer email address.</summary>
    [JsonProperty("customer_email_address")]
    public string? CustomerEmailAddress { get; set; }

    /// <summary>Gets or sets the customer first name.</summary>
    [JsonProperty("customer_first_name")]
    public string? CustomerFirstName { get; set; }

    /// <summary>Gets or sets the customer last name.</summary>
    [JsonProperty("customer_last_name")]
    public string? CustomerLastName { get; set; }

    /// <summary>Gets or sets the refund policy disclosure.</summary>
    [JsonProperty("refund_policy_disclosure")]
    public string? RefundPolicyDisclosure { get; set; }

    /// <summary>Gets or sets the refund refusal explanation.</summary>
    [JsonProperty("refund_refusal_explanation")]
    public string? RefundRefusalExplanation { get; set; }

    /// <summary>Gets or sets the uncategorized text.</summary>
    [JsonProperty("uncategorized_text")]
    public string? UncategorizedText { get; set; }
}