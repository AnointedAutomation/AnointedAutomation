// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using AnointedAutomation.Concepts.Conscience;
using AnointedAutomation.Concepts.Reasoning.Language;
using AnointedAutomation.Concepts.Anthropic;
using AnointedAutomation.Concepts.OpenAI;
using AnointedAutomation.Concepts.Gemini;

namespace AnointedAutomation.Conscience.Cli
{
    /// <summary>
    /// Builds the conscience engine from configuration. The judging model is configured in the conscience
    /// config and is never taken from the agent being judged, so an agent never grades itself.
    /// </summary>
    public static class ConscienceHost
    {
        /// <summary>
        /// Builds a <see cref="Conscience"/> from configuration. With no override, the provider named in the
        /// <c>Conscience</c> section is wired through its Add*LanguageModel extension and resolved as an
        /// <see cref="IStructuredLanguageModel"/>. The modelOverride exists only for tests and is not a fallback:
        /// production passes null and the provider is required.
        /// </summary>
        /// <param name="configuration">The application configuration. Not null.</param>
        /// <param name="modelOverride">A test-only model factory; null in production.</param>
        /// <returns>The configured conscience engine.</returns>
        /// <exception cref="ArgumentNullException">The configuration is null.</exception>
        /// <exception cref="InvalidOperationException">A required conscience value is missing or the provider is unknown.</exception>
        public static Conscience Build(IConfiguration configuration, Func<ConscienceConfig, IStructuredLanguageModel>? modelOverride)
        {
            if (configuration == null)
            {
                throw new ArgumentNullException(nameof(configuration));
            }

            ConscienceConfig config = ConscienceConfig.Bind(configuration.GetSection("Conscience"));
            IJudgmentStore store = new JsonLinesJudgmentStore(config.StorePath);
            IStructuredLanguageModel model = modelOverride == null
                ? BuildModel(configuration, config)
                : modelOverride(config);

            return new Conscience(config, model, store);
        }

        private static IStructuredLanguageModel BuildModel(IConfiguration configuration, ConscienceConfig config)
        {
            ServiceCollection services = new ServiceCollection();

            if (string.Equals(config.Provider, "Anthropic", StringComparison.Ordinal))
            {
                services.AddAnthropicLanguageModel(configuration.GetSection("Anthropic"));
            }
            else if (string.Equals(config.Provider, "OpenAI", StringComparison.Ordinal))
            {
                services.AddOpenAILanguageModel(configuration.GetSection("OpenAI"));
            }
            else if (string.Equals(config.Provider, "Gemini", StringComparison.Ordinal))
            {
                services.AddGeminiLanguageModel(configuration.GetSection("Gemini"));
            }
            else
            {
                throw new InvalidOperationException("Conscience:Provider is required.");
            }

            ServiceProvider provider = services.BuildServiceProvider();
            ILanguageModel languageModel = provider.GetRequiredService<ILanguageModel>();
            return (IStructuredLanguageModel)languageModel;
        }
    }
}
