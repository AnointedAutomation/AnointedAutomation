// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.AiUseGuard;
using AnointedAutomation.AiUseGuard.Audit;
using AnointedAutomation.AiUseGuard.Detectors;
using AnointedAutomation.AiUseGuard.Guarding;
using AnointedAutomation.AiUseGuard.Redaction;
using AnointedAutomation.Concepts.Reasoning.Language;
using Xunit;

namespace AnointedAutomation.AiUseGuard.Tests.Guarding
{
    /// <summary>
    /// Tests the decorator over the language model port: the inner model sees the masked prompt only, the audit is
    /// written on every call, a blocked prompt never reaches the model, the name records the guard, the token flows
    /// through and the error paths fail fast.
    /// </summary>
    public class RedactingLanguageModelTests
    {
        private const string Email = "mary@example.org";

        private const string GuardedName = "fake-model+aiuseguard";

        private const string Ssn = "123-45-6789";

        /// <summary>
        /// Proves a blocking pack throws PromptBlockedException with the category only, never calls the inner model and
        /// still writes the audit summary that records the refusal.
        /// </summary>
        [Fact]
        public async Task Complete_BlockCategory_ThrowsPromptBlockedAndInnerNeverCalled()
        {
            RecordingLanguageModel inner = new RecordingLanguageModel("fake-model");
            InMemoryAuditSink sink = new InMemoryAuditSink();
            RedactingLanguageModelOptions options = BlockOptions(sink);
            RedactingLanguageModel model = new RedactingLanguageModel(inner, options);

            PromptBlockedException error = await Assert.ThrowsAsync<PromptBlockedException>(
                () => model.Complete("Her confession was long.", CancellationToken.None));

            Assert.Equal(RedactionCategory.CounselingNote.ToString(), error.Category);
            Assert.DoesNotContain("confession", error.Message, StringComparison.Ordinal);
            Assert.Equal(0, inner.CallCount);
            Assert.Equal(2, sink.Entries.Count);
            Assert.Equal(AuditEntryKind.Summary, sink.Entries[1].kind);
            Assert.True(sink.Entries[1].blocked);
        }

        /// <summary>Proves a cancelled token reaches the inner model, whose cancellation comes back to the caller.</summary>
        [Fact]
        public async Task Complete_CancelledToken_InnerThrowsOperationCanceled_Propagates()
        {
            RecordingLanguageModel inner = new RecordingLanguageModel("fake-model");
            RedactingLanguageModel model = Guard(inner, GuardOptions(MaskingKind.Label, false, new InMemoryAuditSink(), Id));
            using (CancellationTokenSource source = new CancellationTokenSource())
            {
                await source.CancelAsync();

                await Assert.ThrowsAsync<OperationCanceledException>(
                    () => model.Complete("Hello.", source.Token));
            }
        }

        /// <summary>Proves a blank correlation id fails the call before the inner model is asked, because the guard never invents one.</summary>
        [Fact]
        public async Task Complete_EmptyCorrelationId_ThrowsInvalidOperation()
        {
            RecordingLanguageModel inner = new RecordingLanguageModel("fake-model");
            RedactingLanguageModel model = Guard(
                inner,
                GuardOptions(MaskingKind.Label, false, new InMemoryAuditSink(), () => " "));

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => model.Complete("Hello.", CancellationToken.None));
            Assert.Equal(0, inner.CallCount);
        }

        /// <summary>Proves every call writes one summary entry, for a prompt that was masked.</summary>
        [Fact]
        public async Task Complete_MaskedPrompt_WritesTheAuditSummary()
        {
            InMemoryAuditSink sink = new InMemoryAuditSink();
            RedactingLanguageModel model = Guard(
                new RecordingLanguageModel("fake-model"),
                GuardOptions(MaskingKind.Label, false, sink, Id));

            await model.Complete("Mail " + Email + ".", CancellationToken.None);

            Assert.Equal(2, sink.Entries.Count);
            Assert.Equal(AuditEntryKind.Detection, sink.Entries[0].kind);
            Assert.Equal(AuditEntryKind.Summary, sink.Entries[1].kind);
            Assert.Equal("call-1", sink.Entries[1].CorrelationId);
        }

        /// <summary>Proves the caller's cancellation token reaches the inner model unchanged.</summary>
        [Fact]
        public async Task Complete_PassesCancellationTokenThrough()
        {
            RecordingLanguageModel inner = new RecordingLanguageModel("fake-model");
            RedactingLanguageModel model = Guard(inner, GuardOptions(MaskingKind.Label, false, new InMemoryAuditSink(), Id));
            using (CancellationTokenSource source = new CancellationTokenSource())
            {
                await model.Complete("Hello.", source.Token);

                Assert.Equal(source.Token, inner.LastToken);
            }
        }

        /// <summary>Proves the inner model receives neither the email nor the SSN the caller wrote.</summary>
        [Fact]
        public async Task Complete_PromptWithEmailAndSsn_InnerSeesNoOriginals()
        {
            RecordingLanguageModel inner = new RecordingLanguageModel("fake-model");
            RedactingLanguageModel model = Guard(inner, GuardOptions(MaskingKind.Placeholder, false, new InMemoryAuditSink(), Id));

            using var cts = new CancellationTokenSource();
            await model.Complete("Mail " + Email + " about SSN " + Ssn + ".", cts.Token);

            Assert.DoesNotContain(Email, inner.LastPrompt, StringComparison.Ordinal);
            Assert.DoesNotContain(Ssn, inner.LastPrompt, StringComparison.Ordinal);
            Assert.Contains("[EMAIL_1]", inner.LastPrompt, StringComparison.Ordinal);
        }

        /// <summary>Proves that with restore off the reply keeps the placeholders the model wrote.</summary>
        [Fact]
        public async Task Complete_RestoreOff_ReplyKeepsPlaceholders()
        {
            RecordingLanguageModel inner = new RecordingLanguageModel("fake-model");
            inner.Reply = "Write to [EMAIL_1].";
            RedactingLanguageModel model = Guard(inner, GuardOptions(MaskingKind.Placeholder, false, new InMemoryAuditSink(), Id));

            string reply = await model.Complete("Mail " + Email + ".", CancellationToken.None);

            Assert.Equal("Write to [EMAIL_1].", reply);
        }

        /// <summary>Proves that with restore on the caller gets the reply with the original address in it.</summary>
        [Fact]
        public async Task Complete_RestoreOn_ReplyHasOriginals()
        {
            RecordingLanguageModel inner = new RecordingLanguageModel("fake-model");
            inner.Reply = "Write to [EMAIL_1].";
            RedactingLanguageModel model = Guard(inner, GuardOptions(MaskingKind.Placeholder, true, new InMemoryAuditSink(), Id));

            string reply = await model.Complete("Mail " + Email + ".", CancellationToken.None);

            Assert.Equal("Write to " + Email + ".", reply);
        }

        /// <summary>Proves the constructor and the call reject a null model, null options and a null prompt.</summary>
        [Fact]
        public async Task Constructor_AndComplete_RejectNulls()
        {
            RecordingLanguageModel inner = new RecordingLanguageModel("fake-model");
            RedactingLanguageModelOptions options = GuardOptions(MaskingKind.Label, false, new InMemoryAuditSink(), Id);

            Assert.Throws<ArgumentNullException>(() => new RedactingLanguageModel(null!, options));
            Assert.Throws<ArgumentNullException>(() => new RedactingLanguageModel(inner, null!));
            RedactingLanguageModel model = new RedactingLanguageModel(inner, options);
            await Assert.ThrowsAsync<ArgumentNullException>(() => model.Complete(null!, CancellationToken.None));
        }

        /// <summary>Proves the name records the guard after the inner model's own name.</summary>
        [Fact]
        public void Name_AppendsGuardSuffix()
        {
            RecordingLanguageModel inner = new RecordingLanguageModel("fake-model");
            RedactingLanguageModel model = Guard(inner, GuardOptions(MaskingKind.Label, false, new InMemoryAuditSink(), Id));

            Assert.Equal(GuardedName, model.Name);
        }

        private static RedactingLanguageModelOptions BlockOptions(InMemoryAuditSink sink)
        {
            CategoryPack pack = CategoryPackLoader.FromJson(
                "{ \"category\": \"counseling\", \"action\": \"block\", \"phrases\": [\"confession\"], \"patterns\": [], \"minHits\": 1 }");
            IDetector[] detectors = new IDetector[] { new CategoryDetector(pack) };
            return new RedactingLanguageModelOptions(
                new RedactionEngine(),
                new RedactionPolicy(detectors, MaskingKind.Placeholder),
                new RedactionAuditor(sink, TestGuards.AuditKey, new FixedTimeProvider()),
                Id,
                false);
        }

        private static RedactingLanguageModel Guard(RecordingLanguageModel inner, RedactingLanguageModelOptions options)
        {
            return new RedactingLanguageModel(inner, options);
        }

        private static RedactingLanguageModelOptions GuardOptions(
            MaskingKind style,
            bool restorePlaceholders,
            InMemoryAuditSink sink,
            Func<string> correlationIdProvider)
        {
            return new RedactingLanguageModelOptions(
                new RedactionEngine(),
                new RedactionPolicy(BuiltInDetectors.All(), style),
                new RedactionAuditor(sink, TestGuards.AuditKey, new FixedTimeProvider()),
                correlationIdProvider,
                restorePlaceholders);
        }

        private static string Id()
        {
            return "call-1";
        }
    }
}
