// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>
/// An object representing a Shopify payments payout summary.
/// </summary>
public class ShopifyPaymentsPayoutSummary
{
    /// <summary>Gets or sets the adjustments fee amount.</summary>
    [JsonProperty("adjustments_fee_amount")]
    public decimal? AdjustmentsFeeAmount { get; set; }

    /// <summary>Gets or sets the adjustments gross amount.</summary>
    [JsonProperty("adjustments_gross_amount")]
    public decimal? AdjustmentsGrossAmount { get; set; }

    /// <summary>Gets or sets the charges fee amount.</summary>
    [JsonProperty("charges_fee_amount")]
    public decimal? ChargesFeeAmount { get; set; }

    /// <summary>Gets or sets the charges gross amount.</summary>
    [JsonProperty("charges_gross_amount")]
    public decimal? ChargesGrossAmount { get; set; }

    /// <summary>Gets or sets the refunds fee amount.</summary>
    [JsonProperty("refunds_fee_amount")]
    public decimal? RefundsFeeAmount { get; set; }

    /// <summary>Gets or sets the refunds gross amount.</summary>
    [JsonProperty("refunds_gross_amount")]
    public decimal? RefundsGrossAmount { get; set; }

    /// <summary>Gets or sets the reserved funds fee amount.</summary>
    [JsonProperty("reserved_funds_fee_amount")]
    public decimal? ReservedFundsFeeAmount { get; set; }

    /// <summary>Gets or sets the reserved funds gross amount.</summary>
    [JsonProperty("reserved_funds_gross_amount")]
    public decimal? ReservedFundsGrossAmount { get; set; }

    /// <summary>Gets or sets the retried payouts fee amount.</summary>
    [JsonProperty("retried_payouts_fee_amount")]
    public decimal? RetriedPayoutsFeeAmount { get; set; }

    /// <summary>Gets or sets the retried payouts gross amount.</summary>
    [JsonProperty("retried_payouts_gross_amount")]
    public decimal? RetriedPayoutsGrossAmount { get; set; }
}