// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Optimization.Logging;
using Xunit;

namespace AnointedAutomation.Webhooks.Tests
{
    /// <summary>
    /// Unit tests for intake: an incomplete envelope is rejected before the validator is called, the validator gets
    /// the original bytes, a false answer rejects the delivery, and a throwing validator is logged and rejected
    /// rather than taking the caller's process down.
    /// </summary>
    public class WebhookIntakeTests
    {
        /// <summary>
        /// Proves that an inconsistent result is refused where it is built: accepted carries no problems and rejected
        /// carries at least one, so a caller never reads a rejected result with nothing to report.
        /// </summary>
        [Fact]
        public void IntakeResult_Inconsistent_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new IntakeResult(IntakeOutcome.Accepted, new string[] { "not-authentic" }));
            Assert.Throws<ArgumentException>(
                () => new IntakeResult(IntakeOutcome.Rejected, Array.Empty<string>()));
            Assert.Throws<ArgumentNullException>(() => new IntakeResult(IntakeOutcome.Rejected, null!));
        }

        /// <summary>
        /// Proves that a complete, authentic delivery is accepted with no problems, so an accepted result carries
        /// nothing for the caller to act on.
        /// </summary>
        [Fact]
        public void Validate_Accepted_HasNoProblems()
        {
            WebhookDelivery delivery = Delivery("evt_ok", new byte[] { 1 });
            StubValidator validator = new StubValidator(true, false);

            IntakeResult result = WebhookIntake.Validate(delivery, validator);

            Assert.Equal(IntakeOutcome.Accepted, result.Outcome);
            Assert.Empty(result.Problems);
        }

        /// <summary>
        /// Proves that every incomplete field is reported at once, so a caller fixes the envelope in one pass instead
        /// of one run per field.
        /// </summary>
        [Fact]
        public void Validate_BlankSourceAndEmptyPayload_BothReported()
        {
            WebhookDelivery delivery = new WebhookDelivery(
                " ",
                "evt_incomplete",
                new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero),
                null,
                Array.Empty<byte>(),
                Headers());
            StubValidator validator = new StubValidator(true, false);

            IntakeResult result = WebhookIntake.Validate(delivery, validator);

            Assert.Equal(IntakeOutcome.Rejected, result.Outcome);
            Assert.Contains("blank-source", result.Problems);
            Assert.Contains("empty-payload", result.Problems);
            Assert.False(validator.Called);
        }

        /// <summary>
        /// Proves that a delivery with no delivery id is rejected without calling the validator, so a broken envelope
        /// never reaches the caller's signature check.
        /// </summary>
        [Fact]
        public void Validate_MissingDeliveryId_RejectedValidatorNotCalled()
        {
            WebhookDelivery delivery = Delivery(string.Empty, new byte[] { 1, 2, 3 });
            StubValidator validator = new StubValidator(true, false);

            IntakeResult result = WebhookIntake.Validate(delivery, validator);

            Assert.Equal(IntakeOutcome.Rejected, result.Outcome);
            Assert.Contains("blank-delivery-id", result.Problems);
            Assert.False(validator.Called, "the validator must not be called for an incomplete envelope.");
        }

        /// <summary>
        /// Proves that a null delivery or validator is a programming error that throws at the boundary, rather than a
        /// finding about data the caller never supplied.
        /// </summary>
        [Fact]
        public void Validate_NullArguments_Throw()
        {
            WebhookDelivery delivery = Delivery("evt_null", new byte[] { 1 });
            StubValidator validator = new StubValidator(true, false);

            Assert.Throws<ArgumentNullException>(() => WebhookIntake.Validate(null!, validator));
            Assert.Throws<ArgumentNullException>(() => WebhookIntake.Validate(delivery, null!));
        }

        /// <summary>
        /// Proves that a validator that refuses the payload rejects the delivery with a finding instead of an
        /// exception, so the caller sees why and never processes it.
        /// </summary>
        [Fact]
        public void Validate_ValidatorFalse_Rejected()
        {
            WebhookDelivery delivery = Delivery("evt_false", new byte[] { 9 });
            StubValidator validator = new StubValidator(false, false);

            IntakeResult result = WebhookIntake.Validate(delivery, validator);

            Assert.Equal(IntakeOutcome.Rejected, result.Outcome);
            Assert.Contains("not-authentic", result.Problems);
            Assert.True(validator.Called);
        }

        /// <summary>
        /// Proves that the validator receives the original payload bytes, window and all, so it checks what the
        /// provider sent instead of a re-serialized copy.
        /// </summary>
        [Fact]
        public void Validate_ValidatorReceivesOriginalBytes()
        {
            byte[] backing = new byte[] { 255, 0, 1, 2, 3, 254 };
            WebhookDelivery delivery = new WebhookDelivery(
                "acme",
                "evt_bytes",
                new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero),
                null,
                new ReadOnlyMemory<byte>(backing, 2, 3),
                Headers());
            StubValidator validator = new StubValidator(true, false);

            IntakeResult result = WebhookIntake.Validate(delivery, validator);

            Assert.Equal(IntakeOutcome.Accepted, result.Outcome);
            Assert.True(validator.Called);
            Assert.Equal(new byte[] { 1, 2, 3 }, validator.ReceivedPayload.ToArray());
        }

        /// <summary>
        /// Proves that any exception a caller's validator throws, such as a KeyNotFoundException on a missing header,
        /// is caught, logged at Warning and rejected with validator-error, as issue #1134 requires.
        /// </summary>
        [Fact]
        public void Validate_ValidatorThrowsKeyNotFound_RejectedValidatorError()
        {
            WebhookDelivery delivery = Delivery("evt_missing_header", new byte[] { 8 });
            MissingHeaderValidator validator = new MissingHeaderValidator();

            using LogStoreCapture capture = LogStoreCapture.Start();
            IntakeResult result = WebhookIntake.Validate(delivery, validator);

            Assert.Equal(IntakeOutcome.Rejected, result.Outcome);
            Assert.Contains("validator-error", result.Problems);
            LogMessage log = Assert.Single(capture.Entries);
            Assert.Equal(MessageType.Warning, log.messageType);
            Assert.Equal("System.Collections.Generic.KeyNotFoundException", log.ExceptionType);
        }

        /// <summary>
        /// Proves that a validator that throws is caught, logged at Warning with the source and delivery id only, and
        /// answered with the validator-error problem instead of the exception escaping.
        /// </summary>
        [Fact]
        public void Validate_ValidatorThrows_RejectedValidatorError()
        {
            WebhookDelivery delivery = Delivery("evt_throws", new byte[] { 7, 7, 7 });
            StubValidator validator = new StubValidator(true, true);

            using LogStoreCapture capture = LogStoreCapture.Start();
            IntakeResult result = WebhookIntake.Validate(delivery, validator);

            Assert.Equal(IntakeOutcome.Rejected, result.Outcome);
            Assert.Contains("validator-error", result.Problems);

            LogMessage log = Assert.Single(capture.Entries);
            Assert.Equal(MessageType.Warning, log.messageType);
            Assert.StartsWith("WebhookIntake.Validate: the payload validator threw.", log.Message);
            Assert.Equal("System.InvalidOperationException", log.ExceptionType);
            Assert.NotNull(log.StructuredProperties);
            Assert.Equal(2, log.StructuredProperties.Count);
            Assert.Equal("acme", log.StructuredProperties["source"]);
            Assert.Equal("evt_throws", log.StructuredProperties["deliveryId"]);
        }

        /// <summary>
        /// Builds a delivery with the source, id, time and payload a test names and empty headers.
        /// </summary>
        /// <param name="deliveryId">The delivery id to give it.</param>
        /// <param name="payload">The payload bytes to give it.</param>
        /// <returns>The delivery.</returns>
        private static WebhookDelivery Delivery(string deliveryId, byte[] payload)
        {
            return new WebhookDelivery(
                "acme",
                deliveryId,
                new DateTimeOffset(2026, 12, 16, 9, 30, 0, TimeSpan.Zero),
                new DateTimeOffset(2026, 12, 16, 9, 29, 58, TimeSpan.Zero),
                payload,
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

        /// <summary>
        /// A validator that reads a required header the delivery does not carry, so it throws the way a caller's
        /// validator does when a provider omits a header.
        /// </summary>
        private sealed class MissingHeaderValidator : IPayloadValidator
        {
            /// <summary>Reads a required header and throws when it is absent.</summary>
            /// <param name="payload">The original payload bytes.</param>
            /// <param name="headers">The headers that arrived with the payload.</param>
            /// <returns>True when the header has a value; never reached in the test.</returns>
            /// <exception cref="KeyNotFoundException">The required header is missing.</exception>
            public bool IsAuthentic(ReadOnlyMemory<byte> payload, IReadOnlyDictionary<string, string> headers)
            {
                string required = headers["x-signature"];
                return required.Length > 0;
            }
        }

        /// <summary>
        /// A validator a test drives: it answers what the test says, optionally throws, and records what it was
        /// handed.
        /// </summary>
        private sealed class StubValidator : IPayloadValidator
        {
            private readonly bool authentic;
            private readonly bool throwOnCall;

            /// <summary>
            /// Creates the stub.
            /// </summary>
            /// <param name="authentic">The answer to give.</param>
            /// <param name="throwOnCall">Whether to throw instead of answering.</param>
            internal StubValidator(bool authentic, bool throwOnCall)
            {
                this.authentic = authentic;
                this.throwOnCall = throwOnCall;
            }

            /// <summary>Gets whether the validator was called.</summary>
            internal bool Called { get; private set; }

            /// <summary>Gets the payload the validator was given, or an empty memory when it was never called.</summary>
            internal ReadOnlyMemory<byte> ReceivedPayload { get; private set; }

            /// <summary>Answers, throws, and records the payload it was given.</summary>
            /// <param name="payload">The original payload bytes.</param>
            /// <param name="headers">The headers that arrived with the payload.</param>
            /// <returns>The configured answer.</returns>
            /// <exception cref="InvalidOperationException">The stub was created to throw.</exception>
            public bool IsAuthentic(ReadOnlyMemory<byte> payload, IReadOnlyDictionary<string, string> headers)
            {
                Called = true;
                if (throwOnCall)
                {
                    throw new InvalidOperationException("the provider's verifier is broken.");
                }

                ReceivedPayload = payload;
                return authentic;
            }
        }
    }
}
