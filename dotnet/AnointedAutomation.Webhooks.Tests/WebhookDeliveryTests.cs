// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Xunit;

namespace AnointedAutomation.Webhooks.Tests
{
    /// <summary>
    /// Unit tests for the envelope: a null argument is refused where it is built, every value the caller gave comes
    /// back unchanged, and a field that is merely empty is kept as data for intake to report.
    /// </summary>
    public class WebhookDeliveryTests
    {

        private const string AaDuplicateLiteral1 = "evt_1";
        /// <summary>
        /// Proves that an empty payload is accepted by the constructor, because it is data intake reports as a
        /// problem rather than a misuse of the envelope type.
        /// </summary>
        [Fact]
        public void Ctor_EmptyPayload_IsKeptAsData()
        {
            DateTimeOffset receivedAt = new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero);

            WebhookDelivery delivery = new WebhookDelivery(
                "acme",
                "evt_empty",
                receivedAt,
                receivedAt,
                Array.Empty<byte>(),
                Headers());

            Assert.True(delivery.Payload.IsEmpty);
            Assert.Equal(IntakeOutcome.Rejected, WebhookIntake.Validate(delivery, new AlwaysTrueValidator()).Outcome);
        }

        /// <summary>
        /// Proves that a null source, id or header set is a programming error that throws at the constructor, so a
        /// delivery always has an identity to be classified by.
        /// </summary>
        [Fact]
        public void Ctor_NullArgument_Throws()
        {
            DateTimeOffset receivedAt = new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero);

            Assert.Throws<ArgumentNullException>(
                () => new WebhookDelivery(null!, AaDuplicateLiteral1, receivedAt, null, new byte[] { 1 }, Headers()));
            Assert.Throws<ArgumentNullException>(
                () => new WebhookDelivery("acme", null!, receivedAt, null, new byte[] { 1 }, Headers()));
            Assert.Throws<ArgumentNullException>(
                () => new WebhookDelivery("acme", AaDuplicateLiteral1, receivedAt, null, new byte[] { 1 }, null!));
        }

        /// <summary>
        /// Proves that every part of the envelope the caller supplied comes back unchanged, including a payload that
        /// is a window into a larger buffer and an unknown sent-at.
        /// </summary>
        [Fact]
        public void Ctor_Values_RoundTrip()
        {
            byte[] backing = new byte[] { 9, 1, 2, 3, 9 };
            DateTimeOffset receivedAt = new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero);
            Dictionary<string, string> headers = new Dictionary<string, string>(StringComparer.Ordinal);
            headers.Add("x-provider", "acme");

            WebhookDelivery delivery = new WebhookDelivery(
                "acme",
                AaDuplicateLiteral1,
                receivedAt,
                null,
                new ReadOnlyMemory<byte>(backing, 1, 3),
                headers);

            Assert.Equal("acme", delivery.Source);
            Assert.Equal(AaDuplicateLiteral1, delivery.DeliveryId);
            Assert.Equal(receivedAt, delivery.ReceivedAt);
            Assert.Null(delivery.SentAt);
            Assert.Equal(new byte[] { 1, 2, 3 }, delivery.Payload.ToArray());
            Assert.Equal("acme", delivery.Headers["x-provider"]);
        }

        /// <summary>
        /// Builds the empty header set a delivery with no headers carries.
        /// </summary>
        /// <returns>An empty, ordinal header dictionary.</returns>
        private static IReadOnlyDictionary<string, string> Headers()
        {
            return new Dictionary<string, string>(StringComparer.Ordinal);
        }

        /// <summary>
        /// A validator that always answers yes, for the tests that are about the envelope and not about the check.
        /// </summary>
        private sealed class AlwaysTrueValidator : IPayloadValidator
        {
            /// <summary>
            /// Accepts every payload.
            /// </summary>
            /// <param name="payload">The original payload bytes.</param>
            /// <param name="headers">The headers that arrived with the payload.</param>
            /// <returns>Always true.</returns>
            public bool IsAuthentic(ReadOnlyMemory<byte> payload, IReadOnlyDictionary<string, string> headers)
            {
                return true;
            }
        }
    }
}
