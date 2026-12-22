// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading;
using System.Threading.Tasks;

#if AA_ANTHROPIC
namespace AnointedAutomation.Concepts.Anthropic
#elif AA_GEMINI
namespace AnointedAutomation.Concepts.Gemini
#else
namespace AnointedAutomation.Concepts.OpenAI
#endif
{
#if AA_ANTHROPIC
    public sealed partial class AnthropicLanguageModel
#elif AA_GEMINI
    public sealed partial class GeminiLanguageModel
#else
    public sealed partial class OpenAILanguageModel
#endif
    {
        internal const string SystemInstruction =
            "You answer for the AnointedAutomation.Concepts reasoning engine. Reply with exactly one JSON object that matches "
            + "the JSON schema in the user's message, answering every field in this single reply. No prose, no code fences.";

        /// <inheritdoc />
        public Task<string> Complete(string prompt, string replySchema, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(replySchema))
            {
                throw new ArgumentException("The reply schema is empty.", nameof(replySchema));
            }

            return CompleteWith(prompt, schemas.GetOrAdd(replySchema, ReplySchemaFormat.Create), ct);
        }
    }
}
