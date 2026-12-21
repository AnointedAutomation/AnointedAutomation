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
    /// <summary>Gets or sets the unique token.</summary>
    [JsonProperty("unique_token")]
    public string? UniqueToken { get; set; }

    /// <summary>Gets or sets the payment processing error message.</summary>
    [JsonProperty("payment_processing_error_message")]
    public object? PaymentProcessingErrorMessage { get; set; }

    /// <summary>Gets or sets the next action.</summary>
    [JsonProperty("next_action")]
    public NextAction? NextAction { get; set; }

    /// <summary>Gets or sets the fraudulent.</summary>
    [JsonProperty("fraudulent")]
    public bool Fraudulent { get; set; }

    /// <summary>Gets or sets the transaction.</summary>
    [JsonProperty("transaction")]
    public Transaction? Transaction { get; set; }

    /// <summary>Gets or sets the credit card.</summary>
    [JsonProperty("credit_card")]
    public PaymentCreditCard? CreditCard { get; set; }

    /// <summary>Gets or sets the checkout.</summary>
    [JsonProperty("checkout")]
    public CheckoutSalesChannel? Checkout { get; set; }
}

/// <summary>Represents a Shopify next action.</summary>
public class NextAction
{
    /// <summary>Gets or sets the redirect URL.</summary>
    [JsonProperty("redirect_url")]
    public Uri? RedirectUrl { get; set; }
}