// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.AiUseGuard.Guarding;
using AnointedAutomation.AiUseGuard.Redaction;

namespace AnointedAutomation.AiUseGuard
{
    /// <summary>
    /// The guard: a <see cref="RedactionEngine"/> with one style for every category, plus the throw a caller expects
    /// when a detector refuses the prompt. It masks every value the detectors find, keeps the stronger detection of an
    /// overlap and reports what it masked, so a value never reaches the prompt unmarked. A detector whose action is
    /// <see cref="SensitiveContentAction.Block"/> refuses the whole prompt. It is pure and deterministic: it holds no
    /// clock, no hash key and no sink, so the same prompt and options give the same result and
    /// <see cref="Audit.RedactionAuditor"/> writes the audit log from that result.
    /// </summary>
    public sealed class PromptRedactor
    {
        private readonly RedactionEngine _engine;
        private readonly RedactionPolicy _policy;

        /// <summary>Creates a redactor.</summary>
        /// <param name="options">The detectors and the mask style. Not null.</param>
        /// <exception cref="ArgumentNullException"><paramref name="options"/> is null.</exception>
        public PromptRedactor(RedactionOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            _engine = new RedactionEngine();
            _policy = new RedactionPolicy(options.Detectors, options.maskStyle);
        }

        /// <summary>Masks every value the detectors find in one prompt.</summary>
        /// <param name="text">The prompt. Not null.</param>
        /// <returns>The masked prompt, the masked detections and, for the placeholder style, the token map.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
        /// <exception cref="InvalidOperationException">A detector reported a null detection or a span outside the prompt.</exception>
        /// <exception cref="PromptBlockedException">A detector whose action is <see cref="SensitiveContentAction.Block"/> matched the prompt; nothing is masked or sent.</exception>
        public RedactionResult Redact(string text)
        {
            RedactionResult result = _engine.Redact(text, _policy);
            if (!result.IsBlocked)
            {
                return result;
            }
            if (result.blockedCategory == null || result.Detections.Count == 0)
            {
                throw new InvalidOperationException(
                    "A blocked result must name the category that blocked the prompt and its detection.");
            }

            throw new PromptBlockedException(result.blockedCategory.Value.ToString());
        }
    }
}
