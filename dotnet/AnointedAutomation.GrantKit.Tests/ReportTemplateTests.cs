// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.GrantKit.Templates;
using Xunit;

namespace AnointedAutomation.GrantKit.Tests
{
    /// <summary>Covers #875: a template, its sections and its fields refuse every broken shape when they are made, so
    /// a map never meets an unknown transform or a path that cannot be parsed.</summary>
    public class ReportTemplateTests
    {
        /// <summary>Proves a source field keeps its section, id, label, path and limit.</summary>
        [Fact]
        public void ReportField_SourceField_KeepsValues()
        {
            Limit limit = new Limit(20, LimitUnit.Words);

            ReportField field = new ReportField(
                "main",
                "participants",
                "Participants served",
                "programs[0].participants",
                null,
                "sum",
                true,
                limit);

            Assert.Equal("main", field.SectionId);
            Assert.Equal("participants", field.Id);
            Assert.Equal("Participants served", field.Label);
            Assert.Equal("programs[0].participants", field.SourcePath);
            Assert.Null(field.BankTag);
            Assert.Equal("sum", field.Transform);
            Assert.True(field.required);
            Assert.Equal(20, field.Limit!.count);
            Assert.Equal(LimitUnit.Words, field.Limit.unit);
        }

        /// <summary>Proves a tag is stored trimmed and lower-case, so a tag search matches however the template spells it.</summary>
        [Fact]
        public void ReportField_Tag_Normalized()
        {
            ReportField field = new ReportField("main", "mission", "Mission", null, " Mission ", null, true, null);

            Assert.Equal("mission", field.BankTag);
        }

        /// <summary>Proves an unknown transform is refused when the field is made, so it fails at load.</summary>
        [Fact]
        public void ReportField_UnknownTransform_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => new ReportField("main", "total", "Total", "programs", null, "total", false, null));

            Assert.Contains("total", error.Message);
            Assert.Contains("sum", error.Message);
        }

        /// <summary>Proves a transform argument that no transform can read is refused at load.</summary>
        [Fact]
        public void ReportField_UnreadableArgument_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new ReportField("main", "start", "Start", "startDate", null, "round:x", false, null));
        }

        /// <summary>Proves a field with both a source and a tag is refused, so a field has one source.</summary>
        [Fact]
        public void ReportField_BothSources_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new ReportField("main", "mission", "Mission", "organization.name", "mission", null, false, null));
        }

        /// <summary>Proves a field with no source is refused, because nothing could fill it.</summary>
        [Fact]
        public void ReportField_NoSource_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new ReportField("main", "mission", "Mission", null, null, null, false, null));
        }

        /// <summary>Proves a transform on a bank tag is refused, because a transform reads program data.</summary>
        [Fact]
        public void ReportField_TransformOnTag_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new ReportField("main", "mission", "Mission", null, "mission", "sum", false, null));
        }

        /// <summary>Proves a path that does not follow the grammar is refused at load.</summary>
        [Fact]
        public void ReportField_BrokenPath_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new ReportField("main", "total", "Total", "programs[0", null, null, false, null));
        }

        /// <summary>Proves a blank id is refused.</summary>
        [Fact]
        public void ReportField_BlankId_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new ReportField("main", " ", "Total", "programs", null, null, false, null));
        }

        /// <summary>Proves a limit below one is refused, because a limit always allows something.</summary>
        [Fact]
        public void Limit_NonPositive_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Limit(0, LimitUnit.Words));
        }

        /// <summary>Proves a limit without a unit is refused.</summary>
        [Fact]
        public void Limit_NoneUnit_Throws()
        {
            Assert.Throws<ArgumentException>(() => new Limit(10, LimitUnit.None));
        }

        /// <summary>Proves a section refuses a field that belongs to another section.</summary>
        [Fact]
        public void ReportSection_FieldFromOtherSection_Throws()
        {
            ReportField field = new ReportField("other", "total", "Total", "programs", null, null, false, null);

            Assert.Throws<ArgumentException>(
                () => new ReportSection("main", "Main", new List<ReportField> { field }));
        }

        /// <summary>Proves a template keeps its sections and fields in form order.</summary>
        [Fact]
        public void ReportTemplate_KeepsTemplateOrder()
        {
            List<ReportSection> sections = new List<ReportSection>
            {
                new ReportSection("first-section", "First", Fields("first-section", "first")),
                new ReportSection("second-section", "Second", Fields("second-section", "second"))
            };
            ReportTemplate template = new ReportTemplate("example", "Example Trust", sections);

            Assert.Equal("example", template.Id);
            Assert.Equal("Example Trust", template.Name);
            Assert.Equal("first-section", template.Sections[0].Id);
            Assert.Equal("first", template.Fields[0].Id);
            Assert.Equal("second", template.Fields[1].Id);
        }

        /// <summary>Proves two fields with one id are refused, even in different sections.</summary>
        [Fact]
        public void ReportTemplate_DuplicateFieldId_Throws()
        {
            List<ReportSection> sections = new List<ReportSection>
            {
                new ReportSection("one", "One", Fields("one", "total")),
                new ReportSection("two", "Two", Fields("two", "total"))
            };

            ArgumentException error = Assert.Throws<ArgumentException>(
                () => new ReportTemplate("example", "Example Trust", sections));

            Assert.Contains("total", error.Message);
        }

        /// <summary>Proves two sections with one id are refused.</summary>
        [Fact]
        public void ReportTemplate_DuplicateSectionId_Throws()
        {
            List<ReportSection> sections = new List<ReportSection>
            {
                new ReportSection("main", "One", Fields("main", "one")),
                new ReportSection("main", "Two", Fields("main", "two"))
            };

            Assert.Throws<ArgumentException>(
                () => new ReportTemplate("example", "Example Trust", sections));
        }

        /// <summary>Proves a template with no sections is refused.</summary>
        [Fact]
        public void ReportTemplate_NoSections_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new ReportTemplate("example", "Example Trust", new List<ReportSection>()));
        }

        /// <summary>Proves a blank template id is refused.</summary>
        [Fact]
        public void ReportTemplate_BlankId_Throws()
        {
            List<ReportSection> sections = new List<ReportSection>
            {
                new ReportSection("main", "Main", Fields("main", "total"))
            };

            Assert.Throws<ArgumentException>(
                () => new ReportTemplate(" ", "Example Trust", sections));
        }

        private static List<ReportField> Fields(string sectionId, string id)
        {
            List<ReportField> fields = new List<ReportField>();
            fields.Add(new ReportField(sectionId, id, "Label", "organization.name", null, null, false, null));
            return fields;
        }
    }
}
