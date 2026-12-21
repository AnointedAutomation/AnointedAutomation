// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.AiUseGuard;
using AnointedAutomation.AiUseGuard.Audit;
using AnointedAutomation.AiUseGuard.Detectors;
using AnointedAutomation.AiUseGuard.Guarding;
using Xunit;

namespace AnointedAutomation.AiUseGuard.Tests.Guarding
{
    /// <summary>Tests the decorator options: every value is required and kept, and a null fails fast.</summary>
    public class RedactingLanguageModelOptionsTests
    {
        /// <summary>Proves every required value is kept as it was given.</summary>
        [Fact]
        public void Constructor_AllValues_KeepsThem()
        {
            RedactionPolicy policy = new RedactionPolicy(BuiltInDetectors.All(), MaskingKind.Placeholder);
            RedactionAuditor auditor = new RedactionAuditor(
                new InMemoryAuditSink(),
                TestGuards.AuditKey,
                new FixedTimeProvider());

            RedactingLanguageModelOptions options = new RedactingLanguageModelOptions(
                policy,
                auditor,
                () => "call-1",
                true);

            Assert.Same(policy, options.Policy);
            Assert.Same(auditor, options.Auditor);
            Assert.Equal("call-1", options.CorrelationIdProvider());
            Assert.True(options.restorePlaceholders);
        }

        /// <summary>Proves a null policy, auditor or correlation id provider names the parameter it rejects.</summary>
        [Fact]
        public void Constructor_NullArgument_ThrowsNamingTheParameter()
        {
            RedactionPolicy policy = new RedactionPolicy(BuiltInDetectors.All(), MaskingKind.Label);
            RedactionAuditor auditor = new RedactionAuditor(
                new InMemoryAuditSink(),
                TestGuards.AuditKey,
                new FixedTimeProvider());
            Func<string> provider = () => "call-1";

            Assert.Equal(
                "policy",
                Assert.Throws<ArgumentNullException>(
                    () => new RedactingLanguageModelOptions(null!, auditor, provider, false)).ParamName);
            Assert.Equal(
                "auditor",
                Assert.Throws<ArgumentNullException>(
                    () => new RedactingLanguageModelOptions(policy, null!, provider, false)).ParamName);
            Assert.Equal(
                "correlationIdProvider",
                Assert.Throws<ArgumentNullException>(
                    () => new RedactingLanguageModelOptions(policy, auditor, null!, false)).ParamName);
        }
    }
}
