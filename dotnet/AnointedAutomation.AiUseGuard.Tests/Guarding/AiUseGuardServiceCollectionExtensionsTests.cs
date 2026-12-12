// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.AiUseGuard;
using AnointedAutomation.AiUseGuard.Audit;
using AnointedAutomation.AiUseGuard.Detectors;
using AnointedAutomation.AiUseGuard.Guarding;
using AnointedAutomation.AiUseGuard.Redaction;
using AnointedAutomation.Concepts.Reasoning.Language;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AnointedAutomation.AiUseGuard.Tests.Guarding
{
    /// <summary>
    /// Tests the container helper: it wraps the adapter's registration and keeps its lifetime, and it refuses to run
    /// when no adapter is registered.
    /// </summary>
    public class AiUseGuardServiceCollectionExtensionsTests
    {
        /// <summary>Proves the helper replaces the last model registration with the guard, with the same lifetime.</summary>
        [Fact]
        public void AddAiUseGuard_AfterTransientModel_ResolvesRedactingWrapperWithSameLifetime()
        {
            ServiceCollection services = new ServiceCollection();
            services.AddTransient<ILanguageModel>(provider => new RecordingLanguageModel("fake-model"));

            services.AddAiUseGuard(provider => Options());

            ServiceDescriptor descriptor = Assert.Single(services);
            Assert.Equal(ServiceLifetime.Transient, descriptor.Lifetime);
            using (ServiceProvider provider = services.BuildServiceProvider())
            {
                ILanguageModel resolved = provider.GetRequiredService<ILanguageModel>();

                Assert.IsType<RedactingLanguageModel>(resolved);
                Assert.Equal("fake-model+aiuseguard", resolved.Name);
            }
        }

        /// <summary>Proves the helper refuses a container that has no language model to wrap.</summary>
        [Fact]
        public void AddAiUseGuard_NoModelRegistered_ThrowsInvalidOperation()
        {
            ServiceCollection services = new ServiceCollection();

            InvalidOperationException error = Assert.Throws<InvalidOperationException>(
                () => services.AddAiUseGuard(provider => Options()));

            Assert.Contains("language model adapter", error.Message, StringComparison.Ordinal);
        }

        private static RedactingLanguageModelOptions Options()
        {
            return new RedactingLanguageModelOptions(
                new RedactionEngine(),
                new RedactionPolicy(BuiltInDetectors.All(), MaskingKind.Label),
                new RedactionAuditor(new InMemoryAuditSink(), TestGuards.AuditKey, new FixedTimeProvider()),
                () => "call-1",
                false);
        }
    }
}
