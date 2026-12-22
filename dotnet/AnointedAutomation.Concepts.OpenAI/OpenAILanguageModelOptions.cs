// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Concepts.Providers;

namespace AnointedAutomation.Concepts.OpenAI
{
    /// <summary>
    /// Settings for <see cref="OpenAILanguageModel"/>, bound from configuration. Every value is required:
    /// there are no defaults and no fallback model. Keep the API key in a secret store or environment
    /// configuration, never in source control.
    /// </summary>
    public sealed class OpenAILanguageModelOptions : ProviderOptions
    {
        /// <inheritdoc />
        protected override System.Exception ConfigurationError(string problems)
        {
            return new OpenAIConfigurationException("OpenAI language model configuration is invalid: " + problems + ".", null);
        }
    }
}
