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
        /// <summary>Proves an email is masked with its category label and the result holds a hashed audit entry, not the value.</summary>
        [Fact]
        public void Redact_MasksEmailAndHashesTheAuditEntry()
        {
            PromptRedactor redactor = new PromptRedactor(TestGuards.Default("test-salt"));

            RedactionResult result = redactor.Redact("Write to mary@example.org today.");

            Assert.Equal("Write to [EMAIL] today.", result.RedactedText);
            Assert.Single(result.Matches);
            Assert.Single(result.AuditEntries);
            Assert.Equal("email", result.AuditEntries[0].DetectorId);
            Assert.Equal(RedactionCategory.Email, result.AuditEntries[0].category);
            Assert.Equal(64, result.AuditEntries[0].ValueHash.Length);
            Assert.DoesNotContain("mary@example.org", result.AuditEntries[0].ValueHash);
            Assert.Empty(result.Placeholders);
        }

        /// <summary>Proves the placeholder style numbers the values in document order and maps each token back to its value.</summary>
        [Fact]
        public void Redact_PlaceholderStyleIsReversible()
        {
            RedactionOptions options = TestGuards.Options(BuiltInDetectors.All(), RedactionMaskStyle.Placeholder, "test-salt");
            PromptRedactor redactor = new PromptRedactor(options);

            RedactionResult result = redactor.Redact("Send to a@b.com and then c@d.com.");

            Assert.Equal("Send to [[PII-1]] and then [[PII-2]].", result.RedactedText);
            Assert.Equal(2, result.Placeholders.Count);
            Assert.Equal("a@b.com", result.Placeholders["[[PII-1]]"]);
            Assert.Equal("c@d.com", result.Placeholders["[[PII-2]]"]);
        }

        /// <summary>Proves a sensitive sentence wins over the shorter name inside it, so only the sentence is masked.</summary>
        [Fact]
        public void Redact_LongerMatchWinsTheOverlap()
        {
            IPiiDetector[] detectors = new IPiiDetector[]
            {
                new PersonNameDetector(new string[] { "Mary Johnson" }),
                new SensitiveCategoryDetector(SensitiveCategoryPack.PastoralNotes)
            };
            PromptRedactor redactor = new PromptRedactor(TestGuards.Options(detectors, RedactionMaskStyle.CategoryLabel, "test-salt"));

            RedactionResult result = redactor.Redact("Pastoral visit on Tuesday: Mary Johnson asked for prayer. Next item.");

            Assert.Equal("[PASTORAL_NOTE] Next item.", result.RedactedText);
            Assert.Single(result.Matches);
            Assert.Equal(RedactionCategory.PastoralNote, result.Matches[0].category);
        }

        /// <summary>Proves the mask never contains the detected value for a name, an address or a Social Security number.</summary>
        [Fact]
        public void Redact_RemovesEveryBuiltInValue()
        {
            PromptRedactor redactor = new PromptRedactor(TestGuards.Default("test-salt"));
            string text = "Dr. Anna Hale at 12 Chapel Lane, SSN 123-45-6789, phone 555-123-4567, mail anna@example.org.";

            RedactionResult result = redactor.Redact(text);

            Assert.DoesNotContain("Anna Hale", result.RedactedText);
            Assert.DoesNotContain("12 Chapel Lane", result.RedactedText);
            Assert.DoesNotContain("123-45-6789", result.RedactedText);
            Assert.DoesNotContain("555-123-4567", result.RedactedText);
            Assert.DoesNotContain("anna@example.org", result.RedactedText);
            Assert.Contains("[NAME]", result.RedactedText);
            Assert.Contains("[ADDRESS]", result.RedactedText);
            Assert.Contains("[SSN]", result.RedactedText);
            Assert.Contains("[PHONE]", result.RedactedText);
            Assert.Contains("[EMAIL]", result.RedactedText);
        }

        /// <summary>Proves a custom detector's category is masked with the generic label, so an application adds a category with no code change.</summary>
        [Fact]
        public void Redact_UsesACustomDetector()
        {
            IPiiDetector[] detectors = new IPiiDetector[] { new PhraseDetector("Project X") };
            PromptRedactor redactor = new PromptRedactor(TestGuards.Options(detectors, RedactionMaskStyle.CategoryLabel, "test-salt"));

            RedactionResult result = redactor.Redact("Project X starts soon.");

            Assert.Equal("[SENSITIVE] starts soon.", result.RedactedText);
            Assert.Equal("phrase", result.AuditEntries[0].DetectorId);
        }

        /// <summary>Proves a detector's order never changes the masked text or the audit order.</summary>
        [Fact]
        public void Redact_IsIndependentOfDetectorOrder()
        {
            IPiiDetector[] forward = new IPiiDetector[]
            {
                new EmailDetector(),
                new SensitiveCategoryDetector(SensitiveCategoryPack.PastoralNotes)
            };
            IPiiDetector[] backward = new IPiiDetector[]
            {
                new SensitiveCategoryDetector(SensitiveCategoryPack.PastoralNotes),
                new EmailDetector()
            };
            string text = "Pastoral visit: write to mary@example.org. Next item.";

            RedactionResult first = new PromptRedactor(TestGuards.Options(forward, RedactionMaskStyle.CategoryLabel, "test-salt")).Redact(text);
            RedactionResult second = new PromptRedactor(TestGuards.Options(backward, RedactionMaskStyle.CategoryLabel, "test-salt")).Redact(text);

            Assert.Equal(first.RedactedText, second.RedactedText);
            Assert.Equal(first.AuditEntries.Count, second.AuditEntries.Count);
            Assert.Equal(first.AuditEntries[0].ValueHash, second.AuditEntries[0].ValueHash);
        }

        /// <summary>Proves the same text, options and clock give the same text, hashes and timestamps.</summary>
        [Fact]
        public void Redact_IsDeterministic()
        {
            PromptRedactor redactor = new PromptRedactor(TestGuards.Default("test-salt"));
            string text = "Call 555-123-4567 or mail mary@example.org.";

            RedactionResult first = redactor.Redact(text);
            RedactionResult second = redactor.Redact(text);

            Assert.Equal(first.RedactedText, second.RedactedText);
            Assert.Equal(first.AuditEntries.Count, second.AuditEntries.Count);
            for (int i = 0; i < first.AuditEntries.Count; i++)
            {
                Assert.Equal(first.AuditEntries[i].occurredAt, second.AuditEntries[i].occurredAt);
                Assert.Equal(first.AuditEntries[i].ValueHash, second.AuditEntries[i].ValueHash);
            }
            Assert.Equal(TestGuards.Now, first.AuditEntries[0].occurredAt);
        }

        /// <summary>Proves a different salt gives a different hash for the same value.</summary>
        [Fact]
        public void Redact_DifferentSaltChangesTheHash()
        {
            string text = "Mail mary@example.org.";

            RedactionResult first = new PromptRedactor(TestGuards.Default("salt-one")).Redact(text);
            RedactionResult second = new PromptRedactor(TestGuards.Default("salt-two")).Redact(text);

            Assert.Equal(first.RedactedText, second.RedactedText);
            Assert.NotEqual(first.AuditEntries[0].ValueHash, second.AuditEntries[0].ValueHash);
        }

        /// <summary>Proves a prompt with nothing to mask comes back unchanged, with no match and no audit entry.</summary>
        [Fact]
        public void Redact_LeavesCleanTextAlone()
        {
            PromptRedactor redactor = new PromptRedactor(TestGuards.Default("test-salt"));

            RedactionResult result = redactor.Redact("Grace Church meets on Sunday.");

            Assert.Equal("Grace Church meets on Sunday.", result.RedactedText);
            Assert.Empty(result.Matches);
            Assert.Empty(result.AuditEntries);
        }

        /// <summary>Proves the redactor rejects a null prompt and a detector that reports a span outside the prompt.</summary>
        [Fact]
        public void Redact_RejectsNullTextAndABrokenSpan()
        {
            PromptRedactor redactor = new PromptRedactor(TestGuards.Default("test-salt"));
            Assert.Throws<ArgumentNullException>(() => redactor.Redact(null!));

            IPiiDetector[] detectors = new IPiiDetector[] { new BrokenDetector() };
            PromptRedactor broken = new PromptRedactor(TestGuards.Options(detectors, RedactionMaskStyle.CategoryLabel, "test-salt"));
            Assert.Throws<InvalidOperationException>(() => broken.Redact("hello"));
        }

        /// <summary>Proves the options reject an undetermined mask style, a null detector list, a blank salt and a null sink list.</summary>
        [Fact]
        public void Options_ValidateTheirInputs()
        {
            Assert.Throws<ArgumentException>(() => new RedactionOptions(
                BuiltInDetectors.All(), RedactionMaskStyle.None, "salt", new FixedClock(TestGuards.Now), Array.Empty<IRedactionAuditSink>()));
            Assert.Throws<ArgumentException>(() => new RedactionOptions(
                null!, RedactionMaskStyle.CategoryLabel, "salt", new FixedClock(TestGuards.Now), Array.Empty<IRedactionAuditSink>()));
            Assert.Throws<ArgumentException>(() => new RedactionOptions(
                BuiltInDetectors.All(), RedactionMaskStyle.CategoryLabel, " ", new FixedClock(TestGuards.Now), Array.Empty<IRedactionAuditSink>()));
            Assert.Throws<ArgumentException>(() => new RedactionOptions(
                BuiltInDetectors.All(), RedactionMaskStyle.CategoryLabel, "salt", new FixedClock(TestGuards.Now), null!));
        }
    }
}
