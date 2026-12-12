// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.GrantKit.Templates;
using Xunit;

namespace AnointedAutomation.GrantKit.Tests
{
    /// <summary>Covers #875: a template and its fields refuse every broken shape when they are made, so a map never
    /// meets an unknown transform or a path that cannot be parsed.</summary>
    public class ReportTemplateTests
    {
        /// <summary>Proves a path field keeps its id, label, path and limit.</summary>
        [Fact]
        public void ReportField_PathField_KeepsValues()
        {
            ReportField field = new ReportField("participants", "Participants served", "programs[0].participants", null, "sum", null, true, 20, LimitUnit.Words);

            Assert.Equal("participants", field.Id);
            Assert.Equal("Participants served", field.Label);
            Assert.Equal("programs[0].participants", field.Path);
            Assert.Null(field.BankTag);
            Assert.Equal("sum", field.Transform);
            Assert.True(field.required);
            Assert.Equal(20, field.limit);
            Assert.Equal(LimitUnit.Words, field.limitUnit);
        }

        /// <summary>Proves a tag is stored trimmed and lower-case, so a tag search matches however the template spells it.</summary>
        [Fact]
        public void ReportField_Tag_Normalized()
        {
            ReportField field = new ReportField("mission", "Mission", null, " Mission ", null, null, true, 0, LimitUnit.None);

            Assert.Equal("mission", field.BankTag);
        }

        /// <summary>Proves an unknown transform is refused when the field is made, so it fails at load.</summary>
        [Fact]
        public void ReportField_UnknownTransform_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => new ReportField("total", "Total", "programs", null, "total", null, false, 0, LimitUnit.None));

            Assert.Contains("total", error.Message);
            Assert.Contains("sum", error.Message);
        }

        /// <summary>Proves a transform argument that the transform cannot read is refused at load.</summary>
        [Fact]
        public void ReportField_UnreadableArgument_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new ReportField("start", "Start", "startDate", null, "date-format", "hh:mm", false, 0, LimitUnit.None));
        }

        /// <summary>Proves a transform argument with no transform is refused.</summary>
        [Fact]
        public void ReportField_ArgumentWithoutTransform_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new ReportField("total", "Total", "programs", null, null, "2", false, 0, LimitUnit.None));
        }

        /// <summary>Proves a field with both a path and a tag is refused, so a field has one source.</summary>
        [Fact]
        public void ReportField_BothSources_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new ReportField("mission", "Mission", "organization.name", "mission", null, null, false, 0, LimitUnit.None));
        }

        /// <summary>Proves a field with no source is refused, because nothing could fill it.</summary>
        [Fact]
        public void ReportField_NoSource_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new ReportField("mission", "Mission", null, null, null, null, false, 0, LimitUnit.None));
        }

        /// <summary>Proves a transform on a bank tag is refused, because a transform reads program data.</summary>
        [Fact]
        public void ReportField_TransformOnTag_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new ReportField("mission", "Mission", null, "mission", "sum", null, false, 0, LimitUnit.None));
        }

        /// <summary>Proves a limit with no unit is refused, so a limit always says what it counts.</summary>
        [Fact]
        public void ReportField_LimitWithoutUnit_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new ReportField("mission", "Mission", null, "mission", null, null, false, 10, LimitUnit.None));
        }

        /// <summary>Proves a unit with no limit is refused, so a template does not hint at a trim it never does.</summary>
        [Fact]
        public void ReportField_UnitWithoutLimit_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new ReportField("mission", "Mission", null, "mission", null, null, false, 0, LimitUnit.Words));
        }

        /// <summary>Proves a negative limit is refused.</summary>
        [Fact]
        public void ReportField_NegativeLimit_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new ReportField("mission", "Mission", null, "mission", null, null, false, -1, LimitUnit.Words));
        }

        /// <summary>Proves a path that does not follow the grammar is refused at load.</summary>
        [Fact]
        public void ReportField_BrokenPath_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new ReportField("total", "Total", "programs[0", null, null, null, false, 0, LimitUnit.None));
        }

        /// <summary>Proves a blank id is refused.</summary>
        [Fact]
        public void ReportField_BlankId_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new ReportField(" ", "Total", "programs", null, null, null, false, 0, LimitUnit.None));
        }

        /// <summary>Proves a template keeps its fields in form order.</summary>
        [Fact]
        public void ReportTemplate_KeepsFormOrder()
        {
            List<ReportField> fields = new List<ReportField>
            {
                new ReportField("first", "First", "org.name", null, null, null, false, 0, LimitUnit.None),
                new ReportField("second", "Second", "org.city", null, null, null, false, 0, LimitUnit.None)
            };
            ReportTemplate template = new ReportTemplate("example", "Example Trust", fields);

            Assert.Equal("example", template.Id);
            Assert.Equal("Example Trust", template.Name);
            Assert.Equal("first", template.Fields[0].Id);
            Assert.Equal("second", template.Fields[1].Id);
        }

        /// <summary>Proves two fields with one id are refused, so a mapped report has one place per field.</summary>
        [Fact]
        public void ReportTemplate_DuplicateFieldId_Throws()
        {
            List<ReportField> fields = new List<ReportField>
            {
                new ReportField("total", "Total", "org.one", null, null, null, false, 0, LimitUnit.None),
                new ReportField("total", "Total again", "org.two", null, null, null, false, 0, LimitUnit.None)
            };

            ArgumentException error = Assert.Throws<ArgumentException>(
                () => new ReportTemplate("example", "Example Trust", fields));

            Assert.Contains("total", error.Message);
        }

        /// <summary>Proves a template with no fields is refused.</summary>
        [Fact]
        public void ReportTemplate_NoFields_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new ReportTemplate("example", "Example Trust", new List<ReportField>()));
        }

        /// <summary>Proves a blank template id is refused.</summary>
        [Fact]
        public void ReportTemplate_BlankId_Throws()
        {
            List<ReportField> fields = new List<ReportField>
            {
                new ReportField("total", "Total", "org.one", null, null, null, false, 0, LimitUnit.None)
            };

            Assert.Throws<ArgumentException>(() => new ReportTemplate(" ", "Example Trust", fields));
        }
    }
}
