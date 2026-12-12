// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using AnointedAutomation.GrantKit.Bank;
using AnointedAutomation.GrantKit.Templates;
using Xunit;

namespace AnointedAutomation.GrantKit.Tests
{
    /// <summary>Covers #918 and #875: template loading validates every source path and transform with a format error
    /// that names the field and the file position.</summary>
    public class TemplateLoaderTests
    {
        /// <summary>Proves the fixture loads to two sections and five fields with parsed paths and transforms.</summary>
        [Fact]
        public void FromJson_LoadsFixture()
        {
            ReportTemplate template = TemplateLoader.FromJson(Fixtures.Template());

            Assert.Equal("mapper-template", template.Id);
            Assert.Equal(2, template.Sections.Count);
            Assert.Equal(5, template.Fields.Count);
            Assert.Equal("total-participants", template.Fields[0].Id);
            Assert.Equal("narrative", template.Fields[3].SectionId);
            Assert.Equal(50, template.Fields[3].Limit!.count);
            Assert.Equal(LimitUnit.Words, template.Fields[3].Limit!.unit);
        }

        /// <summary>Proves a bad source path is a format error with the field and the file position.</summary>
        [Fact]
        public void FromJson_BadSourcePath_ThrowsWithPosition()
        {
            string json = Template(
                "{\n  \"id\": \"broken\",\n  \"label\": \"Broken\",\n  \"source\": \"programs[0\"\n}");

            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(
                () => TemplateLoader.FromJson(json));

            Assert.Equal("broken", error.Path);
            Assert.True(error.Line > 0);
            Assert.True(error.Column > 0);
            Assert.Contains("programs[0", error.Message);
        }

        /// <summary>Proves an unknown property is refused, so a typo does not silently drop a rule.</summary>
        [Fact]
        public void FromJson_UnknownProperty_Throws()
        {
            string json = Template(
                "{\n  \"id\": \"broken\",\n  \"label\": \"Broken\",\n  \"source\": \"organization.name\",\n  \"colour\": \"blue\"\n}");

            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(
                () => TemplateLoader.FromJson(json));

            Assert.Contains("colour", error.Message);
        }

        /// <summary>Proves an unknown transform is refused at load, not in the middle of a map.</summary>
        [Fact]
        public void FromJson_UnknownTransform_Throws()
        {
            string json = Template(
                "{\n  \"id\": \"broken\",\n  \"label\": \"Broken\",\n  \"source\": \"organization.name\",\n  \"transform\": \"total\"\n}");

            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(
                () => TemplateLoader.FromJson(json));

            Assert.Contains("total", error.Message);
        }

        /// <summary>Proves an empty section list is refused, because a template needs a place for text.</summary>
        [Fact]
        public void FromJson_NoSections_Throws()
        {
            Assert.Throws<GrantKitFormatException>(
                () => TemplateLoader.FromJson("{\"id\": \"empty\", \"name\": \"Empty\", \"sections\": []}"));
        }

        /// <summary>Proves a limit that is not words or characters is refused.</summary>
        [Fact]
        public void FromJson_BadLimitUnit_Throws()
        {
            string json = Template(
                "{\n  \"id\": \"broken\",\n  \"label\": \"Broken\",\n  \"source\": \"organization.name\",\n  \"limit\": { \"lines\": 3 }\n}");

            Assert.Throws<GrantKitFormatException>(() => TemplateLoader.FromJson(json));
        }

        /// <summary>Proves a null text is refused, because a template comes from a file.</summary>
        [Fact]
        public void FromJson_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => TemplateLoader.FromJson(null!));
        }

        private static string Template(string fieldJson)
        {
            return "{\n  \"id\": \"broken\",\n  \"name\": \"Broken\",\n  \"sections\": [\n    {\n      \"id\": \"main\",\n      \"title\": \"Main\",\n      \"fields\": [\n"
                + fieldJson
                + "\n      ]\n    }\n  ]\n}";
        }
    }
}
