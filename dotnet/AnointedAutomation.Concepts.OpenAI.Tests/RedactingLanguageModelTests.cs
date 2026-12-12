// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.AiUseGuard;
using AnointedAutomation.AiUseGuard.Audit;
using AnointedAutomation.AiUseGuard.Detectors;
using AnointedAutomation.AiUseGuard.Guarding;
using AnointedAutomation.AiUseGuard.Redaction;
using AnointedAutomation.Concepts.Reasoning.Language;
using Xunit;

namespace AnointedAutomation.Concepts.OpenAI.Tests
{
    /// <summary>
    /// Proves the AiUseGuard decorator composes with the OpenAI adapter through the <see cref="ILanguageModel"/> port,
    /// with no change to the adapter: the adapter sends the masked prompt and the caller gets the adapter's reply.
    /// </summary>
    public class RedactingLanguageModelTests
    {
        private static RedactingLanguageModel Guard(OpenAILanguageModel inner)
        {
            IDetector[] detectors = new IDetector[] { new EmailDetector(new EmailDetectorOptions(false)) };
            RedactingLanguageModelOptions options = new RedactingLanguageModelOptions(
                new RedactionEngine(),
                new RedactionPolicy(detectors, MaskingKind.Label),
                new RedactionAuditor(new InMemoryAuditSink(), new byte[32], TimeProvider.System),
                () => "adapter-test",
                false);
            return new RedactingLanguageModel(inner, options);
        }

        /// <summary>Proves the decorator wraps the OpenAI adapter and the user message on the wire holds the mask, not the raw address.</summary>
        [Fact]
        public async Task Complete_SendsTheMaskedPromptThroughTheOpenAIAdapter()
        {
            RecordedHandler handler = new RecordedHandler(() => TestKit.Success(TestKit.ValidReply));
            OpenAILanguageModel inner = new OpenAILanguageModel(handler, TestKit.Options());
            ILanguageModel guarded = Guard(inner);

            string reply = await guarded.Complete("Mail mary@example.org the notes.", CancellationToken.None);

            Assert.Equal(TestKit.ValidReply, reply);
            Assert.Single(handler.Bodies);
            using (JsonDocument body = JsonDocument.Parse(handler.Bodies[0]))
            {
                string prompt = body.RootElement.GetProperty("messages")[1].GetProperty("content").GetString()!;
                Assert.Equal("Mail [REDACTED:email] the notes.", prompt);
            }
        }

        /// <summary>Proves the decorated model names the OpenAI adapter and records that the guard wrapped it.</summary>
        [Fact]
        public void Name_IsTheOpenAIAdapterName()
        {
            RecordedHandler handler = new RecordedHandler(() => TestKit.Success(TestKit.ValidReply));
            OpenAILanguageModel inner = new OpenAILanguageModel(handler, TestKit.Options());

            ILanguageModel guarded = Guard(inner);

            Assert.Equal("openai/" + TestKit.ModelId + "+aiuseguard", guarded.Name);
        }
    }
}
