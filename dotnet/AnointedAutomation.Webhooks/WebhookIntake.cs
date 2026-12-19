// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.Webhooks
{
    /// <summary>
    /// Decides whether a delivery may be processed: the envelope fields first, then the caller's authenticity check
    /// on the original bytes. A problem in the caller's data is a <see cref="IntakeOutcome.Rejected"/> result with
    /// findings, never an exception; only a programming error (a null argument) throws.
    /// </summary>
    public static class WebhookIntake
    {
        /// <summary>
        /// Validates a delivery and, when the envelope is complete, asks <paramref name="validator"/> whether the
        /// payload is authentic. The validator always receives the original <see cref="WebhookDelivery.Payload"/>
        /// bytes, never a copy that has been re-serialized.
        /// </summary>
        /// <param name="delivery">The delivery to validate.</param>
        /// <param name="validator">The caller's authenticity check.</param>
        /// <returns><see cref="IntakeOutcome.Accepted"/> with no problems, or
        /// <see cref="IntakeOutcome.Rejected"/> with one problem per finding: <c>blank-source</c>,
        /// <c>blank-delivery-id</c>, <c>empty-payload</c>, <c>not-authentic</c> or
        /// <c>validator-error</c>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="delivery"/> or <paramref name="validator"/> is
        /// null.</exception>
        /// <remarks>A validator that throws is logged at Warning with the source and the delivery id only, never the
        /// payload or the headers, because both can carry a customer's data.</remarks>
        public static IntakeResult Validate(WebhookDelivery delivery, IPayloadValidator validator)
        {
            ArgumentNullException.ThrowIfNull(delivery);
            ArgumentNullException.ThrowIfNull(validator);

            List<string> problems = new List<string>();
            if (string.IsNullOrWhiteSpace(delivery.Source))
            {
                problems.Add("blank-source");
            }

            if (string.IsNullOrWhiteSpace(delivery.DeliveryId))
            {
                problems.Add("blank-delivery-id");
            }

            if (delivery.Payload.IsEmpty)
            {
                problems.Add("empty-payload");
            }

            if (problems.Count > 0)
            {
                return new IntakeResult(IntakeOutcome.Rejected, problems);
            }

            bool authentic;
            try
            {
                authentic = validator.IsAuthentic(delivery.Payload, delivery.Headers);
            }
            catch (Exception ex) when (ex.GetType() != typeof(OutOfMemoryException))
            {
                LogMessage.Warning(
                    "WebhookIntake.Validate: the payload validator threw.",
                    ex,
                    ("source", delivery.Source),
                    ("deliveryId", delivery.DeliveryId));
                return new IntakeResult(IntakeOutcome.Rejected, new string[] { "validator-error" });
            }

            if (!authentic)
            {
                return new IntakeResult(IntakeOutcome.Rejected, new string[] { "not-authentic" });
            }

            return new IntakeResult(IntakeOutcome.Accepted, Array.Empty<string>());
        }
    }

    /// <summary>
    /// What intake decided about one delivery.
    /// </summary>
    public enum IntakeOutcome
    {
        /// <summary>The envelope is complete and the payload authenticated; the delivery may be processed.</summary>
        Accepted,

        /// <summary>At least one problem was found; the delivery must not be processed.</summary>
        Rejected,
    }

    /// <summary>
    /// The immutable answer of <see cref="WebhookIntake.Validate"/>: the outcome and, when it is
    /// <see cref="IntakeOutcome.Rejected"/>, one problem per finding.
    /// </summary>
    public sealed class IntakeResult
    {
        /// <summary>
        /// Creates a result and checks that it is consistent: an accepted delivery has no problems, a rejected one
        /// has at least one.
        /// </summary>
        /// <param name="outcome">The decision.</param>
        /// <param name="problems">The findings; empty when <paramref name="outcome"/> is
        /// <see cref="IntakeOutcome.Accepted"/>.</param>
        /// <exception cref="ArgumentNullException"><paramref name="problems"/> is null.</exception>
        /// <exception cref="ArgumentException">The outcome and the problems disagree.</exception>
        public IntakeResult(IntakeOutcome outcome, IReadOnlyList<string> problems)
        {
            ArgumentNullException.ThrowIfNull(problems);
            if (outcome == IntakeOutcome.Accepted && problems.Count > 0)
            {
                throw new ArgumentException(
                    "An accepted delivery has no problems, but " + problems.Count + " were given.",
                    nameof(problems));
            }

            if (outcome == IntakeOutcome.Rejected && problems.Count == 0)
            {
                throw new ArgumentException("A rejected delivery needs at least one problem.", nameof(problems));
            }

            Outcome = outcome;
            Problems = new ReadOnlyCollection<string>(new List<string>(problems));
        }

        /// <summary>Gets the decision.</summary>
        public IntakeOutcome Outcome { get; }

        /// <summary>Gets the findings, in the order they were found; empty when accepted.</summary>
        public IReadOnlyList<string> Problems { get; }
    }
}
