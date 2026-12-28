// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;

namespace AnointedAutomation.Concepts.Providers
{
    internal static class ProviderOptionsValidator
    {
        internal const int MaxAttemptsLimit = 10;

        internal static IReadOnlyList<string> Problems(string? apiKey, string? model, int maxTokens,
            int timeoutSeconds, int maxAttempts, int retryBaseDelayMilliseconds)
        {
            List<string> problems = new List<string>();
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                problems.Add("ApiKey is required");
            }

            if (string.IsNullOrWhiteSpace(model))
            {
                problems.Add("Model is required");
            }

            if (maxTokens <= 0)
            {
                problems.Add("MaxTokens must be above zero");
            }

            if (timeoutSeconds <= 0)
            {
                problems.Add("TimeoutSeconds must be above zero");
            }

            if (maxAttempts < 1 || maxAttempts > MaxAttemptsLimit)
            {
                problems.Add("MaxAttempts must be from 1 to " + MaxAttemptsLimit);
            }

            if (retryBaseDelayMilliseconds <= 0)
            {
                problems.Add("RetryBaseDelayMilliseconds must be above zero");
            }

            return problems;
        }
    }
}
