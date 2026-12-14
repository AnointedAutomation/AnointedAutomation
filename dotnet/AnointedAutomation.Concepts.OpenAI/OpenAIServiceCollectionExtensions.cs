// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Net.Http;
using AnointedAutomation.Concepts.Reasoning.Language;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AnointedAutomation.Concepts.OpenAI
{
    /// <summary>
    /// Registers <see cref="OpenAILanguageModel"/> as the <see cref="ILanguageModel"/>.
    /// </summary>
    public static class OpenAIServiceCollectionExtensions
    {
        /// <summary>
        /// The IHttpClientFactory name whose handler pipeline the adapter sends through; configure proxies or handlers on it.
        /// </summary>
        public const string HttpClientName = "AnointedAutomation.Concepts.OpenAI";

        /// <summary>
        /// Binds <see cref="OpenAILanguageModelOptions"/> from <paramref name="section"/>, validates it at once
        /// (throwing <see cref="OpenAIConfigurationException"/> when ApiKey, Model or another setting is missing),
        /// and registers the adapter (over the named HTTP client <see cref="HttpClientName"/>) resolved as <see cref="ILanguageModel"/>.
        /// </summary>
        /// <param name="services">The service collection.</param>
        /// <param name="section">The configuration section holding the options, for example "OpenAI".</param>
        /// <returns>The same collection.</returns>
        public static IServiceCollection AddOpenAILanguageModel(this IServiceCollection services, IConfigurationSection section)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(section);

            OpenAILanguageModelOptions? options = section.Get<OpenAILanguageModelOptions>();
            if (options == null)
            {
                throw new OpenAIConfigurationException("Configuration section '" + section.Path + "' is missing or empty; ApiKey, Model, MaxTokens, TimeoutSeconds, MaxAttempts and RetryBaseDelayMilliseconds are required.", null);
            }

            options.ThrowIfInvalid();
            services.AddSingleton(options);

            services.AddHttpClient(HttpClientName);
            services.AddTransient<ILanguageModel>(provider => new OpenAILanguageModel(
                provider.GetRequiredService<IHttpMessageHandlerFactory>().CreateHandler(HttpClientName),
                provider.GetRequiredService<OpenAILanguageModelOptions>()));
            return services;
        }
    }
}
