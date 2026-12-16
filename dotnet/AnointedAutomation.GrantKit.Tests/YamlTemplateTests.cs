// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.GrantKit.Bank;
using AnointedAutomation.GrantKit.Templates;
using Xunit;

namespace AnointedAutomation.GrantKit.Tests
{
    /// <summary>Covers the YAML subset the end-to-end matrix loads: a whole template reads, and text outside the
    /// subset fails with its position.</summary>
    public class YamlTemplateTests
    {
        /// <summary>Proves the third fixture template loads with both sections and the bank tags and limits the
        /// matrix relies on.</summary>
        [Fact]
        public void FromYaml_FaithTemplate_LoadsSectionsAndFields()
        {
            ReportTemplate template = TemplateLoader.FromYaml(Fixtures.Template("faith-community-grant.yaml"));

            Assert.Equal("faith-community-grant", template.Id);
            Assert.Equal(2, template.Sections.Count);
            Assert.Equal(8, template.Sections[0].Fields.Count);
            Assert.Equal(5, template.Sections[1].Fields.Count);
            Assert.Equal("mission", template.Sections[1].Fields[0].BankTag);
            Assert.Equal(120, template.Sections[1].Fields[0].Limit!.max);
        }

        /// <summary>Proves an anchor is refused as outside the YAML subset, with the line it appears on.</summary>
        [Fact]
        public void FromYaml_Anchor_ThrowsWithPosition()
        {
            string yaml = "id: example\nvalue: &anchor text\n";

            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(
                () => TemplateLoader.FromYaml(yaml));

            Assert.Contains("anchor", error.Message, StringComparison.Ordinal);
            Assert.Equal(2, error.line);
        }

        /// <summary>Proves blank YAML is refused before the reader runs.</summary>
        [Fact]
        public void FromYaml_Blank_Throws()
        {
            Assert.Throws<ArgumentException>(() => TemplateLoader.FromYaml("  "));
        }
    }
}
