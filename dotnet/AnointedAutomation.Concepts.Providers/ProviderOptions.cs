// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Concepts.Providers;

#if AA_ANTHROPIC
namespace AnointedAutomation.Concepts.Anthropic
#elif AA_GEMINI
namespace AnointedAutomation.Concepts.Gemini
#else
namespace AnointedAutomation.Concepts.OpenAI
#endif
{
#if AA_ANTHROPIC
    public sealed partial class AnthropicLanguageModelOptions
#elif AA_GEMINI
    public sealed partial class GeminiLanguageModelOptions
#else
    public sealed partial class OpenAILanguageModelOptions
#endif
    {
        /// <summary>
        /// The upper bound for <see cref="MaxAttempts"/>, so a typo cannot turn into an unbounded retry loop.
        /// </summary>
        public const int MaxAttemptsLimit = ProviderOptionsValidator.MaxAttemptsLimit;
    }
}
