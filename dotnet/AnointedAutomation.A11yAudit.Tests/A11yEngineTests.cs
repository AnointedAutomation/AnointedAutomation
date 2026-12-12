// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using AnointedAutomation.A11yAudit;
using Xunit;

namespace AnointedAutomation.A11yAudit.Tests
{
    /// <summary>
    /// Covers #849: the engine on an empty registry. The engine must run a page with no rules and return nothing, so the
    /// rule issues (#852, #853) add findings without changing the engine.
    /// </summary>
    public class A11yEngineTests
    {
        /// <summary>Proves a page evaluates to no findings while the registry holds no rule.</summary>
        [Fact]
        public void EvaluatePage_NoRules_ReturnsEmpty()
        {
            PageContext context = new PageContext("https://example.com/", false);

            IReadOnlyList<A11yFinding> findings = A11yEngine.EvaluatePage("<html><body><img src=\"x\"></body></html>", context);

            Assert.Empty(findings);
        }
    }
}
