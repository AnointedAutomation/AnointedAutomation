// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using AnointedAutomation.Concepts.Reasoning.Language;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AnointedAutomation.Concepts.OpenAI.Tests
{
    public class ServiceCollectionTests
    {
        private static IConfigurationSection Section(Dictionary<string, string?> values)
        {
            return new ConfigurationBuilder().AddInMemoryCollection(values).Build().GetSection("OpenAI");
        }

        private static Dictionary<string, string?> Complete()
        {
            return new Dictionary<string, string?>
            {
                ["OpenAI:ApiKey"] = TestKit.ApiKey,
                ["OpenAI:Model"] = TestKit.ModelId,
                ["OpenAI:MaxTokens"] = "4096",
                ["OpenAI:TimeoutSeconds"] = "60",
                ["OpenAI:MaxAttempts"] = "3",
                ["OpenAI:RetryBaseDelayMilliseconds"] = "500",
            };
        }

        /// <summary>
        /// Proves that AddOpenAILanguageModel registers the adapter and that the resolved ILanguageModel is it.
        /// </summary>
        [Fact]
        public void AddOpenAILanguageModel_ResolvesTheAdapter_AsTheLanguageModel()
        {
            // Arrange
            ServiceCollection services = new ServiceCollection();
            services.AddOpenAILanguageModel(Section(Complete()));

            // Act
            using (ServiceProvider provider = services.BuildServiceProvider())
            {
                ILanguageModel model = provider.GetRequiredService<ILanguageModel>();

                // Assert
                Assert.IsType<OpenAILanguageModel>(model);
                Assert.Equal("openai/" + TestKit.ModelId, model.Name);
            }
        }

        /// <summary>
        /// Proves that registration fails fast with a configuration exception when the section is missing.
        /// </summary>
        [Fact]
        public void AddOpenAILanguageModel_FailsFast_WhenTheSectionIsMissing()
        {
            // Arrange
            ServiceCollection services = new ServiceCollection();
            IConfigurationSection empty = Section(new Dictionary<string, string?>());

            // Act
            OpenAIConfigurationException failed = Assert.Throws<OpenAIConfigurationException>(
                () => services.AddOpenAILanguageModel(empty));

            // Assert
            Assert.Contains("OpenAI", failed.Message, System.StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves that registration fails fast and names ApiKey when the key is missing.
        /// </summary>
        [Fact]
        public void AddOpenAILanguageModel_FailsFast_WhenTheKeyIsMissing()
        {
            // Arrange
            Dictionary<string, string?> values = Complete();
            values.Remove("OpenAI:ApiKey");
            ServiceCollection services = new ServiceCollection();

            // Act
            OpenAIConfigurationException failed = Assert.Throws<OpenAIConfigurationException>(
                () => services.AddOpenAILanguageModel(Section(values)));

            // Assert
            Assert.Contains("ApiKey", failed.Message, System.StringComparison.Ordinal);
        }
    }
}
