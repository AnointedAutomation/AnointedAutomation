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

/// <summary>
/// An object representing a Shopify payment dispute evidence.
/// </summary>
public class ShopifyPaymentsDisputeEvidence : ShopifyObject
{
    /// <summary>Gets or sets the access activity log.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("access_activity_log", Order = -999)]
    public string? AccessActivityLog { get; set; }

    /// <summary>Gets or sets the billing address.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-984)]
    [JsonProperty("billing_address", Order = -984)]
    public ShopifyPaymentsDisputeEvidenceAddress? BillingAddress { get; set; }

    /// <summary>Gets or sets the cancellation policy disclosure.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
    [JsonProperty("cancellation_policy_disclosure", Order = -993)]
    public string? CancellationPolicyDisclosure { get; set; }

    /// <summary>Gets or sets the cancellation rebuttal.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
    [JsonProperty("cancellation_rebuttal", Order = -992)]
    public string? CancellationRebuttal { get; set; }

    /// <summary>Gets or sets the created at.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-987)]
    [JsonProperty("created_at", Order = -987)]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>Gets or sets the customer email address.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("customer_email_address", Order = -998)]
    public string? CustomerEmailAddress { get; set; }

    /// <summary>Gets or sets the customer first name.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("customer_first_name", Order = -997)]
    public string? CustomerFirstName { get; set; }

    /// <summary>Gets or sets the customer last name.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("customer_last_name", Order = -996)]
    public string? CustomerLastName { get; set; }

    /// <summary>Gets or sets the dispute evidence files.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-985)]
    [JsonProperty("dispute_evidence_files", Order = -985)]
    public ShopifyPaymentsDisputeEvidenceFiles? DisputeEvidenceFiles { get; set; }

    /// <summary>Gets or sets the fulfillments.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-983)]
    [JsonProperty("fulfillments", Order = -983)]
    public IEnumerable<ShopifyPaymentsDisputeEvidenceFulfillment>? Fulfillments { get; set; }

    /// <summary>Gets or sets the payments dispute ID.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("payments_dispute_id", Order = -1000)]
    public long? PaymentsDisputeId { get; set; }

    /// <summary>Gets or sets the product description.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-988)]
    [JsonProperty("product_description", Order = -988)]
    public ShopifyPaymentsDisputeEvidenceProductDescription? ProductDescription { get; set; }

    /// <summary>Gets or sets the refund policy disclosure.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-991)]
    [JsonProperty("refund_policy_disclosure", Order = -991)]
    public string? RefundPolicyDisclosure { get; set; }

    /// <summary>Gets or sets the refund refusal explanation.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-990)]
    [JsonProperty("refund_refusal_explanation", Order = -990)]
    public string? RefundRefusalExplanation { get; set; }

    /// <summary>Gets or sets the shipping address.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("shipping_address", Order = -994)]
    public ShopifyPaymentsDisputeEvidenceAddress? ShippingAddress { get; set; }

    /// <summary>Gets or sets the submitted.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-989)]
    [JsonProperty("submitted", Order = -989)]
    public bool? Submitted { get; set; }

    /// <summary>Gets or sets the uncategorized text.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("uncategorized_text", Order = -995)]
    public string? UncategorizedText { get; set; }

    /// <summary>Gets or sets the updated on.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-986)]
    [JsonProperty("updated_on", Order = -986)]
    public DateTimeOffset? UpdatedOn { get; set; }
}