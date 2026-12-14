// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.AiUseGuard.Redaction;
using AnointedAutomation.Concepts.Reasoning.Language;

namespace AnointedAutomation.AiUseGuard.Guarding
{
    /// <summary>
    /// Wraps any <see cref="ILanguageModel"/> and redacts the prompt before the model sees it. It implements the same
    /// port, so it drops over an Anthropic, OpenAI or Gemini adapter (or a test fake) with no change to the adapter and
    /// no change to the caller. Every call writes its audit entries, whether the prompt was masked or refused. A
    /// blocking detector refuses the prompt with <see cref="PromptBlockedException"/> before the inner model is called.
    /// Only the prompt is guarded: the reply is redacted by nothing and comes back as the model wrote it, except that
    /// <see cref="RedactingLanguageModelOptions.restorePlaceholders"/> can put the original values back.
    /// </summary>
    public sealed class RedactingLanguageModel : ILanguageModel
    {
        private const string Suffix = "+aiuseguard";

        private readonly ILanguageModel _inner;
        private readonly RedactingLanguageModelOptions _options;

        /// <summary>Creates the decorator.</summary>
        /// <param name="inner">The model that receives the masked prompt. Not null.</param>
        /// <param name="options">The engine, policy, auditor, correlation id provider and restore flag. Not null.</param>
        /// <exception cref="ArgumentNullException"><paramref name="inner"/> or <paramref name="options"/> is null.</exception>
        public RedactingLanguageModel(ILanguageModel inner, RedactingLanguageModelOptions options)
        {
            if (inner == null)
            {
                throw new ArgumentNullException(nameof(inner));
            }
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            _inner = inner;
            _options = options;
        }

        /// <summary>
        /// The inner model's name with the documented suffix <c>+aiuseguard</c>, so provenance records that the guard
        /// stood between the caller and the model.
        /// </summary>
        public string Name { get { return _inner.Name + Suffix; } }

        /// <summary>
        /// Masks the prompt, writes its audit entries, sends the masked prompt to the inner model and, when asked,
        /// restores the reply. The inner model never receives an unmasked prompt.
        /// </summary>
        /// <param name="prompt">The prompt to guard. Not null.</param>
        /// <param name="ct">Cancels the audit writes and the inner call; passed to both unchanged.</param>
        /// <returns>The model's reply, with its placeholders restored when the options ask for it.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="prompt"/> is null.</exception>
        /// <exception cref="InvalidOperationException">
        /// The correlation id provider returned a blank id, or the engine returned a result that breaks its own rule.
        /// </exception>
        /// <exception cref="PromptBlockedException">
        /// A blocking detector matched the prompt; the audit entries are written, and the inner model is not called.
        /// </exception>
        public async Task<string> Complete(string prompt, CancellationToken ct)
        {
            if (prompt == null)
            {
                throw new ArgumentNullException(nameof(prompt));
            }

            string correlationId = _options.CorrelationIdProvider();
            if (string.IsNullOrWhiteSpace(correlationId))
            {
                throw new InvalidOperationException(
                    "The correlation id provider returned no id, so the audit entries cannot name this call.");
            }

            RedactionResult result = _options.Engine.Redact(prompt, _options.Policy);
            await _options.Auditor.RecordAsync(result, prompt, correlationId, ct).ConfigureAwait(false);

            if (result.IsBlocked)
            {
                if (result.blockedCategory == null)
                {
                    throw new InvalidOperationException(
                        "A blocked result must name the category that blocked the prompt.");
                }

                throw new PromptBlockedException(result.blockedCategory.Value.ToString());
            }
            if (result.MaskedText == null)
            {
                throw new InvalidOperationException(
                    "A result that is not blocked must carry the masked prompt.");
            }

            string reply = await _inner.Complete(result.MaskedText, ct).ConfigureAwait(false);
            if (_options.restorePlaceholders && result.TokenMap.Count > 0)
            {
                return result.Restore(reply);
            }

            return reply;
        }
    }
}
