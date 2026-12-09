// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Linq;
using System.Reflection;
using AnointedAutomation.Concepts.Reasoning.Language;
using Xunit;

namespace AnointedAutomation.Concepts.Gemini.Tests
{
    /// <summary>
    /// The dependency points one way: the adapter depends on the core, never the core on the adapter or an AI SDK.
    /// </summary>
    public class ArchitectureTests
    {
        /// <summary>
        /// Proves the core assembly references neither the Gemini adapter nor the Google Gen AI SDK.
        /// </summary>
        [Fact]
        public void Core_DoesNotReference_TheAdapterOrTheSdk()
        {
            Assembly core = typeof(ILanguageModel).Assembly;
            string[] references = core.GetReferencedAssemblies().Select(a => a.Name).OfType<string>().ToArray();

            Assert.DoesNotContain(typeof(GeminiLanguageModel).Assembly.GetName().Name, references);
            Assert.DoesNotContain(typeof(global::Google.GenAI.Client).Assembly.GetName().Name, references);
            Assert.DoesNotContain(references, name => name.StartsWith("Google.GenAI", StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves the adapter assembly references the core package it implements.
        /// </summary>
        [Fact]
        public void Adapter_References_TheCore()
        {
            string[] references = typeof(GeminiLanguageModel).Assembly.GetReferencedAssemblies().Select(a => a.Name).OfType<string>().ToArray();

            Assert.Contains(typeof(ILanguageModel).Assembly.GetName().Name, references);
        }
    }
}
