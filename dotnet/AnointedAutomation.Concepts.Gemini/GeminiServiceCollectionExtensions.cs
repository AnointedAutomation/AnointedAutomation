// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Net.Http;
using AnointedAutomation.Concepts.Reasoning.Language;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AnointedAutomation.Concepts.Gemini
{
    /// <summary>
    /// Registers <see cref="GeminiLanguageModel"/> as the <see cref="ILanguageModel"/>.
    /// </summary>
    public static class GeminiServiceCollectionExtensions
    {
        /// <summary>
        /// The IHttpClientFactory name whose handler pipeline the adapter sends through; configure proxies or handlers on it.
        /// </summary>
        public const string HttpClientName = "AnointedAutomation.Concepts.Gemini";

        /// <summary>
        /// Binds <see cref="GeminiLanguageModelOptions"/> from <paramref name="section"/>, validates it at once
        /// (throwing <see cref="GeminiConfigurationException"/> when ApiKey, Model or another setting is missing),
        /// and registers the adapter (over the named HTTP client <see cref="HttpClientName"/>) resolved as <see cref="ILanguageModel"/>.
        /// </summary>
        /// <param name="services">The service collection.</param>
        /// <param name="section">The configuration section holding the options, for example "Gemini".</param>
        /// <returns>The same collection.</returns>
        public static IServiceCollection AddGeminiLanguageModel(this IServiceCollection services, IConfigurationSection section)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(section);

            GeminiLanguageModelOptions? options = section.Get<GeminiLanguageModelOptions>();
            if (options == null)
            {
                throw new GeminiConfigurationException("Configuration section '" + section.Path + "' is missing or empty; ApiKey, Model, MaxTokens, TimeoutSeconds, MaxAttempts and RetryBaseDelayMilliseconds are required.", null);
            }

            options.ThrowIfInvalid();
            services.AddSingleton(options);

            services.AddHttpClient(HttpClientName);
            services.AddTransient<ILanguageModel>(provider => new GeminiLanguageModel(
                provider.GetRequiredService<IHttpMessageHandlerFactory>().CreateHandler(HttpClientName),
                provider.GetRequiredService<GeminiLanguageModelOptions>()));
            return services;
        }
    }
}
