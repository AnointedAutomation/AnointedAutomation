// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using AnointedAutomation.AiUseGuard;
using AnointedAutomation.AiUseGuard.Detectors;
using Xunit;

namespace AnointedAutomation.AiUseGuard.Tests
{
    /// <summary>Tests the phone detector: the fixtures, the fixed confidences and the error paths.</summary>
    public sealed class PhoneDetectorTests
    {
        /// <summary>Proves every positive fixture is found once, with the expected number at its exact span.</summary>
        /// <param name="text">The text that holds a number.</param>
        /// <param name="expected">The exact number the text holds.</param>
        /// <param name="confidence">The fixed confidence of that written form.</param>
        [Theory]
        [MemberData(nameof(PiiFixtures.PhonePositives), MemberType = typeof(PiiFixtures))]
        public void Detect_TruePositiveFixtures_FindsEachWithExactSpan(
            string text,
            string expected,
            double confidence)
        {
            PhoneDetector detector = new PhoneDetector();

            IReadOnlyList<RedactionMatch> matches = detector.Detect(text);

            RedactionMatch match = Assert.Single(matches);
            Assert.Equal(expected, text.Substring(match.start, match.length));
            Assert.Equal(DetectorIds.Phone, match.DetectorId);
            Assert.Equal(RedactionCategory.Phone, match.category);
            Assert.Equal(confidence, match.confidence, 2);
        }

        /// <summary>Proves every look-alike fixture gives no match, so a date, an ISBN or a mixed form is not masked.</summary>
        /// <param name="text">The text that looks like a number.</param>
        [Theory]
        [MemberData(nameof(PiiFixtures.PhoneNegatives), MemberType = typeof(PiiFixtures))]
        public void Detect_LookAlikeFixtures_FindsNothing(string text)
        {
            PhoneDetector detector = new PhoneDetector();

            Assert.Empty(detector.Detect(text));
        }

        /// <summary>Proves a date around a valid number does not hide the number itself, because only an overlap rejects.</summary>
        [Fact]
        public void Detect_DateNearANumber_KeepsTheNumber()
        {
            PhoneDetector detector = new PhoneDetector();

            Assert.Single(detector.Detect("On 2024-05-06 call 555-234-5678."));
        }

        /// <summary>Proves an empty text gives no match instead of throwing.</summary>
        [Fact]
        public void Detect_EmptyText_ReturnsNoMatch()
        {
            PhoneDetector detector = new PhoneDetector();

            Assert.Empty(detector.Detect(string.Empty));
        }
    }
}
