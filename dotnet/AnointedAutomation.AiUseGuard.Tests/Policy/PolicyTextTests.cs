// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.AiUseGuard.Policy;
using Xunit;

namespace AnointedAutomation.AiUseGuard.Tests.Policy
{
    /// <summary>
    /// Tests the text table: every template is required, so a policy section is never sent empty.
    /// </summary>
    public sealed class PolicyTextTests
    {
        /// <summary>Proves a text table with a blank template is refused, naming the blank template's parameter.</summary>
        [Fact]
        public void Constructor_BlankTemplate_Throws()
        {
            PolicyText english = PolicyText.English;

            ArgumentException error = Assert.Throws<ArgumentException>(() => new PolicyText(
                new PolicyIntroduction
                {
                    Purpose = " ",
                    Scope = english.Scope,
                    ApprovedTools = english.ApprovedTools,
                    DataWeNeverEnter = english.DataWeNeverEnter,
                },
                english.HumanReview,
                english.Disclosure,
                english.IncidentResponse,
                english.Training,
                english.ReviewAndOwnership,
                english.Footer));

            Assert.Equal("purpose", error.ParamName);
        }
    }
}
