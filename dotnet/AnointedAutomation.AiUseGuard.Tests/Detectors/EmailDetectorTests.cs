// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.AiUseGuard;
using AnointedAutomation.AiUseGuard.Detectors;
using Xunit;

namespace AnointedAutomation.AiUseGuard.Tests
{
    /// <summary>Tests the email detector: the fixtures, the obfuscated form and the error paths.</summary>
    public sealed class EmailDetectorTests
    {
        /// <summary>Proves every positive fixture is found once, with the expected address at its exact span.</summary>
        /// <param name="text">The text that holds an address.</param>
        /// <param name="expected">The exact address the text holds.</param>
        [Theory]
        [MemberData(nameof(PiiFixtures.EmailPositives), MemberType = typeof(PiiFixtures))]
        public void Detect_TruePositiveFixtures_FindsEachWithExactSpan(string text, string expected)
        {
            EmailDetector detector = new EmailDetector(new EmailDetectorOptions(detectObfuscated: false));

            IReadOnlyList<RedactionMatch> matches = detector.Detect(text);

            RedactionMatch match = Assert.Single(matches);
            Assert.Equal(expected, text.Substring(match.start, match.length));
            Assert.Equal(DetectorIds.Email, match.DetectorId);
            Assert.Equal(RedactionCategory.Email, match.category);
            Assert.Equal(0.95, match.confidence, 2);
        }

        /// <summary>Proves every look-alike fixture gives no match, so a file name or a broken address is not masked.</summary>
        /// <param name="text">The text that looks like an address.</param>
        [Theory]
        [MemberData(nameof(PiiFixtures.EmailNegatives), MemberType = typeof(PiiFixtures))]
        public void Detect_LookAlikeFixtures_FindsNothing(string text)
        {
            EmailDetector detector = new EmailDetector(new EmailDetectorOptions(detectObfuscated: false));

            Assert.Empty(detector.Detect(text));
        }

        /// <summary>
        /// Proves a domain label may start with a digit, so a real address such as <c>user@163.com</c> or <c>x@3m.com</c>
        /// is found and not missed as a PII value.
        /// </summary>
        [Fact]
        public void Detect_DigitLedDomainLabel_FindsEach()
        {
            EmailDetector detector = new EmailDetector(new EmailDetectorOptions(detectObfuscated: false));

            Assert.Single(detector.Detect("Write to user@163.com now."));
            Assert.Single(detector.Detect("Ask x@3m.com about it."));
        }

        /// <summary>
        /// Proves an ending that is also a live top-level domain is still an address, so mail on <c>.md</c>, <c>.py</c>,
        /// <c>.so</c>, <c>.sh</c>, <c>.zip</c>, <c>.mov</c> and <c>.log</c> is not left unredacted.
        /// </summary>
        [Fact]
        public void Detect_EndingThatIsALiveTld_FindsEach()
        {
            EmailDetector detector = new EmailDetector(new EmailDetectorOptions(detectObfuscated: false));

            Assert.Single(detector.Detect("Write ana@firma.md today."));
            Assert.Single(detector.Detect("Mail juan@gob.py now."));
            Assert.Single(detector.Detect("Ask info@example.so about it."));
            Assert.Single(detector.Detect("Reach admin@example.sh for access."));
            Assert.Single(detector.Detect("Backup to archive@example.zip nightly."));
            Assert.Single(detector.Detect("Send clip@example.mov to the team."));
            Assert.Single(detector.Detect("Log to sys@example.log every hour."));
        }

        /// <summary>Proves the obfuscated form is left alone when the option is off.</summary>
        [Fact]
        public void Detect_ObfuscatedWhenDisabled_FindsNothing()
        {
            EmailDetector detector = new EmailDetector(new EmailDetectorOptions(detectObfuscated: false));

            Assert.Empty(detector.Detect("Write to mary [at] example dot org."));
        }

        /// <summary>Proves the obfuscated form is found at 0.70 when the option is on, with its whole written span.</summary>
        [Fact]
        public void Detect_ObfuscatedWhenEnabled_FindsWithConfidence070()
        {
            EmailDetector detector = new EmailDetector(new EmailDetectorOptions(detectObfuscated: true));
            string text = "Write to mary [at] example dot org.";

            RedactionMatch match = Assert.Single(detector.Detect(text));

            Assert.Equal("mary [at] example dot org", text.Substring(match.start, match.length));
            Assert.Equal(DetectorIds.Email, match.DetectorId);
            Assert.Equal(0.70, match.confidence, 2);
        }

        /// <summary>Proves the parenthesised and bare at and dot tokens are all found when the option is on.</summary>
        [Fact]
        public void Detect_ObfuscatedTokens_FindsEveryWrittenForm()
        {
            EmailDetector detector = new EmailDetector(new EmailDetectorOptions(detectObfuscated: true));

            Assert.Single(detector.Detect("Write to mary (at) example (dot) org."));
            Assert.Single(detector.Detect("Write to mary at example dot org."));
            Assert.Single(detector.Detect("Write to mary[at]example[dot]org."));
        }

        /// <summary>Proves a null option set is refused with the parameter name.</summary>
        [Fact]
        public void EmailDetector_NullOptions_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new EmailDetector(null!));
        }

        /// <summary>Proves an empty text gives no match instead of throwing.</summary>
        [Fact]
        public void Detect_EmptyText_ReturnsNoMatch()
        {
            EmailDetector detector = new EmailDetector(new EmailDetectorOptions(detectObfuscated: true));

            Assert.Empty(detector.Detect(string.Empty));
        }
    }
}
