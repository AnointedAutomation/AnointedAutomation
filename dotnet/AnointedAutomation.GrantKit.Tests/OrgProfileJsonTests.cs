// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.GrantKit.Mapping;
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

            Assert.Equal("Example Youth Mission", profile.OrganizationName);
            Assert.Equal("12-3456701", profile.Ein);
            Assert.Equal(2012, profile.yearFounded);
            Assert.Equal("B90", profile.NteeCode);
            Assert.Single(profile.Programs);
            Assert.Equal("Youth", profile.Programs[0].Name);
            Assert.Equal(480000m, profile.totalRevenue);
            Assert.Empty(profile.LoadFindings);
        }

        /// <summary>Proves an unknown top-level field is kept in the extra bag and reported once as an info
        /// finding, so a later template can still ask for it.</summary>
        [Fact]
        [Trait("finding", FindingCodes.ProfileUnknownField)]
        public void Load_UnknownField_KeptInExtra()
        {
            string json = "{\n  \"organization_name\": \"Example Organization\",\n  \"demographics_noted\": \"kept for a later report\"\n}";

            OrgProfile profile = OrgProfileJson.Load(json);

            Assert.Equal("kept for a later report", profile.Extra.GetProperty("demographics_noted").GetString());
            MappingFinding finding = Assert.Single(profile.LoadFindings);
            Assert.Equal(FindingCodes.ProfileUnknownField, finding.Code);
            Assert.Equal(FindingSeverity.Info, finding.severity);
            Assert.Equal("demographics_noted", finding.Path);
        }

        /// <summary>Proves a malformed EIN is a normal outcome: it is reported as a warning finding and never
        /// thrown.</summary>
        [Fact]
        [Trait("finding", FindingCodes.ProfileInvalidEin)]
        public void Load_InvalidEin_ReportsInvalidWithoutThrowing()
        {
            string json = "{\n  \"ein\": \"12-3456\",\n  \"organization_name\": \"Example Organization\"\n}";

            OrgProfile profile = OrgProfileJson.Load(json);

            Assert.Equal("12-3456", profile.Ein);
            Assert.Equal("Example Organization", profile.OrganizationName);
            MappingFinding finding = Assert.Single(profile.LoadFindings);
            Assert.Equal(FindingCodes.ProfileInvalidEin, finding.Code);
            Assert.Equal(FindingSeverity.Warning, finding.severity);
        }

        /// <summary>Proves a present field of the wrong JSON type is a finding that names the field and leaves the
        /// value null, never a throw.</summary>
        [Fact]
        [Trait("finding", FindingCodes.TypeMismatch)]
        public void Load_WrongFieldType_ReportsTypeMismatch()
        {
            string json = "{\n  \"organization_name\": 12\n}";

            OrgProfile profile = OrgProfileJson.Load(json);

            Assert.Null(profile.OrganizationName);
            MappingFinding finding = Assert.Single(profile.LoadFindings);
            Assert.Equal(FindingCodes.TypeMismatch, finding.Code);
            Assert.Equal(FindingSeverity.Warning, finding.severity);
            Assert.Equal("organization_name", finding.Path);
        }
    }
}
