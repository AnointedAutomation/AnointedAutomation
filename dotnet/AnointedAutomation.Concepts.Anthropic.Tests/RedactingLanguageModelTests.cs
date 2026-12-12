// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.AiUseGuard;
using AnointedAutomation.AiUseGuard.Audit;
using AnointedAutomation.AiUseGuard.Detectors;
using AnointedAutomation.AiUseGuard.Guarding;
using AnointedAutomation.AiUseGuard.Redaction;
using AnointedAutomation.Concepts.Reasoning.Language;
using Xunit;

namespace AnointedAutomation.Concepts.Anthropic.Tests
{
    /// <summary>
    /// Proves the AiUseGuard decorator composes with the Anthropic adapter through the <see cref="ILanguageModel"/> port,
    /// with no change to the adapter: the adapter sends the masked prompt and the caller gets the adapter's reply.
    /// </summary>
    public class RedactingLanguageModelTests
    {
        private static RedactingLanguageModel Guard(AnthropicLanguageModel inner)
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

        /// <summary>Proves the decorator wraps the Anthropic adapter and the adapter sends the masked prompt, never the raw address.</summary>
        [Fact]
        public async Task Complete_SendsTheMaskedPromptThroughTheAnthropicAdapter()
        {
            RecordedHandler handler = new RecordedHandler(() => TestKit.Message(TestKit.ValidReply));
            AnthropicLanguageModel inner = new AnthropicLanguageModel(handler, TestKit.Options());
            ILanguageModel guarded = Guard(inner);

            string reply = await guarded.Complete("Mail mary@example.org the notes.", CancellationToken.None);

            Assert.Equal(TestKit.ValidReply, reply);
            Assert.Single(handler.Bodies);
            Assert.Contains("[REDACTED:email]", handler.Bodies[0], StringComparison.Ordinal);
            Assert.DoesNotContain("mary@example.org", handler.Bodies[0], StringComparison.Ordinal);
        }

        /// <summary>Proves the decorated model names the Anthropic adapter and records that the guard wrapped it.</summary>
        [Fact]
        public void Name_IsTheAnthropicAdapterName()
        {
            RecordedHandler handler = new RecordedHandler(() => TestKit.Message(TestKit.ValidReply));
            AnthropicLanguageModel inner = new AnthropicLanguageModel(handler, TestKit.Options());

            ILanguageModel guarded = Guard(inner);

            Assert.Equal("anthropic/" + TestKit.ModelId + "+aiuseguard", guarded.Name);
        }
    }
}
