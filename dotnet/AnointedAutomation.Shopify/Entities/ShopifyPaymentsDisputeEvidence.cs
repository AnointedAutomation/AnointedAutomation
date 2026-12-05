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
    /// <summary>Gets or sets the payments dispute ID.</summary>
    [JsonProperty("payments_dispute_id")]
    public long? PaymentsDisputeId { get; set; }

    /// <summary>Gets or sets the access activity log.</summary>
    [JsonProperty("access_activity_log")]
    public string? AccessActivityLog { get; set; }

    /// <summary>Gets or sets the customer email address.</summary>
    [JsonProperty("customer_email_address")]
    public string? CustomerEmailAddress { get; set; }

    /// <summary>Gets or sets the customer first name.</summary>
    [JsonProperty("customer_first_name")]
    public string? CustomerFirstName { get; set; }

    /// <summary>Gets or sets the customer last name.</summary>
    [JsonProperty("customer_last_name")]
    public string? CustomerLastName { get; set; }

    /// <summary>Gets or sets the uncategorized text.</summary>
    [JsonProperty("uncategorized_text")]
    public string? UncategorizedText { get; set; }

    /// <summary>Gets or sets the shipping address.</summary>
    [JsonProperty("shipping_address")]
    public ShopifyPaymentsDisputeEvidenceAddress? ShippingAddress { get; set; }

    /// <summary>Gets or sets the cancellation policy disclosure.</summary>
    [JsonProperty("cancellation_policy_disclosure")]
    public string? CancellationPolicyDisclosure { get; set; }

    /// <summary>Gets or sets the cancellation rebuttal.</summary>
    [JsonProperty("cancellation_rebuttal")]
    public string? CancellationRebuttal { get; set; }

    /// <summary>Gets or sets the refund policy disclosure.</summary>
    [JsonProperty("refund_policy_disclosure")]
    public string? RefundPolicyDisclosure { get; set; }

    /// <summary>Gets or sets the refund refusal explanation.</summary>
    [JsonProperty("refund_refusal_explanation")]
    public string? RefundRefusalExplanation { get; set; }

    /// <summary>Gets or sets the submitted.</summary>
    [JsonProperty("submitted")]
    public bool? Submitted { get; set; }

    /// <summary>Gets or sets the product description.</summary>
    [JsonProperty("product_description")]
    public ShopifyPaymentsDisputeEvidenceProductDescription? ProductDescription { get; set; }

    /// <summary>Gets or sets the created at.</summary>
    [JsonProperty("created_at")]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>Gets or sets the updated on.</summary>
    [JsonProperty("updated_on")]
    public DateTimeOffset? UpdatedOn { get; set; }

    /// <summary>Gets or sets the dispute evidence files.</summary>
    [JsonProperty("dispute_evidence_files")]
    public ShopifyPaymentsDisputeEvidenceFiles? DisputeEvidenceFiles { get; set; }

    /// <summary>Gets or sets the billing address.</summary>
    [JsonProperty("billing_address")]
    public ShopifyPaymentsDisputeEvidenceAddress? BillingAddress { get; set; }

    /// <summary>Gets or sets the fulfillments.</summary>
    [JsonProperty("fulfillments")]
    public IEnumerable<ShopifyPaymentsDisputeEvidenceFulfillment>? Fulfillments { get; set; }
}