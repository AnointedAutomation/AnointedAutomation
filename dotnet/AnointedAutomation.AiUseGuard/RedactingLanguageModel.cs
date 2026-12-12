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
    /// no change to the caller. By default the reply is not touched; with <c>restorePlaceholders</c> on, a placeholder
    /// token in the reply comes back as its original value. A blocking sensitive pack refuses the prompt before the
    /// inner model is called.
    /// </summary>
    public sealed class RedactingLanguageModel : ILanguageModel
    {
        private readonly ILanguageModel _inner;
        private readonly PromptRedactor _redactor;
        private readonly bool _restorePlaceholders;

        /// <summary>Creates the decorator; the reply comes back unchanged.</summary>
        /// <param name="inner">The model that receives the masked prompt. Not null.</param>
        /// <param name="redactor">The guard. Not null.</param>
        /// <exception cref="ArgumentNullException"><paramref name="inner"/> or <paramref name="redactor"/> is null.</exception>
        public RedactingLanguageModel(ILanguageModel inner, PromptRedactor redactor)
            : this(inner, redactor, false)
        {
        }

        /// <summary>Creates the decorator and chooses whether the reply is restored.</summary>
        /// <param name="inner">The model that receives the masked prompt. Not null.</param>
        /// <param name="redactor">The guard. Not null.</param>
        /// <param name="restorePlaceholders">
        /// True to put the original values back into the reply, which needs the redactor's placeholder style; false to
        /// return the model's reply unchanged.
        /// </param>
        /// <exception cref="ArgumentNullException"><paramref name="inner"/> or <paramref name="redactor"/> is null.</exception>
        public RedactingLanguageModel(ILanguageModel inner, PromptRedactor redactor, bool restorePlaceholders)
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
            _restorePlaceholders = restorePlaceholders;
        }

        /// <summary>The inner model's name, unchanged, so provenance still names the model that answered.</summary>
        public string Name { get { return _inner.Name; } }

        /// <summary>Redacts the prompt, sends it to the inner model and, when asked, restores the reply.</summary>
        /// <param name="prompt">The prompt to send. Not null.</param>
        /// <param name="ct">Cancels the call.</param>
        /// <returns>The model's reply, restored when <c>restorePlaceholders</c> is on.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="prompt"/> is null.</exception>
        /// <exception cref="PromptBlockedException">A blocking detector matched the prompt; the inner model is not called.</exception>
        public async Task<string> Complete(string prompt, CancellationToken ct)
        {
            if (prompt == null)
            {
                throw new ArgumentNullException(nameof(prompt));
            }

            RedactionResult redaction = _redactor.Redact(prompt);
            if (redaction.MaskedText == null)
            {
                throw new InvalidOperationException("The redactor returned no masked text for a prompt it did not block.");
            }

            string reply = await _inner.Complete(redaction.MaskedText, ct);
            if (_restorePlaceholders)
            {
                return redaction.Restore(reply);
            }

            return reply;
        }
    }
}
