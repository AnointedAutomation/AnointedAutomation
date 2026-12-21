// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using System;
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify payment sales channel.</summary>
public class PaymentSalesChannel: ShopifyObject
{
    /// <summary>Gets or sets the checkout.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("checkout", Order = -994)]
    public CheckoutSalesChannel? Checkout { get; set; }

    /// <summary>Gets or sets the credit card.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("credit_card", Order = -995)]
    public PaymentCreditCard? CreditCard { get; set; }

    /// <summary>Gets or sets the fraudulent.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("fraudulent", Order = -997)]
    public bool Fraudulent { get; set; }

    /// <summary>Gets or sets the next action.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("next_action", Order = -998)]
    public NextAction? NextAction { get; set; }

    /// <summary>Gets or sets the payment processing error message.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("payment_processing_error_message", Order = -999)]
    public object? PaymentProcessingErrorMessage { get; set; }

    /// <summary>Gets or sets the transaction.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("transaction", Order = -996)]
    public Transaction? Transaction { get; set; }

    /// <summary>Gets or sets the unique token.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("unique_token", Order = -1000)]
    public string? UniqueToken { get; set; }
}

/// <summary>Represents a Shopify next action.</summary>
public class NextAction
{
    /// <summary>Gets or sets the redirect URL.</summary>
    [JsonProperty("redirect_url")]
    public Uri? RedirectUrl { get; set; }
}