// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Webhooks
{
    /// <summary>
    /// Decides whether a delivery is new, a replay of one the caller already has, or too old to trust, against
    /// receipt state the caller supplies. The identity of a delivery is the ordinal pair (source, delivery id), so the
    /// same id from two sources is two deliveries.
    /// </summary>
    public static class DuplicateClassifier
    {
        /// <summary>
        /// Classifies a delivery. Expired is checked first: when the provider said when it sent the delivery and that
        /// was more than <paramref name="maxAge"/> before it arrived, the delivery is <see cref="DeliveryFreshness.Expired"/>
        /// whatever the caller's store says. Otherwise a supplied <paramref name="prior"/> receipt makes it
        /// <see cref="DeliveryFreshness.Duplicate"/>, and no receipt makes it <see cref="DeliveryFreshness.New"/>.
        /// </summary>
        /// <param name="delivery">The delivery to classify.</param>
        /// <param name="prior">The caller's receipt for this identity, or null when the caller has none.</param>
        /// <param name="maxAge">The replay window: how long after <see cref="WebhookDelivery.SentAt"/> a delivery is
        /// still worth processing. Must be greater than zero.</param>
        /// <returns>The freshness of the delivery.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="delivery"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxAge"/> is zero or less.</exception>
        /// <exception cref="ArgumentException"><paramref name="prior"/> names a different source or delivery id, so
        /// it is a receipt for another delivery.</exception>
        public static DeliveryFreshness Classify(WebhookDelivery delivery, ReceiptState? prior, TimeSpan maxAge)
        {
            ArgumentNullException.ThrowIfNull(delivery);
            if (maxAge <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxAge),
                    "The replay window must be greater than zero, but it is " + maxAge + ".");
            }

            if (delivery.SentAt.HasValue && delivery.ReceivedAt - delivery.SentAt.Value > maxAge)
            {
                return DeliveryFreshness.Expired;
            }

            if (prior == null)
            {
                return DeliveryFreshness.New;
            }

            if (!string.Equals(prior.Source, delivery.Source, StringComparison.Ordinal)
                || !string.Equals(prior.DeliveryId, delivery.DeliveryId, StringComparison.Ordinal))
            {
                throw new ArgumentException(
                    "The prior receipt is for '" + prior.Source + "' / '" + prior.DeliveryId
                        + "', not for '" + delivery.Source + "' / '" + delivery.DeliveryId + "'.",
                    nameof(prior));
            }

            return DeliveryFreshness.Duplicate;
        }
    }

    /// <summary>
    /// How a delivery relates to what the caller has already seen.
    /// </summary>
    public enum DeliveryFreshness
    {
        /// <summary>No receipt exists for this identity; the delivery is seen for the first time.</summary>
        New,

        /// <summary>The caller already recorded this identity; the delivery is a replay.</summary>
        Duplicate,

        /// <summary>The provider sent it longer ago than the replay window allows.</summary>
        Expired,
    }
}
