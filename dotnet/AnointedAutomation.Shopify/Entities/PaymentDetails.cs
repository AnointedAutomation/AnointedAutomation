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
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("avs_result_code", Order = 0)]
    public string? AvsResultCode { get; set; }

    /// <summary>
    /// Details for payment methods that require additional buyer action to complete the order transaction.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(10)]
    [JsonProperty("buyer_action_info", Order = 10)]
    public object? BuyerActionInfo { get; set; }

    /// <summary>Gets or sets the credit card bin.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("credit_card_bin", Order = 1)]
    public string? CreditCardBin { get; set; }

    /// <summary>Gets or sets the credit card company.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(4)]
    [JsonProperty("credit_card_company", Order = 4)]
    public string? CreditCardCompany { get; set; }

    /// <summary>Gets or sets the credit card expiration month.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(7)]
    [JsonProperty("credit_card_expiration_month", Order = 7)]
    public int? CreditCardExpirationMonth { get; set; }

    /// <summary>Gets or sets the credit card expiration year.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(8)]
    [JsonProperty("credit_card_expiration_year", Order = 8)]
    public int? CreditCardExpirationYear { get; set; }

    /// <summary>Gets or sets the credit card name.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(5)]
    [JsonProperty("credit_card_name", Order = 5)]
    public string? CreditCardName { get; set; }

    /// <summary>Gets or sets the credit card number.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(3)]
    [JsonProperty("credit_card_number", Order = 3)]
    public string? CreditCardNumber { get; set; }

    /// <summary>Gets or sets the credit card wallet.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(6)]
    [JsonProperty("credit_card_wallet", Order = 6)]
    public string? CreditCardWallet { get; set; }

    /// <summary>Gets or sets the cvv result code.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(2)]
    [JsonProperty("cvv_result_code", Order = 2)]
    public string? CvvResultCode { get; set; }

    /// <summary>
    /// The name of the payment method used by the buyer to complete the order transaction.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(9)]
    [JsonProperty("payment_method_name", Order = 9)]
    public string? PaymentMethodName { get; set; }
}