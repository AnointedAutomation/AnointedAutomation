// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.GrantKit.Templates;
using Xunit;

namespace AnointedAutomation.GrantKit.Tests
{
    /// <summary>Covers the template model itself: the rules a report template, its sections, its fields and a limit
    /// enforce when they are built.</summary>
    public class ReportTemplateTests
    {
        /// <summary>A source field keeps its type, source, transform, required flag and limit.</summary>
        [Fact]
        public void TemplateField_SourceField_KeepsValues()
        {
            Limit limit = new Limit(50, LimitUnit.Words);

            TemplateField field = new TemplateField(
                "mission",
                "Mission statement",
                FieldType.Text,
                true,
                "organization.mission",
                null,
                "sum",
                limit);

            Assert.Equal("mission", field.Id);
            Assert.Equal("Mission statement", field.Label);
            Assert.Equal(FieldType.Text, field.type);
            Assert.True(field.required);
            Assert.Equal("organization.mission", field.SourcePath);
            Assert.Null(field.BankTag);
            Assert.Equal("sum", field.Transform);
            Assert.Same(limit, field.Limit);
        }

        /// <summary>A bank field keeps its tag and has no source path.</summary>
        [Fact]
        public void TemplateField_BankTagField_KeepsTag()
        {
            TemplateField field = new TemplateField(
                "mission",
                "Mission statement",
                FieldType.Text,
                true,
                null,
                "mission",
                null,
                null);

            Assert.Null(field.SourcePath);
            Assert.Equal("mission", field.BankTag);
        }

        /// <summary>A field must take its text from exactly one place.</summary>
        [Fact]
        public void TemplateField_BothSources_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new TemplateField("mission", "Mission", FieldType.Text, true, "organization.mission", "mission", null, null));
        }

        /// <summary>A field with neither a source nor a tag is refused.</summary>
        [Fact]
        public void TemplateField_NoSource_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new TemplateField("mission", "Mission", FieldType.Text, true, null, null, null, null));
        }

        /// <summary>A transform needs a source path, because a bank answer is never transformed.</summary>
        [Fact]
        public void TemplateField_TransformOnBankTag_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new TemplateField("mission", "Mission", FieldType.Text, true, null, "mission", "sum", null));
        }

        /// <summary>A field id must match the template id rule.</summary>
        [Fact]
        public void TemplateField_BlankId_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new TemplateField(" ", "Mission", FieldType.Text, true, "organization.mission", null, null, null));
        }

        /// <summary>A field needs a type other than None.</summary>
        [Fact]
        public void TemplateField_NoneType_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new TemplateField("mission", "Mission", FieldType.None, true, "organization.mission", null, null, null));
        }

        /// <summary>A limit must allow at least one word or character.</summary>
        [Fact]
        public void Limit_NonPositive_Throws()
        {
            Assert.Throws<ArgumentException>(() => new Limit(0, LimitUnit.Words));
            Assert.Throws<ArgumentException>(() => new Limit(-1, LimitUnit.Characters));
        }

        /// <summary>A limit needs a unit of Words or Characters.</summary>
        [Fact]
        public void Limit_NoneUnit_Throws()
        {
            Assert.Throws<ArgumentException>(() => new Limit(10, LimitUnit.None));
        }

        /// <summary>A section keeps its fields in order.</summary>
        [Fact]
        public void TemplateSection_KeepsFieldOrder()
        {
            List<TemplateField> fields = new List<TemplateField>();
            fields.Add(Field("first"));
            fields.Add(Field("second"));

            TemplateSection section = new TemplateSection("main", "Main", fields);

            Assert.Equal("first", section.Fields[0].Id);
            Assert.Equal("second", section.Fields[1].Id);
        }

        /// <summary>A section needs at least one field.</summary>
        [Fact]
        public void TemplateSection_NoFields_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new TemplateSection("main", "Main", new List<TemplateField>()));
        }

        /// <summary>A template keeps its sections in funder order.</summary>
        [Fact]
        public void ReportTemplate_KeepsTemplateOrder()
        {
            List<TemplateSection> sections = new List<TemplateSection>();
            sections.Add(new TemplateSection("one", "One", Fields("first")));
            sections.Add(new TemplateSection("two", "Two", Fields("second")));

            ReportTemplate template = new ReportTemplate("example", "Example Trust", 1, sections);

            Assert.Equal("one", template.Sections[0].Id);
            Assert.Equal("two", template.Sections[1].Id);
            Assert.Equal(1, template.schemaVersion);
        }

        /// <summary>A field id may appear only once across the whole template.</summary>
        [Fact]
        public void ReportTemplate_DuplicateFieldId_Throws()
        {
            List<TemplateSection> sections = new List<TemplateSection>();
            sections.Add(new TemplateSection("one", "One", Fields("same")));
            sections.Add(new TemplateSection("two", "Two", Fields("same")));

            Assert.Throws<ArgumentException>(
                () => new ReportTemplate("example", "Example Trust", 1, sections));
        }

        /// <summary>A template needs at least one section.</summary>
        [Fact]
        public void ReportTemplate_NoSections_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new ReportTemplate("example", "Example Trust", 1, new List<TemplateSection>()));
        }

        /// <summary>Only schema version 1 is supported.</summary>
        [Fact]
        public void ReportTemplate_OtherSchemaVersion_Throws()
        {
            List<TemplateSection> sections = new List<TemplateSection>();
            sections.Add(new TemplateSection("main", "Main", Fields("total")));

            Assert.Throws<ArgumentException>(
                () => new ReportTemplate("example", "Example Trust", 2, sections));
        }

        /// <summary>A template id must match the id rule.</summary>
        [Fact]
        public void ReportTemplate_BlankId_Throws()
        {
            List<TemplateSection> sections = new List<TemplateSection>();
            sections.Add(new TemplateSection("main", "Main", Fields("total")));

            Assert.Throws<ArgumentException>(
                () => new ReportTemplate(" ", "Example Trust", 1, sections));
        }

        private static List<TemplateField> Fields(string id)
        {
            List<TemplateField> fields = new List<TemplateField>();
            fields.Add(Field(id));
            return fields;
        }

        private static TemplateField Field(string id)
        {
            return new TemplateField(
                id,
                "Label",
                FieldType.Text,
                false,
                "organization.name",
                null,
                null,
                null);
        }
    }
}
