// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2025-07-02 11:48:25
//Stewarded by Alexander Fields

using System.Runtime.Serialization;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Objects.Billing
{
    /// <summary>
    /// Represents a tokenized payment method stored with a payment provider.
    /// Maps to Stripe PaymentMethod, PayPal Vault, Braintree PaymentMethod, and Checkout.com Instrument.
    /// </summary>
    [System.Serializable]
    public class PaymentMethodToken
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PaymentMethodToken"/> class.
        /// </summary>
        public PaymentMethodToken()
        {
            this.Id = System.Guid.NewGuid().ToString();
            this.CreatedAt = System.DateTime.UtcNow;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="PaymentMethodToken"/> class with specified parameters.
        /// </summary>
        /// <param name="provider">The payment provider.</param>
        /// <param name="customerId">The customer ID this payment method belongs to.</param>
        /// <param name="paymentType">The type of payment method.</param>
        public PaymentMethodToken(PaymentProvider provider, string customerId, PaymentType paymentType)
        {
            this.Id = System.Guid.NewGuid().ToString();
            this.Provider = provider;
            this.CustomerId = customerId;
            this.PaymentType = paymentType;
            this.CreatedAt = System.DateTime.UtcNow;
        }

        /// <summary>
        /// Gets or sets the bank name for bank account payment methods.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(12)]
        [Newtonsoft.Json.JsonProperty(Order = 12)]
        [DataMember]
        public string? BankName
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the billing address associated with this payment method.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(14)]
        [Newtonsoft.Json.JsonProperty(Order = 14)]
        [DataMember]
        public Address? BillingAddress
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the card brand (Visa, MasterCard, Amex, etc.) for card payments.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [Newtonsoft.Json.JsonProperty(Order = 5)]
        [DataMember]
        public string? CardBrand
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the cardholder name.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        [Newtonsoft.Json.JsonProperty(Order = 9)]
        [DataMember]
        public string? CardholderName
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the card's issuing country code.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(11)]
        [Newtonsoft.Json.JsonProperty(Order = 11)]
        [DataMember]
        public string? Country
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the creation timestamp.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(19)]
        [Newtonsoft.Json.JsonProperty(Order = 19)]
        [DataMember]
        public System.DateTime CreatedAt
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the customer ID this payment method belongs to.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [Newtonsoft.Json.JsonProperty(Order = 3)]
        [DataMember]
        public string? CustomerId
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the card expiration month (1-12).
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        [Newtonsoft.Json.JsonProperty(Order = 7)]
        [DataMember]
        public int ExpirationMonth
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the card expiration year (4-digit).
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        [Newtonsoft.Json.JsonProperty(Order = 8)]
        [DataMember]
        public int ExpirationYear
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the fingerprint/unique identifier for this card across customers.
        /// Used for fraud detection and preventing duplicate cards.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(15)]
        [Newtonsoft.Json.JsonProperty(Order = 15)]
        [DataMember]
        public string? Fingerprint
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the card funding type (credit, debit, prepaid).
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        [Newtonsoft.Json.JsonProperty(Order = 10)]
        [DataMember]
        public string? Funding
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the internal unique identifier.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [Newtonsoft.Json.JsonProperty(Order = 0)]
        [DataMember]
        public string Id
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets a value indicating whether this is the default payment method for the customer.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(16)]
        [Newtonsoft.Json.JsonProperty(Order = 16)]
        [DataMember]
        public bool IsDefault
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets a value indicating whether this is a live mode payment method.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(20)]
        [Newtonsoft.Json.JsonProperty(Order = 20)]
        [DataMember]
        public bool IsLiveMode
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets a value indicating whether this payment method is reusable.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(17)]
        [Newtonsoft.Json.JsonProperty(Order = 17)]
        [DataMember]
        public bool IsReusable
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the last four digits of the card or account.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        [Newtonsoft.Json.JsonProperty(Order = 6)]
        [DataMember]
        public string? Last4
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets custom metadata as JSON string.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(18)]
        [Newtonsoft.Json.JsonProperty(Order = 18)]
        [DataMember]
        public string? Metadata
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the type of payment method.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [Newtonsoft.Json.JsonProperty(Order = 4)]
        [DataMember]
        public PaymentType PaymentType
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the payment provider.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [Newtonsoft.Json.JsonProperty(Order = 1)]
        [DataMember]
        public PaymentProvider Provider
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the provider's payment method ID/token.
        /// For example, Stripe's pm_xxx, Braintree's payment method token, etc.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [Newtonsoft.Json.JsonProperty(Order = 2)]
        [DataMember]
        public string? ProviderPaymentMethodId
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the bank routing number for ACH payments.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(13)]
        [Newtonsoft.Json.JsonProperty(Order = 13)]
        [DataMember]
        public string? RoutingNumber
        {
            get; set;
        }
    }
}
