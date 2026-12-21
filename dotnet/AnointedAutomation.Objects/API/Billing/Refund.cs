// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2025-07-02 11:48:25
//Stewarded by Alexander Fields

using System.Runtime.Serialization;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Objects.Billing
{
    /// <summary>
    /// Represents a refund for a payment across payment providers.
    /// Maps to Stripe Refund, PayPal Refund, Braintree Refund, and Checkout.com Refund.
    /// </summary>
    [System.Serializable]
    public class Refund
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Refund"/> class.
        /// </summary>
        public Refund()
        {
            this.Id = System.Guid.NewGuid().ToString();
            this.CreatedAt = System.DateTime.UtcNow;
            this.Status = TransactionStatus.Pending;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Refund"/> class with specified parameters.
        /// </summary>
        /// <param name="provider">The payment provider.</param>
        /// <param name="paymentIntentId">The original payment intent/transaction ID.</param>
        /// <param name="amount">The refund amount in smallest currency unit.</param>
        /// <param name="reason">The reason for the refund.</param>
        public Refund(PaymentProvider provider, string paymentIntentId, long amount, string reason)
        {
            this.Id = System.Guid.NewGuid().ToString();
            this.Provider = provider;
            this.PaymentIntentId = paymentIntentId ?? throw new System.ArgumentNullException(nameof(paymentIntentId));
            this.Amount = amount;
            this.Reason = reason;
            this.CreatedAt = System.DateTime.UtcNow;
            this.Status = TransactionStatus.Pending;
        }

        /// <summary>
        /// Gets or sets the refund amount in smallest currency unit.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [Newtonsoft.Json.JsonProperty(Order = 5)]
        [DataMember]
        public long Amount
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the creation timestamp.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(13)]
        [Newtonsoft.Json.JsonProperty(Order = 13)]
        [DataMember]
        public System.DateTime CreatedAt
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the currency code.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        [Newtonsoft.Json.JsonProperty(Order = 6)]
        [DataMember]
        public string? Currency
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the detailed reason description.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        [Newtonsoft.Json.JsonProperty(Order = 9)]
        [DataMember]
        public string? Description
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the failure reason if refund failed.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(12)]
        [Newtonsoft.Json.JsonProperty(Order = 12)]
        [DataMember]
        public string? FailureReason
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
        /// Gets or sets a value indicating whether this is a live mode refund.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(15)]
        [Newtonsoft.Json.JsonProperty(Order = 15)]
        [DataMember]
        public bool IsLiveMode
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets custom metadata as JSON string.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(11)]
        [Newtonsoft.Json.JsonProperty(Order = 11)]
        [DataMember]
        public string? Metadata
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the original payment intent/transaction ID.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [Newtonsoft.Json.JsonProperty(Order = 3)]
        [DataMember]
        public string? PaymentIntentId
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
        /// Gets or sets the provider's original charge/payment ID.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [Newtonsoft.Json.JsonProperty(Order = 4)]
        [DataMember]
        public string? ProviderChargeId
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the provider's refund ID.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [Newtonsoft.Json.JsonProperty(Order = 2)]
        [DataMember]
        public string? ProviderRefundId
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the reason for the refund.
        /// Common values: duplicate, fraudulent, requested_by_customer, etc.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        [Newtonsoft.Json.JsonProperty(Order = 8)]
        [DataMember]
        public string? Reason
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the receipt number for the refund.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        [Newtonsoft.Json.JsonProperty(Order = 10)]
        [DataMember]
        public string? ReceiptNumber
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the current status of the refund.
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
        [System.Text.Json.Serialization.JsonPropertyOrder(14)]
        [Newtonsoft.Json.JsonProperty(Order = 14)]
        [DataMember]
        public System.DateTime UpdatedAt
        {
            get; set;
        }
    }
}
