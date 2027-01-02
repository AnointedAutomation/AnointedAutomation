// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Xunit;

namespace AnointedAutomation.Webhooks.Tests
{
    /// <summary>
    /// Unit tests for freshness classification: no receipt means new, a receipt for the same identity means
    /// duplicate, a delivery sent outside the replay window means expired whatever the store says, and a receipt for
    /// another identity is refused instead of quietly answering for the wrong delivery.
    /// </summary>
    public class DuplicateClassifierTests
    {

        private const string AaDuplicateLiteral1 = "evt_1";
        /// <summary>
        /// Proves that a receipt naming another delivery id is refused for the same reason, so a caller that passed
        /// the wrong receipt is told at once.
        /// </summary>
        [Fact]
        public void Classify_DifferentDeliveryId_PriorMismatchThrows()
        {
            WebhookDelivery delivery = Delivery(TimeSpan.FromSeconds(-30));
            ReceiptState prior = new ReceiptState("acme", "evt_2", delivery.ReceivedAt);

            Assert.Throws<ArgumentException>(
                () => DuplicateClassifier.Classify(delivery, prior, TimeSpan.FromMinutes(5)));
        }

        /// <summary>
        /// Proves that a replay window of zero or less is refused, because such a window would expire every delivery
        /// the provider dates and answer nothing.
        /// </summary>
        [Fact]
        public void Classify_InvalidMaxAge_Throws()
        {
            WebhookDelivery delivery = Delivery(TimeSpan.FromSeconds(-30));

            Assert.Throws<ArgumentOutOfRangeException>(
                () => DuplicateClassifier.Classify(delivery, null, TimeSpan.Zero));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => DuplicateClassifier.Classify(delivery, null, TimeSpan.FromSeconds(-1)));
        }

        /// <summary>
        /// Proves that a delivery the caller has no receipt for is new, even though the provider says when it sent
        /// it, so the first sighting is never mistaken for a replay.
        /// </summary>
        [Fact]
        public void Classify_NoPrior_New()
        {
            WebhookDelivery delivery = Delivery(TimeSpan.FromSeconds(-30));
            ReceiptState? prior = null;

            DeliveryFreshness freshness = DuplicateClassifier.Classify(delivery, prior, TimeSpan.FromMinutes(5));

            Assert.Equal(DeliveryFreshness.New, freshness);
        }

        /// <summary>
        /// Proves that a null delivery is a programming error at the boundary rather than a finding about data.
        /// </summary>
        [Fact]
        public void Classify_NullDelivery_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => DuplicateClassifier.Classify(null!, null, TimeSpan.FromMinutes(5)));
        }

        /// <summary>
        /// Proves that a delivery sent longer ago than the replay window is expired before the receipt is even
        /// consulted, so a replay of an old id is refused rather than processed as a duplicate.
        /// </summary>
        [Fact]
        public void Classify_OlderThanMaxAge_Expired()
        {
            WebhookDelivery delivery = Delivery(TimeSpan.FromMinutes(-10));
            ReceiptState prior = new ReceiptState(
                "acme",
                AaDuplicateLiteral1,
                delivery.ReceivedAt.AddMinutes(-9));

            DeliveryFreshness freshness = DuplicateClassifier.Classify(delivery, prior, TimeSpan.FromMinutes(5));

            Assert.Equal(DeliveryFreshness.Expired, freshness);
        }

        /// <summary>
        /// Proves that a receipt for the same source and delivery id makes the delivery a duplicate, so a redelivery
        /// of an id the caller already processed is recognized.
        /// </summary>
        [Fact]
        public void Classify_Prior_Duplicate()
        {
            WebhookDelivery delivery = Delivery(TimeSpan.FromSeconds(-30));
            ReceiptState prior = new ReceiptState(
                "acme",
                AaDuplicateLiteral1,
                delivery.ReceivedAt.AddMinutes(-2));

            DeliveryFreshness freshness = DuplicateClassifier.Classify(delivery, prior, TimeSpan.FromMinutes(5));

            Assert.Equal(DeliveryFreshness.Duplicate, freshness);
        }

        /// <summary>
        /// Proves that a receipt naming another source is refused, because the same id from two sources is two
        /// deliveries and the receipt answers for neither of them.
        /// </summary>
        [Fact]
        public void Classify_SameIdDifferentSource_PriorMismatchThrows()
        {
            WebhookDelivery delivery = Delivery(TimeSpan.FromSeconds(-30));
            ReceiptState prior = new ReceiptState("other-provider", AaDuplicateLiteral1, delivery.ReceivedAt);

            Assert.Throws<ArgumentException>(
                () => DuplicateClassifier.Classify(delivery, prior, TimeSpan.FromMinutes(5)));
        }

        /// <summary>
        /// Proves that a provider that did not say when it sent the delivery can never make it expired, because there
        /// is no age to compare with the window and a missing value is unknown, not zero.
        /// </summary>
        [Fact]
        public void Classify_UnknownSentAt_IsNotExpired()
        {
            WebhookDelivery delivery = new WebhookDelivery(
                "acme",
                AaDuplicateLiteral1,
                new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero),
                null,
                new byte[] { 1 },
                Headers());

            DeliveryFreshness freshness = DuplicateClassifier.Classify(delivery, null, TimeSpan.FromMinutes(5));

            Assert.Equal(DeliveryFreshness.New, freshness);
        }

        /// <summary>
        /// Proves that a receipt without an identity is refused where it is built, because it could never match a
        /// delivery.
        /// </summary>
        [Fact]
        public void ReceiptState_BlankIdentity_Throws()
        {
            DateTimeOffset seen = new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero);

            Assert.Throws<ArgumentNullException>(() => new ReceiptState(null!, AaDuplicateLiteral1, seen));
            Assert.Throws<ArgumentNullException>(() => new ReceiptState("acme", null!, seen));
            Assert.Throws<ArgumentException>(() => new ReceiptState(string.Empty, AaDuplicateLiteral1, seen));
            Assert.Throws<ArgumentException>(() => new ReceiptState("acme", " ", seen));
        }

        /// <summary>
        /// Builds a delivery dated <paramref name="sentAge"/> before it arrived, with empty headers.
        /// </summary>
        /// <param name="sentAge">How long before arrival the provider sent it; negative means in the past.</param>
        /// <returns>The delivery.</returns>
        private static WebhookDelivery Delivery(TimeSpan sentAge)
        {
            DateTimeOffset receivedAt = new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero);
            return new WebhookDelivery(
                "acme",
                AaDuplicateLiteral1,
                receivedAt,
                receivedAt + sentAge,
                new byte[] { 1 },
                Headers());
        }

        /// <summary>
        /// Builds the empty header set a delivery with no headers carries.
        /// </summary>
        /// <returns>An empty, ordinal header dictionary.</returns>
        private static IReadOnlyDictionary<string, string> Headers()
        {
            return new Dictionary<string, string>(StringComparer.Ordinal);
        }
    }
}
