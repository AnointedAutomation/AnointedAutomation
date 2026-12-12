// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.AiUseGuard;
using AnointedAutomation.AiUseGuard.Detectors;
using Xunit;

namespace AnointedAutomation.AiUseGuard.Tests
{
    public class DecoratorTests
    {
        /// <summary>Proves the model receives the masked prompt and the caller receives the model's raw reply.</summary>
        [Fact]
        public async Task Complete_RedactsBeforeTheInnerModel()
        {
            RecordingLanguageModel inner = new RecordingLanguageModel("claude-test");
            RedactingLanguageModel model = new RedactingLanguageModel(
                inner,
                new PromptRedactor(TestGuards.Default("test-salt")));

            string reply = await model.Complete("Mail mary@example.org the notes.", CancellationToken.None);

            Assert.Equal("Mail [EMAIL] the notes.", inner.LastPrompt);
            Assert.Equal("raw reply", reply);
        }

        /// <summary>Proves the decorator keeps the inner model's name, so provenance still names the model that answered.</summary>
        [Fact]
        public void Name_IsTheInnerName()
        {
            RecordingLanguageModel inner = new RecordingLanguageModel("gemini-test");
            RedactingLanguageModel model = new RedactingLanguageModel(
                inner,
                new PromptRedactor(TestGuards.Default("test-salt")));

            Assert.Equal("gemini-test", model.Name);
        }

        /// <summary>Proves the caller's cancellation token reaches the inner model.</summary>
        [Fact]
        public async Task Complete_PassesTheCancellationToken()
        {
            RecordingLanguageModel inner = new RecordingLanguageModel("openai-test");
            RedactingLanguageModel model = new RedactingLanguageModel(
                inner,
                new PromptRedactor(TestGuards.Default("test-salt")));
            using CancellationTokenSource source = new CancellationTokenSource();

            await model.Complete("Hello.", source.Token);

            Assert.Equal(source.Token, inner.LastToken);
        }

        /// <summary>Proves the decorator rejects a null model, a null redactor and a null prompt.</summary>
        [Fact]
        public async Task Constructor_RejectsNulls()
        {
            PromptRedactor redactor = new PromptRedactor(TestGuards.Default("test-salt"));
            RecordingLanguageModel inner = new RecordingLanguageModel("claude-test");

            Assert.Throws<ArgumentNullException>(() => new RedactingLanguageModel(null!, redactor));
            Assert.Throws<ArgumentNullException>(() => new RedactingLanguageModel(inner, null!));
            RedactingLanguageModel model = new RedactingLanguageModel(inner, redactor);
            await Assert.ThrowsAsync<ArgumentNullException>(() => model.Complete(null!, CancellationToken.None));
        }

        /// <summary>Proves the opt-in decorator restores the placeholder in the reply, and the default leaves it alone.</summary>
        [Fact]
        public async Task Complete_RestoresTheReplyOnlyWhenAsked()
        {
            RecordingLanguageModel inner = new RecordingLanguageModel("claude-test");
            inner.Reply = "The address is [[PII-1]].";
            PromptRedactor redactor = new PromptRedactor(TestGuards.Options(BuiltInDetectors.All(), RedactionMaskStyle.Placeholder, "test-salt"));

            RedactingLanguageModel restoring = new RedactingLanguageModel(inner, redactor, true);
            string restored = await restoring.Complete("Mail mary@example.org.", CancellationToken.None);

            RedactingLanguageModel plain = new RedactingLanguageModel(inner, redactor);
            string untouched = await plain.Complete("Mail mary@example.org.", CancellationToken.None);

            Assert.Equal("The address is mary@example.org.", restored);
            Assert.Equal("The address is [[PII-1]].", untouched);
        }

        /// <summary>Proves a blocking pack throws PromptBlockedException and the inner model is never called.</summary>
        [Fact]
        public async Task Complete_DoesNotCallTheInnerModelForABlockedPrompt()
        {
            RecordingLanguageModel inner = new RecordingLanguageModel("claude-test");
            SensitiveCategoryPack pack = new SensitiveCategoryPack(
                "confession-notes",
                RedactionCategory.CounselingNote,
                new string[] { "confession" },
                1,
                SensitiveContentAction.Block);
            IPiiDetector[] detectors = new IPiiDetector[] { new SensitiveCategoryDetector(pack) };
            RedactingLanguageModel model = new RedactingLanguageModel(
                inner,
                new PromptRedactor(TestGuards.Options(detectors, RedactionMaskStyle.Placeholder, "test-salt")));

            await Assert.ThrowsAsync<PromptBlockedException>(() => model.Complete("Her confession was long.", CancellationToken.None));

            Assert.Equal(0, inner.CallCount);
        }
    }
}
