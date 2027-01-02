// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Proves which rules ship a code fix. AA0004, AA0005 and AA0006 deliberately have none: the right failure for a
    /// fallback, the right log line for a catch and the right handling for a swallowed exception are design choices,
    /// not a mechanical rewrite.
    /// </summary>
    public class CodeFixRegistrationTests
    {
        /// <summary>
        /// Proves the rewrite rules are offered a fix.
        /// </summary>
        /// <param name="id">The diagnostic id.</param>
        [Theory]
        [InlineData("AA0001")]
        [InlineData("AA0002")]
        [InlineData("AA0003")]
        [InlineData("AA0032")]
        [InlineData("AA0033")]
        [InlineData("AA0034")]
        [InlineData("AA0007")]
        [InlineData("AA0011")]
        [InlineData("AA0012")]
        [InlineData("AA0013")]
        [InlineData("AA0014")]
        [InlineData("AA0015")]
        [InlineData("AA0016")]
        [InlineData("AA0017")]
        [InlineData("AA0018")]
        public void RuleWithAFix_HasAProvider(string id)
        {
            Assert.True(CodeFixProviders.HasProvider(id), "Expected a code-fix provider for " + id);
        }

        /// <summary>
        /// Proves the three design rules are not offered a fix, so a developer chooses the failure, the log line or
        /// the handling instead of accepting a mechanical one.
        /// </summary>
        /// <param name="id">The diagnostic id.</param>
        [Theory]
        [InlineData("AA0004")]
        [InlineData("AA0005")]
        [InlineData("AA0006")]
        public void RuleWithoutAFix_HasNoProvider(string id)
        {
            Assert.False(CodeFixProviders.HasProvider(id), "Expected no code-fix provider for " + id);
        }
    }
}
