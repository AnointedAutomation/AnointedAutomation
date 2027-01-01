// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.Foundations.Tests
{
    /// <summary>
    /// Unit tests for the prediction: the expected observation predicts the prediction,
    /// the refuting observation refutes it, and any other observation is unobserved.
    /// </summary>
    public class PredictionTests
    {
        /// <summary>
        /// Proves that the expected observation gives Predicted and the refuting observation gives Refuted.
        /// </summary>
        [Fact]
        public void Prediction_Check_FindsExpectedAndRefuting()
        {
            Prediction prediction = new Prediction(
                "sample-prediction",
                "A sample prediction.",
                "the widget is red",
                "the widget is blue");
            Assert.Equal(PredictionStatus.Predicted, prediction.Check("the widget is red"));
            Assert.Equal(PredictionStatus.Refuted, prediction.Check("the widget is blue"));
            Assert.Equal(PredictionStatus.Unobserved, prediction.Check("the widget is green"));
        }

        /// <summary>
        /// Proves that a null observation is refused.
        /// </summary>
        [Fact]
        public void Prediction_Check_NullObservation_Throws()
        {
            Prediction prediction = new Prediction(
                "sample-prediction",
                "A sample prediction.",
                "the widget is red",
                "the widget is blue");
            Assert.Throws<ArgumentNullException>(() => prediction.Check(null!));
        }

        /// <summary>
        /// Proves that a prediction whose expected and refuting observations are equal is refused.
        /// </summary>
        [Fact]
        public void Prediction_WithEqualObservations_Throws()
        {
            Assert.Throws<ArgumentException>(() => new Prediction(
                "sample-prediction",
                "A sample prediction.",
                "the widget is red",
                "the widget is red"));
        }
    }
}
