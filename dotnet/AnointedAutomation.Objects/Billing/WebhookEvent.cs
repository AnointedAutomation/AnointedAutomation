// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2025-07-02 11:48:25
//Stewarded by Alexander Fields

using System.Runtime.Serialization;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Objects.Billing
{
    /// <summary>
    /// Represents a webhook event received from a payment provider.
    /// Provides a standardized structure for handling webhooks from Stripe, PayPal, Braintree, and Checkout.com.
    /// </summary>
    [System.Serializable]
    public class WebhookEvent
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="WebhookEvent"/> class.
        /// </summary>
        public WebhookEvent()
        {
            this.Id = System.Guid.NewGuid().ToString();
            this.CreatedAt = System.DateTime.UtcNow;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="WebhookEvent"/> class with specified parameters.
        /// </summary>
        /// <param name="provider">The payment provider that sent the webhook.</param>
        /// <param name="eventType">The type of event.</param>
        /// <param name="providerEventId">The event ID from the provider.</param>
        /// <param name="providerEventType">The original event type string from the provider.</param>
        /// <param name="resourceId">The ID of the related resource (payment, customer, etc.).</param>
        /// <param name="rawPayload">The raw JSON payload from the webhook.</param>
        public WebhookEvent(PaymentProvider provider, WebhookEventType eventType, string providerEventId,
            string providerEventType, string resourceId, string rawPayload)
        {
            this.Id = System.Guid.NewGuid().ToString();
            this.Provider = provider;
            this.EventType = eventType;
            this.ProviderEventId = providerEventId;
            this.ProviderEventType = providerEventType;
            this.ResourceId = resourceId;
            this.RawPayload = rawPayload;
            this.CreatedAt = System.DateTime.UtcNow;
            this.IsProcessed = false;
        }

        /// <summary>
        /// Gets or sets the time when the webhook was created/received.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        [Newtonsoft.Json.JsonProperty(Order = 7)]
        [DataMember]
        public System.DateTime CreatedAt
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the normalized event type.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [Newtonsoft.Json.JsonProperty(Order = 2)]
        [DataMember]
        public WebhookEventType EventType
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the unique identifier for this webhook event.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [Newtonsoft.Json.JsonProperty(Order = 0)]
        [DataMember]
        public string Id
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets a value indicating whether this webhook has been processed.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        [Newtonsoft.Json.JsonProperty(Order = 8)]
        [DataMember]
        public bool IsProcessed
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the time when the webhook was processed.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        [Newtonsoft.Json.JsonProperty(Order = 9)]
        [DataMember]
        public System.DateTime ProcessedAt
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets any error message if processing failed.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(10)]
        [Newtonsoft.Json.JsonProperty(Order = 10)]
        [DataMember]
        public string? ProcessingError
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the payment provider that sent this webhook.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [Newtonsoft.Json.JsonProperty(Order = 1)]
        [DataMember]
        public PaymentProvider Provider
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the original event ID from the payment provider.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [Newtonsoft.Json.JsonProperty(Order = 3)]
        [DataMember]
        public string? ProviderEventId
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the original event type string from the payment provider.
        /// For example, "payment_intent.succeeded" for Stripe or "PAYMENT.CAPTURE.COMPLETED" for PayPal.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [Newtonsoft.Json.JsonProperty(Order = 4)]
        [DataMember]
        public string? ProviderEventType
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the raw JSON payload from the webhook for custom processing.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        [Newtonsoft.Json.JsonProperty(Order = 6)]
        [DataMember]
        public string? RawPayload
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the ID of the related resource (payment intent, customer, subscription, etc.).
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [Newtonsoft.Json.JsonProperty(Order = 5)]
        [DataMember]
        public string? ResourceId
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the webhook signature for verification.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(11)]
        [Newtonsoft.Json.JsonProperty(Order = 11)]
        [DataMember]
        public string? Signature
        {
            get; set;
        }
    }
}
