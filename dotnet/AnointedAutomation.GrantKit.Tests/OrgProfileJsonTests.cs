// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using AnointedAutomation.GrantKit.Bank;
using AnointedAutomation.GrantKit.Profile;
using Xunit;

namespace AnointedAutomation.GrantKit.Tests
{
    /// <summary>Covers the organization profile the end-to-end matrix loads, so a bad fixture is caught by a focused
    /// test and not only by a golden diff.</summary>
    public class OrgProfileJsonTests
    {
        /// <summary>Proves the documented snake_case fields load into the model, with a valid EIN and the program
        /// list in file order.</summary>
        [Fact]
        public void Load_DocumentedFields_ReadsProfile()
        {
            OrgProfile profile = OrgProfileJson.Load(Fixtures.Profile("example-youth-mission"));

            Assert.Equal("Example Youth Mission", profile.Name);
            Assert.Equal("12-3456701", profile.Ein);
            Assert.True(profile.einValid);
            Assert.Equal("2012", profile.YearFounded);
            Assert.Equal("B90", profile.NteeCode);
            Assert.Single(profile.Programs);
            Assert.Equal("Youth", profile.Programs[0].Name);
            Assert.Equal(480000m, profile.totalRevenue);
        }

        /// <summary>Proves an unknown top-level field is kept, not dropped, so a later template can still ask for
        /// it.</summary>
        [Fact]
        public void Load_UnknownField_KeptInExtra()
        {
            OrgProfile profile = OrgProfileJson.Load(Fixtures.Profile("example-youth-mission"));

            Assert.True(profile.Extra.ContainsKey("demographics_noted"));
            Assert.Equal("\"kept for a later report\"", profile.Extra["demographics_noted"]);
        }

        /// <summary>Proves a malformed EIN is a normal outcome: it is reported through einValid and never
        /// thrown.</summary>
        [Fact]
        public void Load_InvalidEin_ReportsInvalidWithoutThrowing()
        {
            string json = "{\n  \"ein\": \"12-3456\",\n  \"organization_name\": \"Example Organization\"\n}";

            OrgProfile profile = OrgProfileJson.Load(json);

            Assert.False(profile.einValid);
            Assert.Equal("Example Organization", profile.Name);
        }

        /// <summary>Proves a present field of the wrong JSON type fails fast with the JSON path in the message.</summary>
        [Fact]
        public void Load_WrongFieldType_ThrowsWithPath()
        {
            string json = "{\n  \"organization_name\": 12\n}";

            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(
                () => OrgProfileJson.Load(json));

            Assert.Contains("organization_name", error.Message, System.StringComparison.Ordinal);
        }
    }
}
