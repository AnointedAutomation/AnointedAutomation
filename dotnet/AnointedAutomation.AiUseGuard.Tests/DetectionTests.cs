// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.AiUseGuard;
using Xunit;

namespace AnointedAutomation.AiUseGuard.Tests
{
    /// <summary>Proves a detection rejects a malformed span or confidence and keeps a valid one.</summary>
    public class DetectionTests
    {
        /// <summary>Proves a detection that covers no character is rejected.</summary>
        [Fact]
        public void Constructor_ZeroLength_ThrowsArgumentException()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => new Detection("email", "pii.email", 0, 0, 0.9, 1));

            Assert.Equal("length", error.ParamName);
        }

        /// <summary>Proves a confidence above 1 is rejected.</summary>
        [Fact]
        public void Constructor_ConfidenceAboveOne_ThrowsArgumentException()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => new Detection("email", "pii.email", 0, 3, 1.1, 1));

            Assert.Equal("confidence", error.ParamName);
        }

        /// <summary>Proves a detection without a category is rejected.</summary>
        [Fact]
        public void Constructor_EmptyCategory_ThrowsArgumentException()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => new Detection(string.Empty, "pii.email", 0, 3, 0.9, 1));

            Assert.Equal("category", error.ParamName);
        }

        /// <summary>Proves a valid detection keeps every value the caller gave.</summary>
        [Fact]
        public void Constructor_ValidValues_KeepsEveryValue()
        {
            Detection detection = new Detection("ssn", "pii.ssn", 5, 11, 0.9, 7);

            Assert.Equal("ssn", detection.Category);
            Assert.Equal("pii.ssn", detection.DetectorId);
            Assert.Equal(5, detection.Start);
            Assert.Equal(11, detection.Length);
            Assert.Equal(0.9, detection.Confidence);
            Assert.Equal(7, detection.Strictness);
        }
    }
}
