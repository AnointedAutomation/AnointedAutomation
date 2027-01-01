// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Foundations
{
    /// <summary>
    /// What comparing an observed value against a prediction found: the prediction held,
    /// the observation refuted it, or the observation matched neither.
    /// </summary>
    public enum PredictionStatus
    {
        /// <summary>
        /// The observation is the expected observation.
        /// </summary>
        Predicted,

        /// <summary>
        /// The observation is the refuting observation.
        /// </summary>
        Refuted,

        /// <summary>
        /// The observation matches neither the expected nor the refuting observation.
        /// </summary>
        Unobserved
    }

    /// <summary>
    /// One prediction: the expected observation and the refuting observation, written before
    /// a test runs, compared after.
    /// </summary>
    /// <remarks>
    /// A prediction is data, never an exception: an observation that matches neither is
    /// <see cref="PredictionStatus.Unobserved"/>.
    /// </remarks>
    public sealed record Prediction
    {
        /// <summary>
        /// Creates the prediction and checks that the expected and refuting observations differ.
        /// </summary>
        /// <param name="id">The stable id.</param>
        /// <param name="description">What the prediction says, in plain words.</param>
        /// <param name="expectedObservation">The observation the prediction expects.</param>
        /// <param name="refutingObservation">The observation that would refute the prediction.</param>
        /// <exception cref="ArgumentException">A required text is null or white space, or the expected observation equals the refuting observation.</exception>
        public Prediction(string id, string description, string expectedObservation, string refutingObservation)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("A prediction requires an id.", nameof(id));
            }

            if (string.IsNullOrWhiteSpace(description))
            {
                throw new ArgumentException("A prediction requires a description.", nameof(description));
            }

            if (string.IsNullOrWhiteSpace(expectedObservation))
            {
                throw new ArgumentException("A prediction requires an expected observation.", nameof(expectedObservation));
            }

            if (string.IsNullOrWhiteSpace(refutingObservation))
            {
                throw new ArgumentException("A prediction requires a refuting observation.", nameof(refutingObservation));
            }

            if (string.Equals(expectedObservation, refutingObservation, StringComparison.Ordinal))
            {
                throw new ArgumentException(
                    "The expected observation and the refuting observation must differ, but both are '" + expectedObservation + "'.");
            }

            Id = id;
            Description = description;
            ExpectedObservation = expectedObservation;
            RefutingObservation = refutingObservation;
        }

        /// <summary>Gets what the prediction says.</summary>
        public string Description { get; }

        /// <summary>Gets the observation the prediction expects.</summary>
        public string ExpectedObservation { get; }

        /// <summary>Gets the stable id.</summary>
        public string Id { get; }

        /// <summary>Gets the observation that would refute the prediction.</summary>
        public string RefutingObservation { get; }

        /// <summary>
        /// Compares an observed value with the prediction. The expected observation predicts the
        /// prediction holds; the refuting observation refutes it; anything else is unobserved.
        /// </summary>
        /// <param name="observedObservation">The observed value.</param>
        /// <returns><see cref="PredictionStatus.Predicted"/>, <see cref="PredictionStatus.Refuted"/> or <see cref="PredictionStatus.Unobserved"/>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="observedObservation"/> is null.</exception>
        public PredictionStatus Check(string observedObservation)
        {
            if (observedObservation == null)
            {
                throw new ArgumentNullException(nameof(observedObservation));
            }

            if (string.Equals(observedObservation, ExpectedObservation, StringComparison.Ordinal))
            {
                return PredictionStatus.Predicted;
            }

            if (string.Equals(observedObservation, RefutingObservation, StringComparison.Ordinal))
            {
                return PredictionStatus.Refuted;
            }

            return PredictionStatus.Unobserved;
        }
    }
}
