// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using AnointedAutomation.Concepts.Providers;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace AnointedAutomation.Concepts.Anthropic
{
    /// <summary>
    /// Settings for <see cref="AnthropicLanguageModel"/>, bound from configuration. Every value is required:
    /// there are no defaults and no fallback model. Keep the API key in a secret store or environment
    /// configuration, never in source control.
    /// </summary>
    public sealed partial class AnthropicLanguageModelOptions
    {

        /// <summary>
        /// The Anthropic API key. Required. Never logged.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string? ApiKey { get; set; }

        /// <summary>
        /// Gets whether every setting is present and valid, so <see cref="ApiKey"/> and <see cref="Model"/> are set.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        [MemberNotNullWhen(true, nameof(ApiKey), nameof(Model))]
        public bool IsValid
        {
            get
            {
                return Problems().Count == 0;
            }
        }

        /// <summary>
        /// How many calls to make in total when the API fails with a transient error. Required, 1 to <see cref="MaxAttemptsLimit"/>.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public int MaxAttempts { get; set; }

        /// <summary>
        /// The most tokens one reply may use. Required, above zero.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int MaxTokens { get; set; }

        /// <summary>
        /// The Claude model id, for example "claude-opus-5-5". Required.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string? Model { get; set; }

        /// <summary>
        /// The first backoff delay in milliseconds; it doubles on each retry. Required, above zero.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public int RetryBaseDelayMilliseconds { get; set; }

        /// <summary>
        /// The time allowed for one HTTP call, in seconds. Required, above zero.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public int TimeoutSeconds { get; set; }

        /// <summary>Lists invalid settings without exposing the API key.</summary>
        public IReadOnlyList<string> Problems()
        {
            return ProviderOptionsValidator.Problems(ApiKey, Model, MaxTokens, TimeoutSeconds, MaxAttempts, RetryBaseDelayMilliseconds);
        }

        /// <summary>
        /// Throws <see cref="AnthropicConfigurationException"/> naming every problem when the options are not usable.
        /// </summary>
        [MemberNotNull(nameof(ApiKey), nameof(Model))]
        public void ThrowIfInvalid()
        {
            if (!IsValid)
            {
                throw new AnthropicConfigurationException("Anthropic language model configuration is invalid: " + string.Join("; ", Problems()) + ".", null);
            }
        }
    }
}
