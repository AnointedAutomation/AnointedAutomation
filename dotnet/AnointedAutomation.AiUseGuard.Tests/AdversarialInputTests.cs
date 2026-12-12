// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Diagnostics;
using System.Text;
using AnointedAutomation.AiUseGuard;
using AnointedAutomation.AiUseGuard.Detectors;
using Xunit;

namespace AnointedAutomation.AiUseGuard.Tests
{
    /// <summary>Tests that the generated patterns scan a large hostile input in linear time.</summary>
    public sealed class AdversarialInputTests
    {
        /// <summary>
        /// Proves each detector scans 1,048,576 characters of repeated <c>a.a.a@</c> and <c>1-1-1-</c> runs in under
        /// one second, so no pattern can backtrack catastrophically.
        /// </summary>
        [Fact]
        public void Detect_OneMegabyteAdversarialString_FinishesUnderOneSecond()
        {
            AssertScanUnderOneSecond(new EmailDetector(new EmailDetectorOptions(detectObfuscated: true)));
            AssertScanUnderOneSecond(new PhoneDetector());
            AssertScanUnderOneSecond(new SsnDetector(new SsnDetectorOptions(allowUndashed: true, useContextKeywords: true)));
        }

        /// <summary>Builds the hostile text, exactly 1,048,576 characters long.</summary>
        /// <returns>The hostile text.</returns>
        private static string BuildAdversarialText()
        {
            const int length = 1048576;
            StringBuilder builder = new StringBuilder(length);
            while (builder.Length < length)
            {
                builder.Append("a.a.a@1-1-1-");
            }

            return builder.ToString(0, length);
        }

        /// <summary>Runs one detector over the hostile text and asserts that it finishes in under one second.</summary>
        /// <param name="detector">The detector to run.</param>
        private static void AssertScanUnderOneSecond(IPiiDetector detector)
        {
            Stopwatch watch = Stopwatch.StartNew();
            detector.Detect(BuildAdversarialText());
            watch.Stop();

            Assert.True(
                watch.Elapsed < TimeSpan.FromSeconds(1),
                detector.Id + " took " + watch.Elapsed + " for the adversarial text.");
        }
    }
}
