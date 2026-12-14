// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.AiUseGuard.Policy;
using Xunit;

namespace AnointedAutomation.AiUseGuard.Tests.Policy
{
    /// <summary>
    /// Tests one data class: it needs a name and a description, so a bullet in the policy always tells the reader which
    /// data it covers.
    /// </summary>
    public sealed class DataClassTests
    {
        /// <summary>Proves a data class with a blank name or a blank description is refused, each naming its parameter.</summary>
        [Fact]
        public void Constructor_BlankNameOrDescription_Throws()
        {
            Assert.Equal(
                "name",
                Assert.Throws<ArgumentException>(
                    () => new DataClass(" ", "Counseling notes and prayer requests.", DataClassRule.Forbidden)).ParamName);
            Assert.Equal(
                "description",
                Assert.Throws<ArgumentException>(
                    () => new DataClass("Pastoral notes", " ", DataClassRule.Forbidden)).ParamName);
        }
    }
}
