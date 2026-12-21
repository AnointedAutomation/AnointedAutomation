// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Webhooks
{
    /// <summary>
    /// What the caller already recorded about a delivery: the identity it saw first and when. The package holds no
    /// state, so this is a value the caller reads from and writes to its own store.
    /// </summary>
    public sealed class ReceiptState
    {
        /// <summary>
        /// Creates a receipt for a delivery the caller has already seen.
        /// </summary>
        /// <param name="source">The source of the recorded delivery.</param>
        /// <param name="deliveryId">The delivery id of the recorded delivery.</param>
        /// <param name="firstSeenAt">When the caller first recorded it.</param>
        /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="deliveryId"/> is
        /// null.</exception>
        /// <exception cref="ArgumentException"><paramref name="source"/> or <paramref name="deliveryId"/> is blank,
        /// because no receipt can name an identity it does not have.</exception>
        public ReceiptState(string source, string deliveryId, DateTimeOffset firstSeenAt)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(deliveryId);
            if (string.IsNullOrWhiteSpace(source))
            {
                throw new ArgumentException("The receipt needs a source.", nameof(source));
            }

            if (string.IsNullOrWhiteSpace(deliveryId))
            {
                throw new ArgumentException("The receipt needs a delivery id.", nameof(deliveryId));
            }

            Source = source;
            DeliveryId = deliveryId;
            FirstSeenAt = firstSeenAt;
        }

        /// <summary>Gets the delivery id of the recorded delivery.</summary>
        public string DeliveryId { get; }

        /// <summary>Gets when the caller first recorded the delivery.</summary>
        public DateTimeOffset FirstSeenAt { get; }

        /// <summary>Gets the source of the recorded delivery.</summary>
        public string Source { get; }
    }
}
