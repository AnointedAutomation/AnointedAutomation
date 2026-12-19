// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Webhooks
{
    /// <summary>
    /// One webhook delivery exactly as the transport handed it over: who sent it, which delivery it is, when it was
    /// received, when the provider says it was sent, the payload bytes and the headers. The package never reads a
    /// clock, so both instants come from the caller.
    /// </summary>
    public sealed class WebhookDelivery
    {
        /// <summary>
        /// Creates a delivery envelope. The required fields are checked by <see cref="WebhookIntake"/>, which reports
        /// them as problems rather than refusing the envelope, so one bad field never hides the rest.
        /// </summary>
        /// <param name="source">The provider or channel the delivery came from, for example <c>stripe</c>. Two
        /// deliveries with the same id but different sources are two deliveries.</param>
        /// <param name="deliveryId">The provider's id for this delivery, unique within <paramref name="source"/>.</param>
        /// <param name="receivedAt">When this process received the delivery.</param>
        /// <param name="sentAt">When the provider sent the delivery, or null when it did not say.</param>
        /// <param name="payload">The raw body bytes the provider sent, never a re-serialized copy.</param>
        /// <param name="headers">The headers that arrived with the payload. Never null; an empty dictionary when the
        /// transport had none.</param>
        /// <exception cref="ArgumentNullException"><paramref name="source"/>, <paramref name="deliveryId"/> or
        /// <paramref name="headers"/> is null.</exception>
        public WebhookDelivery(
            string source,
            string deliveryId,
            DateTimeOffset receivedAt,
            DateTimeOffset? sentAt,
            ReadOnlyMemory<byte> payload,
            IReadOnlyDictionary<string, string> headers)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(deliveryId);
            ArgumentNullException.ThrowIfNull(headers);

            Source = source;
            DeliveryId = deliveryId;
            ReceivedAt = receivedAt;
            SentAt = sentAt;
            Payload = payload;
            Headers = headers;
        }

        /// <summary>Gets the provider's id for this delivery, unique within <see cref="Source"/>.</summary>
        public string DeliveryId { get; }

        /// <summary>Gets the headers that arrived with the payload.</summary>
        public IReadOnlyDictionary<string, string> Headers { get; }

        /// <summary>Gets the raw payload bytes the provider sent.</summary>
        public ReadOnlyMemory<byte> Payload { get; }

        /// <summary>Gets when this process received the delivery.</summary>
        public DateTimeOffset ReceivedAt { get; }

        /// <summary>Gets when the provider sent the delivery, or null when it did not say.</summary>
        public DateTimeOffset? SentAt { get; }

        /// <summary>Gets the provider or channel the delivery came from.</summary>
        public string Source { get; }
    }
}
