// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AnointedAutomation.Shopify;

public class ShopifyPaymentsDisputeEvidenceUpdate
{
    [JsonProperty("access_activity_log")]
    public string? AccessActivityLog { get; set; }

    [JsonProperty("cancellation_policy_disclosure")]
    public string? CancellationPolicyDisclosure { get; set; }

    [JsonProperty("cancellation_rebuttal")]
    public string? CancellationRebuttal { get; set; }

    [JsonProperty("customer_email_address")]
    public string? CustomerEmailAddress { get; set; }

    [JsonProperty("customer_first_name")]
    public string? CustomerFirstName { get; set; }

    [JsonProperty("customer_last_name")]
    public string? CustomerLastName { get; set; }

    [JsonProperty("refund_policy_disclosure")]
    public string? RefundPolicyDisclosure { get; set; }

    [JsonProperty("refund_refusal_explanation")]
    public string? RefundRefusalExplanation { get; set; }

    [JsonProperty("uncategorized_text")]
    public string? UncategorizedText { get; set; }
}