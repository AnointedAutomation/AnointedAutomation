// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify payment details.</summary>
public class PaymentDetails
{
    /// <summary>Gets or sets the avs result code.</summary>
    [JsonProperty("avs_result_code")]
    public string? AvsResultCode { get; set; }

    /// <summary>Gets or sets the credit card bin.</summary>
    [JsonProperty("credit_card_bin")]
    public string? CreditCardBin { get; set; }

    /// <summary>Gets or sets the cvv result code.</summary>
    [JsonProperty("cvv_result_code")]
    public string? CvvResultCode { get; set; }

    /// <summary>Gets or sets the credit card number.</summary>
    [JsonProperty("credit_card_number")]
    public string? CreditCardNumber { get; set; }

    /// <summary>Gets or sets the credit card company.</summary>
    [JsonProperty("credit_card_company")]
    public string? CreditCardCompany { get; set; }

    /// <summary>Gets or sets the credit card name.</summary>
    [JsonProperty("credit_card_name")]
    public string? CreditCardName { get; set; }

    /// <summary>Gets or sets the credit card wallet.</summary>
    [JsonProperty("credit_card_wallet")]
    public string? CreditCardWallet { get; set; }

    /// <summary>Gets or sets the credit card expiration month.</summary>
    [JsonProperty("credit_card_expiration_month")]
    public int? CreditCardExpirationMonth { get; set; }

    /// <summary>Gets or sets the credit card expiration year.</summary>
    [JsonProperty("credit_card_expiration_year")]
    public int? CreditCardExpirationYear { get; set; }

    /// <summary>
    /// The name of the payment method used by the buyer to complete the order transaction.
    /// </summary>
    [JsonProperty("payment_method_name")]
    public string? PaymentMethodName { get; set; }

    /// <summary>
    /// Details for payment methods that require additional buyer action to complete the order transaction.
    /// </summary>
    [JsonProperty("buyer_action_info")]
    public object? BuyerActionInfo { get; set; }
}