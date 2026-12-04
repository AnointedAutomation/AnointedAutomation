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

/// <summary>Represents a Shopify shopify payments dispute evidence files.</summary>
public class ShopifyPaymentsDisputeEvidenceFiles
{
    /// <summary>Gets or sets the cancellation policy file ID.</summary>
    [JsonProperty("cancellation_policy_file_id")]
    public long? CancellationPolicyFileId { get; set; }

    /// <summary>Gets or sets the customer communication file ID.</summary>
    [JsonProperty("customer_communication_file_id")]
    public long? CustomerCommunicationFileId { get; set; }

    /// <summary>Gets or sets the customer signature file ID.</summary>
    [JsonProperty("customer_signature_file_id")]
    public long? CustomerSignatureFileId { get; set; }

    /// <summary>Gets or sets the refund policy file ID.</summary>
    [JsonProperty("refund_policy_file_id")]
    public long? RefundPolicyFileId { get; set; }

    /// <summary>Gets or sets the service documentation file ID.</summary>
    [JsonProperty("service_documentation_file_id")]
    public long? ServiceDocumentationFileId { get; set; }

    /// <summary>Gets or sets the shipping documentation file ID.</summary>
    [JsonProperty("shipping_documentation_file_id")]
    public long? ShippingDocumentationFileId { get; set; }

    /// <summary>Gets or sets the uncategorized file ID.</summary>
    [JsonProperty("uncategorized_file_id")]
    public long? UncategorizedFileId { get; set; }
}