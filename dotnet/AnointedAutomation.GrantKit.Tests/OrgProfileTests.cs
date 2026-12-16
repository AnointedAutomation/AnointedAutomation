// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using AnointedAutomation.GrantKit.Bank;
using AnointedAutomation.GrantKit.Mapping;
using AnointedAutomation.GrantKit.Profile;
using AnointedAutomation.GrantKit.Rendering;
using AnointedAutomation.GrantKit.Templates;
using Xunit;

namespace AnointedAutomation.GrantKit.Tests
{
    /// <summary>
    /// Tests the Candid-aligned organization profile: one JSON object in the documented names, findings for what does
    /// not fit, sensitive data kept out of reports and <c>profile.</c> paths in a template. No call is made to Candid.
    /// </summary>
    public sealed class OrgProfileTests
    {
        private static readonly DateTimeOffset Written =
            new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

        /// <summary>
        /// The example profile loads from the documented names and fills <c>profile.mission</c> and
        /// <c>profile.programs[0].name</c> in the example common-application template.
        /// </summary>
        [Fact]
        public void Load_DocumentedNames_MapsMissionAndFirstProgram()
        {
            OrgProfile profile = OrgProfileJson.Load(Fixture("profiles/example-org.json"));
            ReportTemplate template = TemplateLoader.FromYaml(Fixture("templates/common-application-example.yaml"));

            MappedReport report = Mapper().Map(template, EmptyData(), profile);

            Assert.Equal(
                "We help rural families learn together after school and in the summer.",
                Field(report, "mission").Text);
            Assert.Equal("After-school reading circle", Field(report, "first-program").Text);
            Assert.Equal("812,345.67 USD", Field(report, "revenue").Text);
        }

        /// <summary>An employer identification number that is not nine digits is a warning finding naming the field.</summary>
        [Fact]
        [Trait("finding", FindingCodes.ProfileInvalidEin)]
        public void Load_BadEin_FindingNamesField()
        {
            OrgProfile profile = OrgProfileJson.Load(Fixture("profiles/bad-ein.json"));

            MappingFinding finding = Assert.Single(profile.LoadFindings);
            Assert.Equal(FindingCodes.ProfileInvalidEin, finding.Code);
            Assert.Equal(FindingSeverity.Warning, finding.severity);
            Assert.Equal("ein", finding.FieldId);
            Assert.Equal("12345", profile.Ein);
        }

        /// <summary>The same nine digits without a dash are a valid employer identification number.</summary>
        [Fact]
        public void Load_EinWithoutDash_Valid()
        {
            OrgProfile profile = OrgProfileJson.Load("{ \"ein\": \"123456789\" }");

            Assert.Empty(profile.LoadFindings);
            Assert.Equal("123456789", profile.Ein);
        }

        /// <summary>A name the kit does not know is kept in the extra bag and reported once as info.</summary>
        [Fact]
        [Trait("finding", FindingCodes.ProfileUnknownField)]
        public void Load_UnknownField_InExtraWithInfoFinding()
        {
            OrgProfile profile = OrgProfileJson.Load(
                "{ \"organization_name\": \"Cedar River\", \"twitter\": \"@cedarriver\" }");

            MappingFinding finding = Assert.Single(profile.LoadFindings);
            Assert.Equal(FindingCodes.ProfileUnknownField, finding.Code);
            Assert.Equal(FindingSeverity.Info, finding.severity);
            Assert.Equal("twitter", finding.Path);
            Assert.Equal("@cedarriver", profile.Extra.GetProperty("twitter").GetString());
        }

        /// <summary>A revenue that is not a number leaves the property null and reports a type mismatch.</summary>
        [Fact]
        public void Load_RevenueNotNumber_NullAndTypeMismatch()
        {
            OrgProfile profile = OrgProfileJson.Load(
                "{ \"organization_name\": \"Cedar River\", \"total_revenue\": \"lots\" }");

            Assert.Null(profile.totalRevenue);
            MappingFinding finding = Assert.Single(profile.LoadFindings);
            Assert.Equal(FindingCodes.TypeMismatch, finding.Code);
            Assert.Equal("total_revenue", finding.Path);
        }

        /// <summary>
        /// A field that names the parent <c>profile.demographics</c> path is left out with a sensitive-excluded
        /// finding, so the report cannot leak people's data through a whole object.
        /// </summary>
        [Fact]
        [Trait("finding", FindingCodes.SensitiveExcluded)]
        public void Map_DemographicsParentPath_ExcludedWithFinding()
        {
            OrgProfile profile = OrgProfileJson.Load(Fixture("profiles/example-org.json"));
            ReportTemplate template = OneField("share", "profile.demographics");

            MappedReport report = Mapper().Map(template, EmptyData(), profile);

            Assert.Null(Field(report, "share").Text);
            MappingFinding finding = Assert.Single(report.Findings);
            Assert.Equal(FindingCodes.SensitiveExcluded, finding.Code);
            Assert.Equal(FindingSeverity.Warning, finding.severity);
            Assert.Equal("share", finding.FieldId);
        }

        /// <summary>A field that names one demographic value by path includes that value.</summary>
        [Fact]
        public void Map_DemographicsByName_Included()
        {
            OrgProfile profile = OrgProfileJson.Load(Fixture("profiles/example-org.json"));
            ReportTemplate template = OneField("share", "profile.demographics.board_women_percent");

            MappedReport report = Mapper().Map(template, EmptyData(), profile);

            Assert.Equal("52.5", Field(report, "share").Text);
            Assert.Empty(report.Findings);
        }

        /// <summary>
        /// The rendered example report holds no demographic value, because no field in the template names one.
        /// </summary>
        [Fact]
        public void Map_SensitiveNeverInJsonWithoutRequest()
        {
            OrgProfile profile = OrgProfileJson.Load(Fixture("profiles/example-org.json"));
            ReportTemplate template = TemplateLoader.FromYaml(Fixture("templates/common-application-example.yaml"));

            MappedReport report = Mapper().Map(template, EmptyData(), profile);
            string json = new JsonRenderer().Render(template, report);

            Assert.DoesNotContain("52.5", json, StringComparison.Ordinal);
            Assert.DoesNotContain("81.25", json, StringComparison.Ordinal);
            Assert.DoesNotContain("board_women_percent", json, StringComparison.Ordinal);
            Assert.DoesNotContain("clients_rural_percent", json, StringComparison.Ordinal);
            Assert.Contains("Cedar River Learning Center", json, StringComparison.Ordinal);
        }

        /// <summary>
        /// A template that names a profile path cannot be mapped without a profile, because no value could fill it.
        /// </summary>
        [Fact]
        public void Map_ProfilePathWithNullProfile_Throws()
        {
            ReportTemplate template = OneField("mission", "profile.mission");

            Assert.Throws<ArgumentException>(() => Mapper().Map(template, EmptyData(), null));
        }

        /// <summary>A JSON root that is not an object is an argument error, not a half-read profile.</summary>
        [Fact]
        public void Load_NonObjectRoot_Throws()
        {
            Assert.Throws<ArgumentException>(() => OrgProfileJson.Load("[ 1 ]"));
        }

        /// <summary>The load findings of a profile come first in the report of a mapping run.</summary>
        [Fact]
        public void Map_ProfileLoadFindings_ComeFirst()
        {
            OrgProfile profile = OrgProfileJson.Load(Fixture("profiles/bad-ein.json"));

            MappedReport report = Mapper().Map(OneField("name", "profile.organization_name"), EmptyData(), profile);

            Assert.Equal(FindingCodes.ProfileInvalidEin, report.Findings[0].Code);
            Assert.Equal("Cedar River Learning Center", Field(report, "name").Text);
        }

        /// <summary>A founding year that is not a number leaves the property null and reports a type mismatch.</summary>
        [Fact]
        public void Load_YearNotNumber_NullAndTypeMismatch()
        {
            OrgProfile profile = OrgProfileJson.Load(
                "{ \"organization_name\": \"Cedar River\", \"year_founded\": \"long ago\" }");

            Assert.Null(profile.yearFounded);
            MappingFinding finding = Assert.Single(profile.LoadFindings);
            Assert.Equal(FindingCodes.TypeMismatch, finding.Code);
            Assert.Equal("year_founded", finding.Path);
        }

        /// <summary>Programs that are not a list leave the list empty and report a type mismatch.</summary>
        [Fact]
        public void Load_ProgramsNotArray_ReportsTypeMismatch()
        {
            OrgProfile profile = OrgProfileJson.Load(
                "{ \"organization_name\": \"Cedar River\", \"Programs\": \"none\" }");

            Assert.Empty(profile.Programs);
            MappingFinding finding = Assert.Single(profile.LoadFindings);
            Assert.Equal(FindingCodes.TypeMismatch, finding.Code);
            Assert.Equal("Programs", finding.Path);
        }

        /// <summary>A program that is not an object is skipped with a type mismatch that names its position.</summary>
        [Fact]
        public void Load_ProgramItemNotObject_ReportsTypeMismatch()
        {
            OrgProfile profile = OrgProfileJson.Load(
                "{ \"organization_name\": \"Cedar River\", \"Programs\": [ \"pantry\" ] }");

            Assert.Empty(profile.Programs);
            MappingFinding finding = Assert.Single(profile.LoadFindings);
            Assert.Equal(FindingCodes.TypeMismatch, finding.Code);
            Assert.Equal("Programs[0]", finding.Path);
        }

        /// <summary>A board of directors that is not a list leaves the list empty and reports a type mismatch.</summary>
        [Fact]
        public void Load_BoardNotArray_ReportsTypeMismatch()
        {
            OrgProfile profile = OrgProfileJson.Load(
                "{ \"organization_name\": \"Cedar River\", \"board_of_directors\": \"Dana Whitfield\" }");

            Assert.Empty(profile.BoardOfDirectors);
            MappingFinding finding = Assert.Single(profile.LoadFindings);
            Assert.Equal(FindingCodes.TypeMismatch, finding.Code);
            Assert.Equal("board_of_directors", finding.Path);
        }

        /// <summary>A board member that is not text is skipped with a type mismatch.</summary>
        [Fact]
        public void Load_BoardItemNotString_ReportsTypeMismatch()
        {
            OrgProfile profile = OrgProfileJson.Load(
                "{ \"organization_name\": \"Cedar River\", \"board_of_directors\": [ 7 ] }");

            Assert.Empty(profile.BoardOfDirectors);
            MappingFinding finding = Assert.Single(profile.LoadFindings);
            Assert.Equal(FindingCodes.TypeMismatch, finding.Code);
            Assert.Equal("board_of_directors", finding.Path);
        }

        /// <summary>A name inside a program that the kit does not know is kept in the extra bag and reported as info.</summary>
        [Fact]
        public void Load_UnknownProgramName_InExtraWithInfoFinding()
        {
            OrgProfile profile = OrgProfileJson.Load(
                "{ \"organization_name\": \"Cedar River\", \"Programs\": [ { \"name\": \"Pantry\","
                + " \"target_populaton\": \"Families\" } ] }");

            MappingFinding finding = Assert.Single(profile.LoadFindings);
            Assert.Equal(FindingCodes.ProfileUnknownField, finding.Code);
            Assert.Equal(FindingSeverity.Info, finding.severity);
            Assert.Equal("Programs[0].target_populaton", finding.Path);
            Assert.Equal(
                "Families",
                profile.Extra.GetProperty("Programs[0].target_populaton").GetString());
            Assert.Equal("Pantry", Assert.Single(profile.Programs).Name);
        }

        /// <summary>Blank profile JSON is an argument error, because there is nothing to read.</summary>
        [Fact]
        public void Load_BlankJson_Throws()
        {
            Assert.Throws<ArgumentException>(() => OrgProfileJson.Load("  \n "));
        }

        /// <summary>The bare <c>profile</c> path is a parent of the sensitive data, so it is left out with a finding.</summary>
        [Fact]
        public void Map_BareProfilePath_ExcludedWithFinding()
        {
            OrgProfile profile = OrgProfileJson.Load(Fixture("profiles/example-org.json"));

            MappedReport report = Mapper().Map(OneField("all", "profile"), EmptyData(), profile);

            Assert.Null(Field(report, "all").Text);
            MappingFinding finding = Assert.Single(report.Findings);
            Assert.Equal(FindingCodes.SensitiveExcluded, finding.Code);
            Assert.Equal("profile", finding.Path);
        }

        /// <summary>
        /// An index directly on the demographic value is a parent path too, so an array-shaped demographics object
        /// cannot leak whole into a report.
        /// </summary>
        [Fact]
        public void Map_DemographicsIndex_ExcludedWithFinding()
        {
            OrgProfile profile = OrgProfileJson.Load(
                "{ \"organization_name\": \"Cedar River\","
                + " \"demographics\": [ { \"board_women_percent\": 52.5 } ] }");

            MappedReport report = Mapper().Map(
                OneField("share", "profile.demographics[0]"),
                EmptyData(),
                profile);

            Assert.Null(Field(report, "share").Text);
            MappingFinding finding = Assert.Single(report.Findings);
            Assert.Equal(FindingCodes.SensitiveExcluded, finding.Code);
        }

        /// <summary>A sensitive top-level name named explicitly by a field is included, because the field asked for it.</summary>
        [Fact]
        public void Map_RaceByName_Included()
        {
            OrgProfile profile = OrgProfileJson.Load(
                "{ \"organization_name\": \"Cedar River\", \"race\": \"Multiracial\" }");

            MappedReport report = Mapper().Map(OneField("race", "profile.race"), EmptyData(), profile);

            Assert.Equal("Multiracial", Field(report, "race").Text);
            Assert.Empty(report.Findings);
        }

        private static ReportMapper Mapper()
        {
            return new ReportMapper(new InMemoryAnswerBankStore(), new FixedGrantClock(Written), 365);
        }

        private static ProgramData EmptyData()
        {
            return ProgramData.FromJson("{ }");
        }

        private static ReportTemplate OneField(string id, string sourcePath)
        {
            return TemplateLoader.FromYaml(
                "schemaVersion: 1\n"
                + "id: profile-test\n"
                + "name: Profile test\n"
                + "sections:\n"
                + "  - id: profile\n"
                + "    title: Profile\n"
                + "    fields:\n"
                + "      - id: " + id + "\n"
                + "        label: Profile value\n"
                + "        type: text\n"
                + "        required: false\n"
                + "        source: \"" + sourcePath + "\"\n");
        }

        private static MappedField Field(MappedReport report, string id)
        {
            for (int i = 0; i < report.Fields.Count; i++)
            {
                if (string.Equals(report.Fields[i].FieldId, id, StringComparison.Ordinal))
                {
                    return report.Fields[i];
                }
            }

            throw new InvalidOperationException("The report has no field '" + id + "'.");
        }

        private static string Fixture(string relativePath)
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", relativePath);
            return File.ReadAllText(path);
        }
    }
}
