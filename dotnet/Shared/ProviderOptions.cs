// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;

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
        public const int MaxAttemptsLimit = 10;

        /// <summary>
        /// Lists every missing or invalid setting. Empty when the options are usable. Never includes the key's value.
        /// </summary>
        /// <returns>The problems found.</returns>
        public IReadOnlyList<string> Problems()
        {
            List<string> problems = new List<string>();
            if (string.IsNullOrWhiteSpace(ApiKey))
            {
                problems.Add("ApiKey is required");
            }

            if (string.IsNullOrWhiteSpace(Model))
            {
                problems.Add("Model is required");
            }

            if (MaxTokens <= 0)
            {
                problems.Add("MaxTokens must be above zero");
            }

            if (TimeoutSeconds <= 0)
            {
                problems.Add("TimeoutSeconds must be above zero");
            }

            if (MaxAttempts < 1 || MaxAttempts > MaxAttemptsLimit)
            {
                problems.Add("MaxAttempts must be from 1 to " + MaxAttemptsLimit);
            }

            if (RetryBaseDelayMilliseconds <= 0)
            {
                problems.Add("RetryBaseDelayMilliseconds must be above zero");
            }

            return problems;
        }
    }
}
