// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.AiUseGuard;
using Xunit;

namespace AnointedAutomation.AiUseGuard.Tests
{
    /// <summary>Proves the policy checks every rule when it is built and returns the strategy of a category.</summary>
    public class RedactionPolicyTests
    {
        /// <summary>Proves a policy with no detector is rejected with a clear message.</summary>
        [Fact]
        public void Constructor_NoDetectors_ThrowsArgumentException()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => new RedactionPolicy(
                    Array.Empty<IDetector>(),
                    0.5,
                    MaskingKind.Label,
                    new Dictionary<string, MaskingKind>()));

            Assert.Contains("at least one detector", error.Message);
        }

        /// <summary>Proves two detectors of the same id are rejected.</summary>
        [Fact]
        public void Constructor_DuplicateDetectorId_ThrowsArgumentException()
        {
            IDetector[] detectors = new IDetector[]
            {
                new FakeDetector("pii.email", "email"),
                new FakeDetector("pii.email", "email")
            };

            ArgumentException error = Assert.Throws<ArgumentException>(
                () => new RedactionPolicy(detectors, 0.5, MaskingKind.Label, new Dictionary<string, MaskingKind>()));

            Assert.Contains("pii.email", error.Message);
        }

        /// <summary>Proves a negative minimum confidence is rejected.</summary>
        [Fact]
        public void Constructor_NegativeMinConfidence_ThrowsArgumentException()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => new RedactionPolicy(
                    new IDetector[] { new FakeDetector("pii.email", "email") },
                    -0.1,
                    MaskingKind.Label,
                    new Dictionary<string, MaskingKind>()));

            Assert.Equal("minConfidence", error.ParamName);
        }

        /// <summary>Proves a minimum confidence above 1 is rejected.</summary>
        [Fact]
        public void Constructor_MinConfidenceAboveOne_ThrowsArgumentException()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => new RedactionPolicy(
                    new IDetector[] { new FakeDetector("pii.email", "email") },
                    1.1,
                    MaskingKind.Label,
                    new Dictionary<string, MaskingKind>()));

            Assert.Equal("minConfidence", error.ParamName);
        }

        /// <summary>Proves an undetermined default strategy is rejected.</summary>
        [Fact]
        public void Constructor_UnknownDefaultStrategy_ThrowsArgumentException()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => new RedactionPolicy(
                    new IDetector[] { new FakeDetector("pii.email", "email") },
                    0.5,
                    MaskingKind.Unknown,
                    new Dictionary<string, MaskingKind>()));

            Assert.Equal("defaultStrategy", error.ParamName);
        }

        /// <summary>Proves an undetermined strategy in the map is rejected.</summary>
        [Fact]
        public void Constructor_UnknownStrategyInMap_ThrowsArgumentException()
        {
            Dictionary<string, MaskingKind> strategies = new Dictionary<string, MaskingKind>(StringComparer.Ordinal);
            strategies.Add("email", MaskingKind.Unknown);

            ArgumentException error = Assert.Throws<ArgumentException>(
                () => new RedactionPolicy(
                    new IDetector[] { new FakeDetector("pii.email", "email") },
                    0.5,
                    MaskingKind.Label,
                    strategies));

            Assert.Equal("categoryStrategies", error.ParamName);
        }

        /// <summary>Proves a strategy for a category no detector reports is rejected and the message names the category.</summary>
        [Fact]
        public void Constructor_UnknownCategoryInMap_ThrowsArgumentException()
        {
            Dictionary<string, MaskingKind> strategies = new Dictionary<string, MaskingKind>(StringComparer.Ordinal);
            strategies.Add("pastoral-care", MaskingKind.Label);

            ArgumentException error = Assert.Throws<ArgumentException>(
                () => new RedactionPolicy(
                    new IDetector[] { new FakeDetector("pii.email", "email") },
                    0.5,
                    MaskingKind.Label,
                    strategies));

            Assert.Contains("pastoral-care", error.Message);
        }

        /// <summary>Proves a mapped category gets its own kind.</summary>
        [Fact]
        public void StrategyFor_MappedCategory_ReturnsMappedKind()
        {
            Dictionary<string, MaskingKind> strategies = new Dictionary<string, MaskingKind>(StringComparer.Ordinal);
            strategies.Add("email", MaskingKind.Placeholder);

            RedactionPolicy policy = new RedactionPolicy(
                new IDetector[] { new FakeDetector("pii.email", "email") },
                0.5,
                MaskingKind.Label,
                strategies);

            Assert.Equal(MaskingKind.Placeholder, policy.StrategyFor("email"));
        }

        /// <summary>Proves an unmapped category gets the default kind.</summary>
        [Fact]
        public void StrategyFor_UnmappedCategory_ReturnsDefaultStrategy()
        {
            RedactionPolicy policy = new RedactionPolicy(
                new IDetector[] { new FakeDetector("pii.email", "email") },
                0.5,
                MaskingKind.Label,
                new Dictionary<string, MaskingKind>());

            Assert.Equal(MaskingKind.Label, policy.StrategyFor("phone"));
        }
    }
}
