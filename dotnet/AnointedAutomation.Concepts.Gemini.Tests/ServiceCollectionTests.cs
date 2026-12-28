// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Testing.Providers;
using System.Collections.Generic;
using AnointedAutomation.Concepts.Reasoning.Language;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AnointedAutomation.Concepts.Gemini.Tests
{
    public class ServiceCollectionTests
    {

        /// <summary>
        /// Proves a missing ApiKey fails fast with GeminiConfigurationException naming the setting.
        /// </summary>
        [Fact]
        public void AddGeminiLanguageModel_FailsFast_WhenTheKeyIsMissing()
        {
            Dictionary<string, string?> values = Complete();
            values.Remove("Gemini:ApiKey");

            GeminiConfigurationException failed = Assert.Throws<GeminiConfigurationException>(
                () => new ServiceCollection().AddGeminiLanguageModel(Section(values)));

            Assert.Contains("ApiKey", failed.Message, System.StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves a missing configuration section fails fast with GeminiConfigurationException.
        /// </summary>
        [Fact]
        public void AddGeminiLanguageModel_FailsFast_WhenTheSectionIsMissing()
        {
            GeminiConfigurationException failed = Assert.Throws<GeminiConfigurationException>(
                () => new ServiceCollection().AddGeminiLanguageModel(Section(new Dictionary<string, string?>())));

            Assert.Contains("Gemini", failed.Message, System.StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves AddGeminiLanguageModel registers the adapter as ILanguageModel with the gemini-prefixed model name.
        /// </summary>
        [Fact]
        public void AddGeminiLanguageModel_ResolvesTheAdapter_AsTheLanguageModel()
        {
            ServiceCollection services = new ServiceCollection();
            services.AddGeminiLanguageModel(Section(Complete()));

            using (ServiceProvider provider = services.BuildServiceProvider())
            {
                ILanguageModel model = provider.GetRequiredService<ILanguageModel>();
                Assert.IsType<GeminiLanguageModel>(model);
                Assert.Equal("gemini/" + ProviderFixture.ModelId, model.Name);
            }
        }

        private static Dictionary<string, string?> Complete()
        {
            return new Dictionary<string, string?>
            {
                ["Gemini:ApiKey"] = TestKit.ApiKey,
                ["Gemini:Model"] = ProviderFixture.ModelId,
                ["Gemini:MaxTokens"] = "4096",
                ["Gemini:TimeoutSeconds"] = "60",
                ["Gemini:MaxAttempts"] = "3",
                ["Gemini:RetryBaseDelayMilliseconds"] = "500",
            };
        }
        private static IConfigurationSection Section(Dictionary<string, string?> values)
        {
            return new ConfigurationBuilder().AddInMemoryCollection(values).Build().GetSection("Gemini");
        }
    }
}
