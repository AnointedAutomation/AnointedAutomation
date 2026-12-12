// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.AiUseGuard;
using AnointedAutomation.AiUseGuard.Detectors;
using AnointedAutomation.AiUseGuard.Redaction;
using EngineRedactionPolicy = AnointedAutomation.AiUseGuard.Redaction.RedactionPolicy;
using Xunit;

namespace AnointedAutomation.AiUseGuard.Tests.Redaction
{
    /// <summary>
    /// Tests the redaction engine: the overlap outcome, the three mask styles, the minimum confidence, the per-category
    /// styles, the blocked result, restore, the fixture no-leak property and every error path.
    /// </summary>
    public sealed class RedactionEngineTests
    {
        /// <summary>
        /// One positive value of each built-in detector family, with the text it stands in, so the no-leak property runs
        /// every style over real detection data.
        /// </summary>
        public static TheoryData<string, string> PositiveValues()
        {
            TheoryData<string, string> data = new TheoryData<string, string>();
            data.Add("Write to mary@example.org today.", "mary@example.org");
            data.Add("Call (555) 234-5678 now.", "(555) 234-5678");
            data.Add("SSN 123-45-6789 on file.", "123-45-6789");
            data.Add("Pastor Anna Hale prayed.", "Anna Hale");
            data.Add("She lives at 12 Chapel Lane, Brookfield.", "12 Chapel Lane");
            return data;
        }

        /// <summary>Proves an email inside a masked sentence is masked once and the sentence wins, as the overlap rule states.</summary>
        [Fact]
        public void Redact_EmailInsideMaskedSentence_MaskedOnceBySentence()
        {
            IPiiDetector[] detectors = new IPiiDetector[]
            {
                new EmailDetector(new EmailDetectorOptions(detectObfuscated: false)),
                new SensitiveCategoryDetector(SensitiveCategoryPack.PastoralNotes)
            };
            RedactionEngine engine = new RedactionEngine();
            EngineRedactionPolicy policy = new EngineRedactionPolicy(detectors, RedactionMaskStyle.CategoryLabel);

            RedactionResult result = engine.Redact("Pastoral visit: mary@example.org asked for prayer. Next item.", policy);

            Assert.Equal("[REDACTED:pastoral_note] Next item.", result.RedactedText);
            RedactionMatch match = Assert.Single(result.Matches);
            Assert.Equal(RedactionCategory.PastoralNote, match.category);
            Assert.DoesNotContain("mary@example.org", result.RedactedText);
        }

        /// <summary>Proves a repeated address gets one placeholder and a second address gets the next, in document order.</summary>
        [Fact]
        public void Redact_SameEmailTwice_SamePlaceholder()
        {
            RedactionEngine engine = new RedactionEngine();
            EngineRedactionPolicy policy = new EngineRedactionPolicy(BuiltInDetectors.All(), RedactionMaskStyle.Placeholder);

            RedactionResult result = engine.Redact(
                "Send to a@b.com, then a@b.com, then c@d.com.",
                policy);

            Assert.Equal("Send to [EMAIL_1], then [EMAIL_1], then [EMAIL_2].", result.RedactedText);
            Assert.Equal(2, result.Placeholders.Count);
            Assert.Equal("a@b.com", result.Placeholders["[EMAIL_1]"]);
            Assert.Equal("c@d.com", result.Placeholders["[EMAIL_2]"]);
        }

        /// <summary>Proves restoring the masked text gives the original prompt byte for byte, with a repeated value.</summary>
        [Fact]
        public void RedactThenRestore_ReturnsOriginalByteForByte()
        {
            RedactionEngine engine = new RedactionEngine();
            EngineRedactionPolicy policy = new EngineRedactionPolicy(BuiltInDetectors.All(), RedactionMaskStyle.Placeholder);
            string text = "Mail a@b.com, call (555) 234-5678, then mail a@b.com again.";

            RedactionResult result = engine.Redact(text, policy);
            string restored = engine.Restore(result.RedactedText, result.Placeholders);

            Assert.NotEqual(text, result.RedactedText);
            Assert.Equal(text, restored);
            Assert.Equal(text, result.Restore(result.RedactedText));
        }

        /// <summary>
        /// Proves a key that is the start of a longer key does not hide the longer one: the longest placeholder at a
        /// place wins, so the map restores as a whole instead of leaving the longer key half replaced.
        /// </summary>
        [Fact]
        public void Restore_PrefixKey_RestoresLongestPlaceholder()
        {
            RedactionEngine engine = new RedactionEngine();
            Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.Ordinal);
            map.Add("[A]", "short");
            map.Add("[A]x", "long");

            string restored = engine.Restore("one [A]x two [A] three", map);

            Assert.Equal("one long two short three", restored);
        }

        /// <summary>Proves a placeholder that is not in the map stays untouched, so a reply cannot invent a value.</summary>
        [Fact]
        public void Restore_UnknownPlaceholder_LeftUntouched()
        {
            RedactionEngine engine = new RedactionEngine();
            Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.Ordinal);
            map.Add("[EMAIL_1]", "a@b.com");

            string restored = engine.Restore("Hi [EMAIL_1], [EMAIL_9] and [REDACTED:email].", map);

            Assert.Equal("Hi a@b.com, [EMAIL_9] and [REDACTED:email].", restored);
        }

        /// <summary>Proves the label style writes the category in lower case: <c>[REDACTED:email]</c>.</summary>
        [Fact]
        public void Redact_LabelStrategy_WritesRedactedCategory()
        {
            RedactionEngine engine = new RedactionEngine();
            EngineRedactionPolicy policy = new EngineRedactionPolicy(
                new IPiiDetector[] { new EmailDetector(new EmailDetectorOptions(detectObfuscated: false)) },
                RedactionMaskStyle.CategoryLabel);

            RedactionResult result = engine.Redact("Write to mary@example.org today.", policy);

            Assert.Equal("Write to [REDACTED:email] today.", result.RedactedText);
            Assert.Empty(result.Placeholders);
        }

        /// <summary>Proves the fixed mask keeps the length of the prompt and writes one block per character of the value.</summary>
        [Fact]
        public void Redact_MaskStrategy_KeepsLength()
        {
            RedactionEngine engine = new RedactionEngine();
            EngineRedactionPolicy policy = new EngineRedactionPolicy(
                new IPiiDetector[] { new EmailDetector(new EmailDetectorOptions(detectObfuscated: false)) },
                RedactionMaskStyle.FixedMask);
            string text = "Write to mary@example.org today.";

            RedactionResult result = engine.Redact(text, policy);

            Assert.Equal(text.Length, result.RedactedText.Length);
            Assert.DoesNotContain("mary@example.org", result.RedactedText);
            Assert.Contains(new string('\u2588', "mary@example.org".Length), result.RedactedText);
            Assert.Empty(result.Placeholders);
        }

        /// <summary>Proves a detection below the policy's minimum confidence is neither masked nor reported.</summary>
        [Fact]
        public void Redact_BelowMinConfidence_NotMasked()
        {
            RedactionEngine engine = new RedactionEngine();
            IPiiDetector[] detectors = new IPiiDetector[]
            {
                new NameDetector(Array.Empty<string>(), detectCueNames: true, detectCapitalisedSequences: false)
            };
            string text = "Pastor Anna Hale prayed.";
            EngineRedactionPolicy strict = new EngineRedactionPolicy(detectors, RedactionMaskStyle.CategoryLabel, 0.90);

            RedactionResult keptOut = engine.Redact(text, strict);
            RedactionResult keptIn = engine.Redact(
                text,
                new EngineRedactionPolicy(detectors, RedactionMaskStyle.CategoryLabel, 0.80));

            Assert.Equal(text, keptOut.RedactedText);
            Assert.Empty(keptOut.Matches);
            Assert.Equal("Pastor [REDACTED:name] prayed.", keptIn.RedactedText);
        }

        /// <summary>Proves a blocking pack gives a blocked result with its category, no text and no token map.</summary>
        [Fact]
        public void Redact_BlockPack_ReturnsBlockedWithCategoryAndNoText()
        {
            SensitiveCategoryPack pack = new SensitiveCategoryPack(
                "confession-notes",
                RedactionCategory.CounselingNote,
                new string[] { "confession" },
                1,
                SensitiveContentAction.Block);
            EngineRedactionPolicy policy = new EngineRedactionPolicy(
                new IPiiDetector[] { new SensitiveCategoryDetector(pack) },
                RedactionMaskStyle.Placeholder);
            RedactionEngine engine = new RedactionEngine();

            RedactionResult result = engine.Redact("Her confession was long.", policy);

            Assert.True(result.blocked);
            Assert.Equal(RedactionCategory.CounselingNote, result.blockedCategory);
            Assert.Equal(string.Empty, result.RedactedText);
            Assert.Empty(result.Placeholders);
            RedactionMatch match = Assert.Single(result.Matches);
            Assert.Equal("confession-notes", match.DetectorId);
        }

        /// <summary>Proves a category with its own style uses it while every other category keeps the default.</summary>
        [Fact]
        public void Redact_PerCategoryStyle_OverridesTheDefault()
        {
            IPiiDetector[] detectors = new IPiiDetector[]
            {
                new EmailDetector(new EmailDetectorOptions(detectObfuscated: false)),
                new NameDetector(new string[] { "Anna Hale" }, detectCueNames: false, detectCapitalisedSequences: false)
            };
            Dictionary<RedactionCategory, RedactionMaskStyle> styles = new Dictionary<RedactionCategory, RedactionMaskStyle>();
            styles.Add(RedactionCategory.Email, RedactionMaskStyle.FixedMask);
            EngineRedactionPolicy policy = new EngineRedactionPolicy(detectors, RedactionMaskStyle.CategoryLabel, 0.0, styles);
            RedactionEngine engine = new RedactionEngine();

            RedactionResult result = engine.Redact("Mail mary@example.org to Anna Hale.", policy);

            Assert.Contains(new string('\u2588', "mary@example.org".Length), result.RedactedText);
            Assert.Contains("[REDACTED:name]", result.RedactedText);
            Assert.DoesNotContain("mary@example.org", result.RedactedText);
            Assert.DoesNotContain("Anna Hale", result.RedactedText);
        }

        /// <summary>
        /// Proves the masked text holds none of the original value in any of the three styles, so no style leaks what it
        /// masks.
        /// </summary>
        /// <param name="text">The prompt that holds one value.</param>
        /// <param name="value">The value the prompt holds.</param>
        [Theory]
        [MemberData(nameof(PositiveValues))]
        public void Redact_Fixtures_MaskedTextContainsNoOriginalValue(string text, string value)
        {
            RedactionEngine engine = new RedactionEngine();
            RedactionMaskStyle[] styles = new RedactionMaskStyle[]
            {
                RedactionMaskStyle.CategoryLabel,
                RedactionMaskStyle.FixedMask,
                RedactionMaskStyle.Placeholder
            };

            for (int i = 0; i < styles.Length; i++)
            {
                RedactionResult result = engine.Redact(
                    text,
                    new EngineRedactionPolicy(BuiltInDetectors.All(), styles[i]));

                Assert.NotEmpty(result.Matches);
                Assert.DoesNotContain(value, result.RedactedText);
            }
        }

        /// <summary>Proves a prompt with no detector gives the prompt back unchanged and no map, so nothing is guessed.</summary>
        [Fact]
        public void Redact_NoDetectors_LeavesTextAlone()
        {
            RedactionEngine engine = new RedactionEngine();
            EngineRedactionPolicy policy = new EngineRedactionPolicy(new IPiiDetector[0], RedactionMaskStyle.Placeholder);

            RedactionResult result = engine.Redact("Mail mary@example.org.", policy);

            Assert.Equal("Mail mary@example.org.", result.RedactedText);
            Assert.Empty(result.Matches);
            Assert.Empty(result.Placeholders);
            Assert.False(result.blocked);
        }

        /// <summary>Proves a blank prompt gives no detection, so the engine answers instead of throwing.</summary>
        [Fact]
        public void Redact_EmptyText_ReturnsNoMatch()
        {
            RedactionEngine engine = new RedactionEngine();
            EngineRedactionPolicy policy = new EngineRedactionPolicy(BuiltInDetectors.All(), RedactionMaskStyle.CategoryLabel);

            RedactionResult result = engine.Redact(string.Empty, policy);

            Assert.Equal(string.Empty, result.RedactedText);
            Assert.Empty(result.Matches);
        }

        /// <summary>Proves the engine rejects a null prompt, a null policy and a null map, so it never runs half a call.</summary>
        [Fact]
        public void RedactAndRestore_NullInputs_ThrowArgumentNullException()
        {
            RedactionEngine engine = new RedactionEngine();
            EngineRedactionPolicy policy = new EngineRedactionPolicy(BuiltInDetectors.All(), RedactionMaskStyle.CategoryLabel);
            Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.Ordinal);

            Assert.Throws<ArgumentNullException>(() => engine.Redact(null!, policy));
            Assert.Throws<ArgumentNullException>(() => engine.Redact("text", null!));
            Assert.Throws<ArgumentNullException>(() => engine.Restore(null!, map));
            Assert.Throws<ArgumentNullException>(() => engine.Restore("text", null!));
        }

        /// <summary>Proves a map with a blank key or a null value is refused, so restore cannot loop or invent a value.</summary>
        [Fact]
        public void Restore_MalformedMap_ThrowsArgumentException()
        {
            RedactionEngine engine = new RedactionEngine();
            Dictionary<string, string> blankKey = new Dictionary<string, string>(StringComparer.Ordinal);
            blankKey.Add(" ", "a@b.com");
            Dictionary<string, string> nullValue = new Dictionary<string, string>(StringComparer.Ordinal);
            nullValue.Add("[EMAIL_1]", null!);

            Assert.Throws<ArgumentException>(() => engine.Restore("text", blankKey));
            Assert.Throws<ArgumentException>(() => engine.Restore("text", nullValue));
        }

        /// <summary>Proves the policy refuses every invalid setting and names the rule, so a run never guesses a style.</summary>
        [Fact]
        public void Policy_ValidatesItsInputs()
        {
            Assert.Throws<ArgumentException>(
                () => new EngineRedactionPolicy(BuiltInDetectors.All(), RedactionMaskStyle.None));
            Assert.Throws<ArgumentException>(
                () => new EngineRedactionPolicy(null!, RedactionMaskStyle.CategoryLabel));
            Assert.Throws<ArgumentException>(
                () => new EngineRedactionPolicy(new IPiiDetector[] { null! }, RedactionMaskStyle.CategoryLabel));
            Assert.Throws<ArgumentException>(
                () => new EngineRedactionPolicy(BuiltInDetectors.All(), RedactionMaskStyle.CategoryLabel, -0.1));
            Assert.Throws<ArgumentException>(
                () => new EngineRedactionPolicy(BuiltInDetectors.All(), RedactionMaskStyle.CategoryLabel, 1.1));
            Assert.Throws<ArgumentException>(
                () => new EngineRedactionPolicy(BuiltInDetectors.All(), RedactionMaskStyle.CategoryLabel, double.NaN));

            Dictionary<RedactionCategory, RedactionMaskStyle> noCategory =
                new Dictionary<RedactionCategory, RedactionMaskStyle>();
            noCategory.Add(RedactionCategory.None, RedactionMaskStyle.FixedMask);
            Assert.Throws<ArgumentException>(
                () => new EngineRedactionPolicy(BuiltInDetectors.All(), RedactionMaskStyle.CategoryLabel, 0.0, noCategory));

            Dictionary<RedactionCategory, RedactionMaskStyle> noStyle =
                new Dictionary<RedactionCategory, RedactionMaskStyle>();
            noStyle.Add(RedactionCategory.Email, RedactionMaskStyle.None);
            Assert.Throws<ArgumentException>(
                () => new EngineRedactionPolicy(BuiltInDetectors.All(), RedactionMaskStyle.CategoryLabel, 0.0, noStyle));
        }

        /// <summary>Proves a detector that reports a span outside the prompt fails the call, so no wrong mask is written.</summary>
        [Fact]
        public void Redact_BrokenDetector_ThrowsInvalidOperationException()
        {
            RedactionEngine engine = new RedactionEngine();
            EngineRedactionPolicy policy = new EngineRedactionPolicy(
                new IPiiDetector[] { new BrokenDetector() },
                RedactionMaskStyle.CategoryLabel);

            Assert.Throws<InvalidOperationException>(() => engine.Redact("hello", policy));
        }
    }
}
