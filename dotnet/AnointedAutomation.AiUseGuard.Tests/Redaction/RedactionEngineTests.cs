// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.AiUseGuard;
using AnointedAutomation.AiUseGuard.Detectors;
using AnointedAutomation.AiUseGuard.Redaction;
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
            IDetector[] detectors = new IDetector[]
            {
                new EmailDetector(new EmailDetectorOptions(detectObfuscated: false)),
                new SensitiveCategoryDetector(SensitiveCategoryPack.PastoralNotes)
            };
            RedactionEngine engine = new RedactionEngine();
            RedactionPolicy policy = new RedactionPolicy(detectors, MaskingKind.Label);

            RedactionResult result = engine.Redact("Pastoral visit: mary@example.org asked for prayer. Next item.", policy);

            Assert.Equal("[REDACTED:pastoral_note] Next item.", result.MaskedText);
            Detection match = Assert.Single(result.Detections);
            Assert.Equal(RedactionCategory.PastoralNote, match.category);
            Assert.DoesNotContain("mary@example.org", result.MaskedText);
        }

        /// <summary>Proves a repeated address gets one placeholder and a second address gets the next, in document order.</summary>
        [Fact]
        public void Redact_SameEmailTwice_SamePlaceholder()
        {
            RedactionEngine engine = new RedactionEngine();
            RedactionPolicy policy = new RedactionPolicy(BuiltInDetectors.All(), MaskingKind.Placeholder);

            RedactionResult result = engine.Redact(
                "Send to a@b.com, then a@b.com, then c@d.com.",
                policy);

            Assert.Equal("Send to [EMAIL_1], then [EMAIL_1], then [EMAIL_2].", result.MaskedText);
            Assert.Equal(2, result.TokenMap.Count);
            Assert.Equal("a@b.com", result.TokenMap["[EMAIL_1]"]);
            Assert.Equal("c@d.com", result.TokenMap["[EMAIL_2]"]);
        }

        /// <summary>Proves restoring the masked text gives the original prompt byte for byte, with a repeated value.</summary>
        [Fact]
        public void RedactThenRestore_ReturnsOriginalByteForByte()
        {
            RedactionEngine engine = new RedactionEngine();
            RedactionPolicy policy = new RedactionPolicy(BuiltInDetectors.All(), MaskingKind.Placeholder);
            string text = "Mail a@b.com, call (555) 234-5678, then mail a@b.com again.";

            RedactionResult result = engine.Redact(text, policy);
            string restored = engine.Restore(result.MaskedText!, result.TokenMap);

            Assert.NotEqual(text, result.MaskedText);
            Assert.Equal(text, restored);
            Assert.Equal(text, result.Restore(result.MaskedText!));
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
            RedactionPolicy policy = new RedactionPolicy(
                new IDetector[] { new EmailDetector(new EmailDetectorOptions(detectObfuscated: false)) },
                MaskingKind.Label);

            RedactionResult result = engine.Redact("Write to mary@example.org today.", policy);

            Assert.Equal("Write to [REDACTED:email] today.", result.MaskedText);
            Assert.Empty(result.TokenMap);
        }

        /// <summary>Proves the fixed mask keeps the length of the prompt and writes one block per character of the value.</summary>
        [Fact]
        public void Redact_MaskStrategy_KeepsLength()
        {
            RedactionEngine engine = new RedactionEngine();
            RedactionPolicy policy = new RedactionPolicy(
                new IDetector[] { new EmailDetector(new EmailDetectorOptions(detectObfuscated: false)) },
                MaskingKind.Mask);
            string text = "Write to mary@example.org today.";

            RedactionResult result = engine.Redact(text, policy);

            Assert.Equal(text.Length, result.MaskedText!.Length);
            Assert.DoesNotContain("mary@example.org", result.MaskedText);
            Assert.Contains(new string('\u2588', "mary@example.org".Length), result.MaskedText);
            Assert.Empty(result.TokenMap);
        }

        /// <summary>Proves a detection below the policy's minimum confidence is neither masked nor reported.</summary>
        [Fact]
        public void Redact_BelowMinConfidence_NotMasked()
        {
            RedactionEngine engine = new RedactionEngine();
            IDetector[] detectors = new IDetector[]
            {
                new NameDetector(Array.Empty<string>(), detectCueNames: true, detectCapitalisedSequences: false)
            };
            string text = "Pastor Anna Hale prayed.";
            RedactionPolicy strict = new RedactionPolicy(detectors, MaskingKind.Label, 0.90);

            RedactionResult keptOut = engine.Redact(text, strict);
            RedactionResult keptIn = engine.Redact(
                text,
                new RedactionPolicy(detectors, MaskingKind.Label, 0.80));

            Assert.Equal(text, keptOut.MaskedText);
            Assert.Empty(keptOut.Detections);
            Assert.Equal("Pastor [REDACTED:name] prayed.", keptIn.MaskedText);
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
            RedactionPolicy policy = new RedactionPolicy(
                new IDetector[] { new SensitiveCategoryDetector(pack) },
                MaskingKind.Placeholder);
            RedactionEngine engine = new RedactionEngine();

            RedactionResult result = engine.Redact("Her confession was long.", policy);

            Assert.True(result.IsBlocked);
            Assert.Equal(RedactionCategory.CounselingNote, result.blockedCategory);
            Assert.Null(result.MaskedText);
            Assert.Empty(result.TokenMap);
            Detection match = Assert.Single(result.Detections);
            Assert.Equal("confession-notes", match.DetectorId);
        }

        /// <summary>Proves a category with its own style uses it while every other category keeps the default.</summary>
        [Fact]
        public void Redact_PerCategoryStyle_OverridesTheDefault()
        {
            IDetector[] detectors = new IDetector[]
            {
                new EmailDetector(new EmailDetectorOptions(detectObfuscated: false)),
                new NameDetector(new string[] { "Anna Hale" }, detectCueNames: false, detectCapitalisedSequences: false)
            };
            Dictionary<RedactionCategory, MaskingKind> styles = new Dictionary<RedactionCategory, MaskingKind>();
            styles.Add(RedactionCategory.Email, MaskingKind.Mask);
            RedactionPolicy policy = new RedactionPolicy(detectors, MaskingKind.Label, 0.0, styles);
            RedactionEngine engine = new RedactionEngine();

            RedactionResult result = engine.Redact("Mail mary@example.org to Anna Hale.", policy);

            Assert.Contains(new string('\u2588', "mary@example.org".Length), result.MaskedText);
            Assert.Contains("[REDACTED:name]", result.MaskedText);
            Assert.DoesNotContain("mary@example.org", result.MaskedText);
            Assert.DoesNotContain("Anna Hale", result.MaskedText);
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
            MaskingKind[] styles = new MaskingKind[]
            {
                MaskingKind.Label,
                MaskingKind.Mask,
                MaskingKind.Placeholder
            };

            for (int i = 0; i < styles.Length; i++)
            {
                RedactionResult result = engine.Redact(
                    text,
                    new RedactionPolicy(BuiltInDetectors.All(), styles[i]));

                Assert.NotEmpty(result.Detections);
                Assert.DoesNotContain(value, result.MaskedText);
            }
        }

        /// <summary>Proves a policy with no detector is refused when it is built, so a run never guards nothing.</summary>
        [Fact]
        public void Constructor_NoDetectors_ThrowsArgumentException()
        {
            ArgumentException thrown = Assert.Throws<ArgumentException>(
                () => new RedactionPolicy(new IDetector[0], MaskingKind.Placeholder));
            ArgumentException fromEmptyList = Assert.Throws<ArgumentException>(
                () => new RedactionPolicy(new List<IDetector>(), MaskingKind.Label, 0.5));

            Assert.StartsWith("A redaction policy needs at least one detector.", thrown.Message);
            Assert.StartsWith("A redaction policy needs at least one detector.", fromEmptyList.Message);
            Assert.Equal("detectors", thrown.ParamName);
            Assert.Equal("detectors", fromEmptyList.ParamName);
        }

        /// <summary>Proves a blank prompt gives no detection, so the engine answers instead of throwing.</summary>
        [Fact]
        public void Redact_EmptyText_ReturnsNoMatch()
        {
            RedactionEngine engine = new RedactionEngine();
            RedactionPolicy policy = new RedactionPolicy(BuiltInDetectors.All(), MaskingKind.Label);

            RedactionResult result = engine.Redact(string.Empty, policy);

            Assert.Equal(string.Empty, result.MaskedText);
            Assert.Empty(result.Detections);
        }

        /// <summary>Proves the engine rejects a null prompt, a null policy and a null map, so it never runs half a call.</summary>
        [Fact]
        public void RedactAndRestore_NullInputs_ThrowArgumentNullException()
        {
            RedactionEngine engine = new RedactionEngine();
            RedactionPolicy policy = new RedactionPolicy(BuiltInDetectors.All(), MaskingKind.Label);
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
                () => new RedactionPolicy(BuiltInDetectors.All(), MaskingKind.Unknown));
            Assert.Throws<ArgumentException>(
                () => new RedactionPolicy(null!, MaskingKind.Label));
            Assert.Throws<ArgumentException>(
                () => new RedactionPolicy(new IDetector[] { null! }, MaskingKind.Label));
            Assert.Throws<ArgumentException>(
                () => new RedactionPolicy(
                    new IDetector[]
                    {
                        new PhraseDetector("Project X"),
                        new PhraseDetector("Project Y")
                    },
                    MaskingKind.Label));
            Assert.Throws<ArgumentException>(
                () => new RedactionPolicy(BuiltInDetectors.All(), MaskingKind.Label, -0.1));
            Assert.Throws<ArgumentException>(
                () => new RedactionPolicy(BuiltInDetectors.All(), MaskingKind.Label, 1.1));
            Assert.Throws<ArgumentException>(
                () => new RedactionPolicy(BuiltInDetectors.All(), MaskingKind.Label, double.NaN));

            Dictionary<RedactionCategory, MaskingKind> noCategory =
                new Dictionary<RedactionCategory, MaskingKind>();
            noCategory.Add(RedactionCategory.None, MaskingKind.Mask);
            Assert.Throws<ArgumentException>(
                () => new RedactionPolicy(BuiltInDetectors.All(), MaskingKind.Label, 0.0, noCategory));

            Dictionary<RedactionCategory, MaskingKind> noStyle =
                new Dictionary<RedactionCategory, MaskingKind>();
            noStyle.Add(RedactionCategory.Email, MaskingKind.Unknown);
            Assert.Throws<ArgumentException>(
                () => new RedactionPolicy(BuiltInDetectors.All(), MaskingKind.Label, 0.0, noStyle));
        }

        /// <summary>Proves a detector that reports a span outside the prompt fails the call, so no wrong mask is written.</summary>
        [Fact]
        public void Redact_BrokenDetector_ThrowsInvalidOperationException()
        {
            RedactionEngine engine = new RedactionEngine();
            RedactionPolicy policy = new RedactionPolicy(
                new IDetector[] { new BrokenDetector() },
                MaskingKind.Label);

            Assert.Throws<InvalidOperationException>(() => engine.Redact("hello", policy));
        }
    }
}
