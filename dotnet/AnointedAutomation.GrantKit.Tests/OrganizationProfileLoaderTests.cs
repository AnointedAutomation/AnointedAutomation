// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.GrantKit.Mapping;
using AnointedAutomation.GrantKit.Profile;
using Xunit;

namespace AnointedAutomation.GrantKit.Tests
{
    /// <summary>
    /// Tests the Candid-aligned profile import: one JSON object in, a profile or a finding out, with no call to Candid.
    /// </summary>
    public sealed class OrganizationProfileLoaderTests
    {
        /// <summary>Proves a full object builds a profile, and the years are read as whole numbers.</summary>
        [Fact]
        public void FromJson_KnownFields_BuildsProfile()
        {
            string json = "{ \"name\": \"Grace Table\", \"ein\": \"12-3456789\", \"mission\": \"We feed neighbors.\","
                + " \"website\": \"https://example.org\", \"phone\": \"555-234-5678\", \"email\": \"hello@example.org\","
                + " \"address\": \"12 Main St\", \"city\": \"Springfield\", \"state\": \"IL\","
                + " \"postalCode\": \"62704\", \"country\": \"US\", \"contactName\": \"Anna Hale\","
                + " \"contactEmail\": \"anna@example.org\", \"nteeCode\": \"K30\", \"subsection\": \"501(c)(3)\","
                + " \"foundingYear\": 1998, \"rulingYear\": 1999 }";

            ProfileImport result = OrganizationProfileLoader.FromJson(json);

            Assert.Empty(result.Findings);
            OrganizationProfile profile = Assert.IsType<OrganizationProfile>(result.Profile);
            Assert.Equal("Grace Table", profile.Name);
            Assert.Equal("12-3456789", profile.ein);
            Assert.Equal("12 Main St", profile.AddressLine);
            Assert.Equal("K30", profile.NteeCode);
            Assert.Equal(1998, profile.foundingYear);
            Assert.Equal(1999, profile.rulingYear);
        }

        /// <summary>Proves an unknown key is reported and never guessed into a known field.</summary>
        [Fact]
        public void FromJson_UnknownKey_ReportsProfileUnknownField()
        {
            ProfileImport result = OrganizationProfileLoader.FromJson(
                "{ \"name\": \"Grace Table\", \"twitter\": \"@gracetable\" }");

            MappingFinding finding = Assert.Single(result.Findings);
            Assert.Equal(FindingCodes.ProfileUnknownField, finding.Code);
            Assert.Equal(FindingSeverity.Warning, finding.severity);
            Assert.Equal("twitter", finding.Path);
            Assert.NotNull(result.Profile);
        }

        /// <summary>Proves an employer identification number that is not nine digits is dropped and reported.</summary>
        [Fact]
        public void FromJson_InvalidEin_ReportsProfileInvalidEin()
        {
            ProfileImport result = OrganizationProfileLoader.FromJson(
                "{ \"name\": \"Grace Table\", \"ein\": \"12345\" }");

            MappingFinding finding = Assert.Single(result.Findings);
            Assert.Equal(FindingCodes.ProfileInvalidEin, finding.Code);
            Assert.Equal(FindingSeverity.Error, finding.severity);
            Assert.Null(Assert.IsType<OrganizationProfile>(result.Profile).ein);
        }

        /// <summary>Proves a profile without a name is an error finding and yields no profile.</summary>
        [Fact]
        public void FromJson_MissingName_ReportsMissingRequiredAndNoProfile()
        {
            ProfileImport result = OrganizationProfileLoader.FromJson("{ \"city\": \"Springfield\" }");

            MappingFinding finding = Assert.Single(result.Findings);
            Assert.Equal(FindingCodes.MissingRequired, finding.Code);
            Assert.Equal(FindingSeverity.Error, finding.severity);
            Assert.Null(result.Profile);
        }

        /// <summary>Proves a founding year that is not a year is dropped and reported.</summary>
        [Fact]
        public void FromJson_NonNumericYear_ReportsTypeMismatch()
        {
            ProfileImport result = OrganizationProfileLoader.FromJson(
                "{ \"name\": \"Grace Table\", \"foundingYear\": \"long ago\" }");

            MappingFinding finding = Assert.Single(result.Findings);
            Assert.Equal(FindingCodes.TypeMismatch, finding.Code);
            Assert.Equal("foundingYear", finding.Path);
            Assert.Null(Assert.IsType<OrganizationProfile>(result.Profile).foundingYear);
        }

        /// <summary>Proves a JSON array is refused as a profile with an error finding, not an exception.</summary>
        [Fact]
        public void FromJson_RootIsArray_ReportsTypeMismatch()
        {
            ProfileImport result = OrganizationProfileLoader.FromJson("[ \"Grace Table\" ]");

            Assert.Null(result.Profile);
            MappingFinding finding = Assert.Single(result.Findings);
            Assert.Equal(FindingCodes.TypeMismatch, finding.Code);
            Assert.Equal(FindingSeverity.Error, finding.severity);
        }

        /// <summary>Proves blank profile JSON is an argument error.</summary>
        [Fact]
        public void FromJson_Blank_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => OrganizationProfileLoader.FromJson(" \n "));
        }
    }
}
