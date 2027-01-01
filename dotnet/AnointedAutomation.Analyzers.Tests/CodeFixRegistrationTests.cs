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
        [InlineData("AA0007")]
        [InlineData("AA0011")]
        [InlineData("AA0012")]
        [InlineData("AA0013")]
        [InlineData("AA0014")]
        [InlineData("AA0015")]
        [InlineData("AA0016")]
        [InlineData("AA0017")]
        [InlineData("AA0018")]
        [InlineData("AA0121")]
        [InlineData("AA0126")]
        [InlineData("AA0133")]
        [InlineData("AA0134")]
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
    [InlineData("AA0101")]
    [InlineData("AA0102")]
    [InlineData("AA0103")]
    [InlineData("AA0104")]
    [InlineData("AA0105")]
    [InlineData("AA0106")]
    [InlineData("AA0107")]
    [InlineData("AA0108")]
    [InlineData("AA0109")]
    [InlineData("AA0110")]
    [InlineData("AA0111")]
    [InlineData("AA0112")]
    [InlineData("AA0113")]
    [InlineData("AA0114")]
    [InlineData("AA0115")]
    [InlineData("AA0116")]
    [InlineData("AA0117")]
    [InlineData("AA0118")]
    [InlineData("AA0119")]
    [InlineData("AA0120")]
    public void RuleWithoutAFix_HasNoProvider(string id)
        {
            Assert.False(CodeFixProviders.HasProvider(id), "Expected no code-fix provider for " + id);
        }
    }
}
