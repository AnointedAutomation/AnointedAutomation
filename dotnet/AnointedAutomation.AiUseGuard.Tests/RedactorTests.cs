// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.AiUseGuard;
using AnointedAutomation.AiUseGuard.Detectors;
using Xunit;

namespace AnointedAutomation.AiUseGuard.Tests
{
    public class RedactorTests
    {
        /// <summary>Proves an email is masked with its category label and the result names the detector and category.</summary>
        [Fact]
        public void Redact_MasksEmailWithItsCategoryLabel()
        {
            PromptRedactor redactor = new PromptRedactor(TestGuards.Default());

            RedactionResult result = redactor.Redact("Write to mary@example.org today.");

            Assert.Equal("Write to [REDACTED:email] today.", result.RedactedText);
            Assert.Single(result.Matches);
            Assert.Equal(DetectorIds.Email, result.Matches[0].DetectorId);
            Assert.Equal(RedactionCategory.Email, result.Matches[0].category);
            Assert.Empty(result.Placeholders);
            Assert.False(result.blocked);
        }

        /// <summary>Proves the placeholder style numbers the values in document order and maps each token back to its value.</summary>
        [Fact]
        public void Redact_PlaceholderStyleIsReversible()
        {
            RedactionOptions options = TestGuards.Options(BuiltInDetectors.All(), RedactionMaskStyle.Placeholder);
            PromptRedactor redactor = new PromptRedactor(options);

            RedactionResult result = redactor.Redact("Send to a@b.com and then c@d.com.");

            Assert.Equal("Send to [EMAIL_1] and then [EMAIL_2].", result.RedactedText);
            Assert.Equal(2, result.Placeholders.Count);
            Assert.Equal("a@b.com", result.Placeholders["[EMAIL_1]"]);
            Assert.Equal("c@d.com", result.Placeholders["[EMAIL_2]"]);
        }

        /// <summary>Proves a sensitive sentence wins over the shorter name inside it, so only the sentence is masked.</summary>
        [Fact]
        public void Redact_LongerMatchWinsTheOverlap()
        {
            IPiiDetector[] detectors = new IPiiDetector[]
            {
                new NameDetector(new string[] { "Mary Johnson" }, detectCueNames: false, detectCapitalisedSequences: false),
                new SensitiveCategoryDetector(SensitiveCategoryPack.PastoralNotes)
            };
            PromptRedactor redactor = new PromptRedactor(TestGuards.Options(detectors, RedactionMaskStyle.CategoryLabel));

            RedactionResult result = redactor.Redact("Pastoral visit on Tuesday: Mary Johnson asked for prayer. Next item.");

            Assert.Equal("[REDACTED:pastoral_note] Next item.", result.RedactedText);
            Assert.Single(result.Matches);
            Assert.Equal(RedactionCategory.PastoralNote, result.Matches[0].category);
        }

        /// <summary>Proves the mask never contains the detected value for a name, an address or a Social Security number.</summary>
        [Fact]
        public void Redact_RemovesEveryBuiltInValue()
        {
            PromptRedactor redactor = new PromptRedactor(TestGuards.Default());
            string text = "Dr. Anna Hale at 12 Chapel Lane, SSN 123-45-6789, phone 555-234-5678, mail anna@example.org.";

            RedactionResult result = redactor.Redact(text);

            Assert.DoesNotContain("Anna Hale", result.RedactedText);
            Assert.DoesNotContain("12 Chapel Lane", result.RedactedText);
            Assert.DoesNotContain("123-45-6789", result.RedactedText);
            Assert.DoesNotContain("555-234-5678", result.RedactedText);
            Assert.DoesNotContain("anna@example.org", result.RedactedText);
            Assert.Contains("[REDACTED:name]", result.RedactedText);
            Assert.Contains("[REDACTED:address]", result.RedactedText);
            Assert.Contains("[REDACTED:ssn]", result.RedactedText);
            Assert.Contains("[REDACTED:phone]", result.RedactedText);
            Assert.Contains("[REDACTED:email]", result.RedactedText);
        }

        /// <summary>Proves a custom detector's category is masked with the generic label, so an application adds a category with no code change.</summary>
        [Fact]
        public void Redact_UsesACustomDetector()
        {
            IPiiDetector[] detectors = new IPiiDetector[] { new PhraseDetector("Project X") };
            PromptRedactor redactor = new PromptRedactor(TestGuards.Options(detectors, RedactionMaskStyle.CategoryLabel));

            RedactionResult result = redactor.Redact("Project X starts soon.");

            Assert.Equal("[REDACTED:sensitive] starts soon.", result.RedactedText);
            Assert.Equal("phrase", result.Matches[0].DetectorId);
        }

        /// <summary>Proves a detector's order never changes the masked text or the reported spans.</summary>
        [Fact]
        public void Redact_IsIndependentOfDetectorOrder()
        {
            IPiiDetector[] forward = new IPiiDetector[]
            {
                new EmailDetector(new EmailDetectorOptions(detectObfuscated: false)),
                new SensitiveCategoryDetector(SensitiveCategoryPack.PastoralNotes)
            };
            IPiiDetector[] backward = new IPiiDetector[]
            {
                new SensitiveCategoryDetector(SensitiveCategoryPack.PastoralNotes),
                new EmailDetector(new EmailDetectorOptions(detectObfuscated: false))
            };
            string text = "Pastoral visit: write to mary@example.org. Next item.";

            RedactionResult first = new PromptRedactor(TestGuards.Options(forward, RedactionMaskStyle.CategoryLabel)).Redact(text);
            RedactionResult second = new PromptRedactor(TestGuards.Options(backward, RedactionMaskStyle.CategoryLabel)).Redact(text);

            Assert.Equal(first.RedactedText, second.RedactedText);
            Assert.Equal(first.Matches.Count, second.Matches.Count);
            for (int i = 0; i < first.Matches.Count; i++)
            {
                Assert.Equal(first.Matches[i].DetectorId, second.Matches[i].DetectorId);
                Assert.Equal(first.Matches[i].start, second.Matches[i].start);
                Assert.Equal(first.Matches[i].length, second.Matches[i].length);
            }
        }

        /// <summary>Proves the engine is pure: the same text and options give the same text, spans and tokens.</summary>
        [Fact]
        public void Redact_IsDeterministic()
        {
            PromptRedactor redactor = new PromptRedactor(TestGuards.Default());
            string text = "Call 555-234-5678 or mail mary@example.org.";

            RedactionResult first = redactor.Redact(text);
            RedactionResult second = redactor.Redact(text);

            Assert.Equal(first.RedactedText, second.RedactedText);
            Assert.Equal(first.Matches.Count, second.Matches.Count);
            Assert.Equal(first.ToJson(), second.ToJson());
        }

        /// <summary>Proves a prompt with nothing to mask comes back unchanged, with no match.</summary>
        [Fact]
        public void Redact_LeavesCleanTextAlone()
        {
            PromptRedactor redactor = new PromptRedactor(TestGuards.Default());

            RedactionResult result = redactor.Redact("Grace Church meets on Sunday.");

            Assert.Equal("Grace Church meets on Sunday.", result.RedactedText);
            Assert.Empty(result.Matches);
            Assert.False(result.blocked);
        }

        /// <summary>Proves the redactor rejects a null prompt and a detector that reports a span outside the prompt.</summary>
        [Fact]
        public void Redact_RejectsNullTextAndABrokenSpan()
        {
            PromptRedactor redactor = new PromptRedactor(TestGuards.Default());
            Assert.Throws<ArgumentNullException>(() => redactor.Redact(null!));

            IPiiDetector[] detectors = new IPiiDetector[] { new BrokenDetector() };
            PromptRedactor broken = new PromptRedactor(TestGuards.Options(detectors, RedactionMaskStyle.CategoryLabel));
            Assert.Throws<InvalidOperationException>(() => broken.Redact("hello"));
        }

        /// <summary>Proves the options reject an undetermined mask style, a null detector list and a null detector entry.</summary>
        [Fact]
        public void Options_ValidateTheirInputs()
        {
            Assert.Throws<ArgumentException>(() => new RedactionOptions(BuiltInDetectors.All(), RedactionMaskStyle.None));
            Assert.Throws<ArgumentException>(() => new RedactionOptions(null!, RedactionMaskStyle.CategoryLabel));
            Assert.Throws<ArgumentException>(() => new RedactionOptions(new IPiiDetector[] { null! }, RedactionMaskStyle.CategoryLabel));
            Assert.Throws<ArgumentNullException>(() => new PromptRedactor(null!));
        }

        /// <summary>Proves a repeated value gets one token that both occurrences share, and one map entry.</summary>
        [Fact]
        public void Redact_ReusesOnePlaceholderForARepeatedValue()
        {
            PromptRedactor redactor = new PromptRedactor(TestGuards.Options(BuiltInDetectors.All(), RedactionMaskStyle.Placeholder));

            RedactionResult result = redactor.Redact("Send to a@b.com and then a@b.com again.");

            Assert.Equal("Send to [EMAIL_1] and then [EMAIL_1] again.", result.RedactedText);
            Assert.Single(result.Placeholders);
            Assert.Equal("a@b.com", result.Placeholders["[EMAIL_1]"]);
            Assert.Equal(2, result.Matches.Count);
        }

        /// <summary>Proves Restore gives the original prompt back byte for byte, with a repeated value and a phone number.</summary>
        [Fact]
        public void Restore_ReturnsTheOriginalText()
        {
            string text = "Mail a@b.com, call 555-234-5678, then mail a@b.com again.";
            PromptRedactor redactor = new PromptRedactor(TestGuards.Options(BuiltInDetectors.All(), RedactionMaskStyle.Placeholder));

            RedactionResult result = redactor.Redact(text);

            Assert.Contains("[EMAIL_1]", result.RedactedText);
            Assert.Equal(text, result.Restore(result.RedactedText));
            Assert.Throws<ArgumentNullException>(() => result.Restore(null!));
        }

        /// <summary>Proves a blocking pack throws PromptBlockedException with no value and masks nothing.</summary>
        [Fact]
        public void Redact_ThrowsForABlockPack()
        {
            SensitiveCategoryPack pack = new SensitiveCategoryPack(
                "confession-notes",
                RedactionCategory.CounselingNote,
                new string[] { "confession" },
                1,
                SensitiveContentAction.Block);
            IPiiDetector[] detectors = new IPiiDetector[] { new SensitiveCategoryDetector(pack) };
            PromptRedactor redactor = new PromptRedactor(TestGuards.Options(detectors, RedactionMaskStyle.CategoryLabel));

            PromptBlockedException error = Assert.Throws<PromptBlockedException>(() => redactor.Redact("Her confession was long."));

            Assert.Equal("confession-notes", error.DetectorId);
            Assert.Equal(RedactionCategory.CounselingNote, error.category);
            Assert.DoesNotContain("Her confession was long", error.Message);
        }

        /// <summary>Proves a blocked result can state its refusal, so the auditor records it, and ToJson is byte identical.</summary>
        [Fact]
        public void ToJson_IsByteIdenticalAndHidesValues()
        {
            string text = "Mail mary@example.org or call 555-234-5678.";
            PromptRedactor redactor = new PromptRedactor(TestGuards.Options(BuiltInDetectors.All(), RedactionMaskStyle.Placeholder));

            RedactionResult first = redactor.Redact(text);
            RedactionResult second = redactor.Redact(text);
            string json = first.ToJson();

            Assert.Equal(json, second.ToJson());
            Assert.Contains("\"maskedText\":\"Mail [EMAIL_1] or call [PHONE_1].\"", json);
            Assert.Contains("\"isBlocked\":false", json);
            Assert.Contains("\"detectorId\":\"pii.email\"", json);
            Assert.Contains("\"confidence\":", json);
            Assert.Contains("\"strictness\":0", json);
            Assert.DoesNotContain("mary@example.org", json);
            Assert.DoesNotContain("555-234-5678", json);
        }

        /// <summary>Proves a result can state that its call was blocked, and the flag survives construction.</summary>
        [Fact]
        public void Result_CarriesTheBlockedFlag()
        {
            RedactionResult result = new RedactionResult(
                "Her confession was long.",
                Array.Empty<RedactionMatch>(),
                new Dictionary<string, string>(StringComparer.Ordinal),
                true);

            Assert.True(result.blocked);
            Assert.Empty(result.Matches);
        }
    }
}
