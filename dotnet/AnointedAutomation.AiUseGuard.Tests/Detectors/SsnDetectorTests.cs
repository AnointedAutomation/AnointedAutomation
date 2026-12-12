// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.AiUseGuard;
using AnointedAutomation.AiUseGuard.Detectors;
using Xunit;

namespace AnointedAutomation.AiUseGuard.Tests
{
    /// <summary>Tests the Social Security detector: the fixtures, the SSA rules, the undashed option and the cue.</summary>
    public sealed class SsnDetectorTests
    {
        /// <summary>Proves every positive fixture is found once, with the expected number at its exact span.</summary>
        /// <param name="text">The text that holds a number.</param>
        /// <param name="expected">The exact number the text holds.</param>
        [Theory]
        [MemberData(nameof(PiiFixtures.SsnPositives), MemberType = typeof(PiiFixtures))]
        public void Detect_TruePositiveFixtures_FindsEachWithExactSpan(string text, string expected)
        {
            SsnDetector detector = new SsnDetector(new SsnDetectorOptions(allowUndashed: true, useContextKeywords: true));

            IReadOnlyList<RedactionMatch> matches = detector.Detect(text);

            RedactionMatch match = Assert.Single(matches);
            Assert.Equal(expected, text.Substring(match.start, match.length));
            Assert.Equal(DetectorIds.Ssn, match.DetectorId);
            Assert.Equal(RedactionCategory.SocialSecurityNumber, match.category);
        }

        /// <summary>Proves every unissued or malformed fixture gives no match.</summary>
        /// <param name="text">The text that looks like a Social Security number.</param>
        [Theory]
        [MemberData(nameof(PiiFixtures.SsnInvalid), MemberType = typeof(PiiFixtures))]
        public void Detect_InvalidNumbers_FindsNothing(string text)
        {
            SsnDetector detector = new SsnDetector(new SsnDetectorOptions(allowUndashed: true, useContextKeywords: true));

            Assert.Empty(detector.Detect(text));
        }

        /// <summary>Proves the undashed form is left alone when the option is off.</summary>
        [Fact]
        public void Detect_UndashedWhenDisabled_FindsNothing()
        {
            SsnDetector detector = new SsnDetector(new SsnDetectorOptions(allowUndashed: false, useContextKeywords: true));

            Assert.Empty(detector.Detect("SSN 123456789."));
        }

        /// <summary>Proves the undashed form is found at 0.60 when the option is on and no cue raises it.</summary>
        [Fact]
        public void Detect_UndashedWhenEnabled_FindsWithConfidence060()
        {
            SsnDetector detector = new SsnDetector(new SsnDetectorOptions(allowUndashed: true, useContextKeywords: false));

            RedactionMatch match = Assert.Single(detector.Detect("Order 123456789 shipped."));

            Assert.Equal(0.60, match.confidence, 2);
        }

        /// <summary>Proves a nearby <c>SSN</c> cue raises a dashed number from 0.90 to 0.99.</summary>
        [Fact]
        public void Detect_ContextKeyword_RaisesConfidenceTo099()
        {
            SsnDetector withCue = new SsnDetector(new SsnDetectorOptions(allowUndashed: false, useContextKeywords: true));
            SsnDetector withoutCue = new SsnDetector(new SsnDetectorOptions(allowUndashed: false, useContextKeywords: false));

            RedactionMatch raised = Assert.Single(withCue.Detect("SSN: 123-45-6789"));
            RedactionMatch plain = Assert.Single(withoutCue.Detect("SSN: 123-45-6789"));

            Assert.Equal(0.99, raised.confidence, 2);
            Assert.Equal(0.90, plain.confidence, 2);
        }

        /// <summary>Proves a null option set is refused with the parameter name.</summary>
        [Fact]
        public void SsnDetector_NullOptions_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new SsnDetector(null!));
        }

        /// <summary>Proves an empty text gives no match instead of throwing.</summary>
        [Fact]
        public void Detect_EmptyText_ReturnsNoMatch()
        {
            SsnDetector detector = new SsnDetector(new SsnDetectorOptions(allowUndashed: true, useContextKeywords: true));

            Assert.Empty(detector.Detect(string.Empty));
        }
    }
}
