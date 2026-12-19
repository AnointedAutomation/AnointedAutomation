// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Xunit;

namespace AnointedAutomation.Webhooks.Tests
{
    /// <summary>
    /// Proves that the README tells the truth: the quick start compiles and runs as written, so a reader who pastes
    /// the block gets the answers it prints.
    /// </summary>
    public class ReadmeExampleTests
    {
        /// <summary>
        /// Proves that the README quick start compiles and runs: the delivery authenticates, the unseen id classifies
        /// as new, and the second transient failure is answered with a two second wait.
        /// </summary>
        [Fact]
        public void ReadmeExample_Compiles_AndRuns()
        {
            // Keep in step with README.md "Quick start".
            byte[] body = Encoding.UTF8.GetBytes("{\"orderId\":\"A-1001\"}");
            Dictionary<string, string> headers = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "x-content-sha256", Convert.ToHexString(SHA256.HashData(body)).ToLowerInvariant() },
            };

            WebhookDelivery delivery = new WebhookDelivery(
                "acme",
                "evt_8f2c1a",
                new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero),
                new DateTimeOffset(2026, 12, 16, 9, 29, 58, TimeSpan.Zero),
                body,
                headers);

            // 1. May this delivery be processed at all?
            IntakeResult intake = WebhookIntake.Validate(delivery, new ContentDigestValidator());
            Console.WriteLine(intake.Outcome); // Accepted

            // 2. Have I seen it before? Your store lookup returns null for an id it has never recorded.
            ReceiptState? prior = null;
            DeliveryFreshness freshness = DuplicateClassifier.Classify(delivery, prior, TimeSpan.FromMinutes(5));
            Console.WriteLine(freshness); // New

            // 3. What happens after a failed try?
            RetryPolicy policy = new RetryPolicy(5, TimeSpan.FromSeconds(1), TimeSpan.FromMinutes(1));
            RetryDecision decision = RetryPlanner.Plan(policy, 2, FailureKind.Transient);
            Console.WriteLine(decision.Action + " in " + decision.Delay); // RetryAfter in 00:00:02

            Assert.Equal(IntakeOutcome.Accepted, intake.Outcome);
            Assert.Empty(intake.Problems);
            Assert.Equal(DeliveryFreshness.New, freshness);
            Assert.Equal(RetryAction.RetryAfter, decision.Action);
            Assert.Equal(TimeSpan.FromSeconds(2), decision.Delay);
            Assert.Equal("transient", decision.Reason);
        }

        /// <summary>
        /// The validator the README shows: it compares the digest header against the SHA-256 of the bytes it was
        /// given, so it checks what the provider sent.
        /// </summary>
        private sealed class ContentDigestValidator : IPayloadValidator
        {
            /// <summary>
            /// Answers whether the digest header matches the payload.
            /// </summary>
            /// <param name="payload">The original payload bytes.</param>
            /// <param name="headers">The headers that arrived with the payload.</param>
            /// <returns>True when the header is present and matches.</returns>
            public bool IsAuthentic(ReadOnlyMemory<byte> payload, IReadOnlyDictionary<string, string> headers)
            {
                string? provided;
                if (!headers.TryGetValue("x-content-sha256", out provided))
                {
                    return false;
                }

                return string.Equals(provided, DigestOf(payload), StringComparison.Ordinal);
            }

            private static string DigestOf(ReadOnlyMemory<byte> payload)
            {
                byte[] hash = SHA256.HashData(payload.Span);
                return Convert.ToHexString(hash).ToLowerInvariant();
            }
        }
    }
}
