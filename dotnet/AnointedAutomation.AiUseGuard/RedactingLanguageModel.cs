// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Concepts.Reasoning.Language;

namespace AnointedAutomation.AiUseGuard
{
    /// <summary>
    /// Wraps any <see cref="ILanguageModel"/> and redacts the prompt before the model sees it. It implements the same
    /// port, so it drops over an Anthropic, OpenAI or Gemini adapter (or a test fake) with no change to the adapter and
    /// no change to the caller. The reply is not touched: this guards what leaves, not what comes back.
    /// </summary>
    public sealed class RedactingLanguageModel : ILanguageModel
    {
        private readonly ILanguageModel _inner;
        private readonly PromptRedactor _redactor;

        /// <summary>Creates the decorator.</summary>
        /// <param name="inner">The model that receives the masked prompt. Not null.</param>
        /// <param name="redactor">The guard. Not null.</param>
        /// <exception cref="ArgumentNullException"><paramref name="inner"/> or <paramref name="redactor"/> is null.</exception>
        public RedactingLanguageModel(ILanguageModel inner, PromptRedactor redactor)
        {
            if (inner == null)
            {
                throw new ArgumentNullException(nameof(inner));
            }
            if (redactor == null)
            {
                throw new ArgumentNullException(nameof(redactor));
            }

            _inner = inner;
            _redactor = redactor;
        }

        /// <summary>The inner model's name, unchanged, so provenance still names the model that answered.</summary>
        public string Name { get { return _inner.Name; } }

        /// <summary>Redacts the prompt, then sends it to the inner model.</summary>
        /// <param name="prompt">The prompt to send. Not null.</param>
        /// <param name="ct">Cancels the call.</param>
        /// <returns>The model's raw reply.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="prompt"/> is null.</exception>
        public Task<string> Complete(string prompt, CancellationToken ct)
        {
            if (prompt == null)
            {
                throw new ArgumentNullException(nameof(prompt));
            }

            RedactionResult redaction = _redactor.Redact(prompt);
            return _inner.Complete(redaction.RedactedText, ct);
        }
    }
}
