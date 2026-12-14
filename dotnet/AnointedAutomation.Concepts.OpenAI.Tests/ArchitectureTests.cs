// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Linq;
using System.Reflection;
using AnointedAutomation.Concepts.Reasoning.Language;
using Xunit;

namespace AnointedAutomation.Concepts.OpenAI.Tests
{
    /// <summary>
    /// The dependency points one way: the adapter depends on the core, never the core on the adapter or an AI SDK.
    /// </summary>
    public class ArchitectureTests
    {
        /// <summary>
        /// Proves that the core Concepts assembly references neither this adapter nor the OpenAI SDK.
        /// </summary>
        [Fact]
        public void Core_DoesNotReference_TheAdapterOrTheSdk()
        {
            // Arrange
            Assembly core = typeof(ILanguageModel).Assembly;
            string[] references = core.GetReferencedAssemblies().Select(a => a.Name).OfType<string>().ToArray();

            // Act
            bool referencesAdapter = references.Contains(typeof(OpenAILanguageModel).Assembly.GetName().Name, StringComparer.Ordinal);
            bool referencesSdk = references.Contains(typeof(global::OpenAI.Chat.ChatClient).Assembly.GetName().Name, StringComparer.Ordinal);

            // Assert
            Assert.False(referencesAdapter);
            Assert.False(referencesSdk);
        }

        /// <summary>
        /// Proves that the adapter references the core it implements.
        /// </summary>
        [Fact]
        public void Adapter_References_TheCore()
        {
            // Arrange
            Assembly adapter = typeof(OpenAILanguageModel).Assembly;

            // Act
            string[] references = adapter.GetReferencedAssemblies().Select(a => a.Name).OfType<string>().ToArray();

            // Assert
            Assert.Contains(typeof(ILanguageModel).Assembly.GetName().Name, references);
        }
    }
}
