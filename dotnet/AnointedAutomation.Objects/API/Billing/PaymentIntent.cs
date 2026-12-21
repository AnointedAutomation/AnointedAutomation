// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2025-07-02 11:48:25
//Stewarded by Alexander Fields

using System.Runtime.Serialization;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Objects.Billing
{
    /// <summary>
    /// Represents a payment intent or order across payment providers.
    /// Maps to Stripe PaymentIntent, PayPal Order, Braintree Transaction, and Checkout.com Payment Request.
    /// </summary>
    [System.Serializable]
    public class PaymentIntent
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PaymentIntent"/> class.
        /// </summary>
        public PaymentIntent()
        {
            this.Id = System.Guid.NewGuid().ToString();
            this.CreatedAt = System.DateTime.UtcNow;
            this.Status = TransactionStatus.Pending;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="PaymentIntent"/> class with specified parameters.
        /// </summary>
        /// <param name="provider">The payment provider.</param>
        /// <param name="amount">The payment amount in smallest currency unit (cents, pence, etc.).</param>
        /// <param name="currency">The three-letter ISO currency code.</param>
        /// <param name="customerId">The customer ID from the payment provider.</param>
        /// <param name="description">Description of the payment.</param>
        public PaymentIntent(PaymentProvider provider, long amount, string currency, string customerId, string description)
        {
            this.Id = System.Guid.NewGuid().ToString();
            this.Provider = provider;
            this.Amount = amount;
            this.Currency = currency ?? throw new System.ArgumentNullException(nameof(currency));
            this.CustomerId = customerId;
            this.Description = description;
            this.CreatedAt = System.DateTime.UtcNow;
            this.Status = TransactionStatus.Pending;
        }

        /// <summary>
        /// Gets or sets the amount in smallest currency unit (cents, pence, etc.).
        /// For example, $10.00 USD would be 1000.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [Newtonsoft.Json.JsonProperty(Order = 3)]
        [DataMember]
        public long Amount
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the captured amount (for auth/capture flows).
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [Newtonsoft.Json.JsonProperty(Order = 4)]
        [DataMember]
        public long AmountCaptured
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the refunded amount.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [Newtonsoft.Json.JsonProperty(Order = 5)]
        [DataMember]
        public long AmountRefunded
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets whether the payment should be captured immediately or authorized only.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(12)]
        [Newtonsoft.Json.JsonProperty(Order = 12)]
        [DataMember]
        public bool CaptureImmediately
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the client secret for frontend confirmation (Stripe, Checkout.com).
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(11)]
        [Newtonsoft.Json.JsonProperty(Order = 11)]
        [DataMember]
        public string? ClientSecret
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the creation timestamp.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(16)]
        [Newtonsoft.Json.JsonProperty(Order = 16)]
        [DataMember]
        public System.DateTime CreatedAt
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the three-letter ISO currency code (e.g., "USD", "EUR", "GBP").
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        [Newtonsoft.Json.JsonProperty(Order = 6)]
        [DataMember]
        public string? Currency
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the customer ID from the payment provider.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        [Newtonsoft.Json.JsonProperty(Order = 8)]
        [DataMember]
        public string? CustomerId
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the description of the payment.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        [Newtonsoft.Json.JsonProperty(Order = 10)]
        [DataMember]
        public string? Description
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the error code from the provider.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(19)]
        [Newtonsoft.Json.JsonProperty(Order = 19)]
        [DataMember]
        public string? ErrorCode
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the error message if payment failed.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(18)]
        [Newtonsoft.Json.JsonProperty(Order = 18)]
        [DataMember]
        public string? ErrorMessage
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
        /// Gets or sets a value indicating whether this is a live mode transaction.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(20)]
        [Newtonsoft.Json.JsonProperty(Order = 20)]
        [DataMember]
        public bool IsLiveMode
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets custom metadata as JSON string.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(13)]
        [Newtonsoft.Json.JsonProperty(Order = 13)]
        [DataMember]
        public string? Metadata
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the payment method ID used.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        [Newtonsoft.Json.JsonProperty(Order = 9)]
        [DataMember]
        public string? PaymentMethodId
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
        /// Gets or sets the provider's payment intent/order ID.
        /// For example, Stripe's pi_xxx, PayPal's order ID, etc.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [Newtonsoft.Json.JsonProperty(Order = 2)]
        [DataMember]
        public string? ProviderPaymentId
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the receipt email address.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(14)]
        [Newtonsoft.Json.JsonProperty(Order = 14)]
        [DataMember]
        public string? ReceiptEmail
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the statement descriptor that appears on customer's statement.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(15)]
        [Newtonsoft.Json.JsonProperty(Order = 15)]
        [DataMember]
        public string? StatementDescriptor
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the current status of the payment.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        [Newtonsoft.Json.JsonProperty(Order = 7)]
        [DataMember]
        public TransactionStatus Status
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the last update timestamp.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(17)]
        [Newtonsoft.Json.JsonProperty(Order = 17)]
        [DataMember]
        public System.DateTime UpdatedAt
        {
            get; set;
        }
    }
}
