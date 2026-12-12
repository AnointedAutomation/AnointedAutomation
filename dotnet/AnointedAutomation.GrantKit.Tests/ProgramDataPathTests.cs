// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text.Json;
using AnointedAutomation.GrantKit.ProgramData;
using Xunit;

namespace AnointedAutomation.GrantKit.Tests
{
    /// <summary>Covers #918: the documented path grammar and the three ways a path resolves.</summary>
    public class ProgramDataPathTests
    {
        private const string Document = """
            {
              "organization": { "name": "Example Community Trust" },
              "programs": [
                { "name": "Youth", "participants": 120 },
                { "name": "Seniors", "participants": 80 }
              ]
            }
            """;

        /// <summary>Proves a dotted name path reaches a nested property.</summary>
        [Fact]
        public void Resolve_NestedName_Found()
        {
            using JsonDocument document = JsonDocument.Parse(Document);

            JsonElement value;
            PathStatus status = ProgramDataPath.Parse("organization.name").Resolve(document.RootElement, out value);

            Assert.Equal(PathStatus.Found, status);
            Assert.Equal("Example Community Trust", value.GetString());
        }

        /// <summary>Proves a filter picks the first item whose property equals the value, with the ordinal rule.</summary>
        [Fact]
        public void Resolve_Filter_PicksMatchingItem()
        {
            using JsonDocument document = JsonDocument.Parse(Document);

            JsonElement value;
            PathStatus status = ProgramDataPath.Parse("programs[name=Seniors].participants")
                .Resolve(document.RootElement, out value);

            Assert.Equal(PathStatus.Found, status);
            Assert.Equal(80, value.GetInt32());
        }

        /// <summary>Proves an index picks an item by position.</summary>
        [Fact]
        public void Resolve_Index_PicksByPosition()
        {
            using JsonDocument document = JsonDocument.Parse(Document);

            JsonElement value;
            PathStatus status = ProgramDataPath.Parse("programs[0].name").Resolve(document.RootElement, out value);

            Assert.Equal(PathStatus.Found, status);
            Assert.Equal("Youth", value.GetString());
        }

        /// <summary>Proves a filter compares case exactly, so a lower-case value does not match.</summary>
        [Fact]
        public void Resolve_FilterIsOrdinal_Missing()
        {
            using JsonDocument document = JsonDocument.Parse(Document);

            JsonElement value;
            PathStatus status = ProgramDataPath.Parse("programs[name=youth].participants")
                .Resolve(document.RootElement, out value);

            Assert.Equal(PathStatus.Missing, status);
        }

        /// <summary>Proves an absent property is reported as missing, not as an error.</summary>
        [Fact]
        public void Resolve_MissingProperty_Missing()
        {
            using JsonDocument document = JsonDocument.Parse(Document);

            JsonElement value;
            PathStatus status = ProgramDataPath.Parse("organization.address").Resolve(document.RootElement, out value);

            Assert.Equal(PathStatus.Missing, status);
        }

        /// <summary>Proves a filter with no matching item is missing.</summary>
        [Fact]
        public void Resolve_NoFilterMatch_Missing()
        {
            using JsonDocument document = JsonDocument.Parse(Document);

            JsonElement value;
            PathStatus status = ProgramDataPath.Parse("programs[name=Teens].participants")
                .Resolve(document.RootElement, out value);

            Assert.Equal(PathStatus.Missing, status);
        }

        /// <summary>Proves an index past the end is missing.</summary>
        [Fact]
        public void Resolve_IndexOutOfRange_Missing()
        {
            using JsonDocument document = JsonDocument.Parse(Document);

            JsonElement value;
            PathStatus status = ProgramDataPath.Parse("programs[7].name").Resolve(document.RootElement, out value);

            Assert.Equal(PathStatus.Missing, status);
        }

        /// <summary>Proves a path that asks a string for a property is a type mismatch, so the map can say what is wrong.</summary>
        [Fact]
        public void Resolve_PropertyOnString_TypeMismatch()
        {
            using JsonDocument document = JsonDocument.Parse(Document);

            JsonElement value;
            PathStatus status = ProgramDataPath.Parse("organization.name.length")
                .Resolve(document.RootElement, out value);

            Assert.Equal(PathStatus.TypeMismatch, status);
        }

        /// <summary>Proves an index on an object is a type mismatch.</summary>
        [Fact]
        public void Resolve_IndexOnObject_TypeMismatch()
        {
            using JsonDocument document = JsonDocument.Parse(Document);

            JsonElement value;
            PathStatus status = ProgramDataPath.Parse("organization[0]").Resolve(document.RootElement, out value);

            Assert.Equal(PathStatus.TypeMismatch, status);
        }

        /// <summary>Proves a filter on an object is a type mismatch.</summary>
        [Fact]
        public void Resolve_FilterOnObject_TypeMismatch()
        {
            using JsonDocument document = JsonDocument.Parse(Document);

            JsonElement value;
            PathStatus status = ProgramDataPath.Parse("organization[name=Youth]")
                .Resolve(document.RootElement, out value);

            Assert.Equal(PathStatus.TypeMismatch, status);
        }

        /// <summary>Proves a document that is not an object is a type mismatch at its root.</summary>
        [Fact]
        public void Resolve_ArrayDocument_TypeMismatch()
        {
            using JsonDocument document = JsonDocument.Parse("[1, 2]");

            JsonElement value;
            PathStatus status = ProgramDataPath.Parse("org.name").Resolve(document.RootElement, out value);

            Assert.Equal(PathStatus.TypeMismatch, status);
        }

        /// <summary>Proves the parsed path keeps the text the caller wrote, so a finding can name it.</summary>
        [Fact]
        public void Parse_KeepsOriginalText()
        {
            ProgramDataPath path = ProgramDataPath.Parse("programs[name=Youth].participants");

            Assert.Equal("programs[name=Youth].participants", path.Text);
        }

        /// <summary>Proves an unclosed selector is refused with the path in the message.</summary>
        [Fact]
        public void Parse_UnclosedSelector_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(() => ProgramDataPath.Parse("programs[0"));

            Assert.Contains("programs[0", error.Message);
        }

        /// <summary>Proves an empty selector is refused.</summary>
        [Fact]
        public void Parse_EmptySelector_Throws()
        {
            Assert.Throws<ArgumentException>(() => ProgramDataPath.Parse("programs[]"));
        }

        /// <summary>Proves a path that ends with a dot is refused.</summary>
        [Fact]
        public void Parse_TrailingDot_Throws()
        {
            Assert.Throws<ArgumentException>(() => ProgramDataPath.Parse("programs."));
        }

        /// <summary>Proves a blank path is refused.</summary>
        [Fact]
        public void Parse_Blank_Throws()
        {
            Assert.Throws<ArgumentException>(() => ProgramDataPath.Parse("  "));
        }

        /// <summary>Proves a null path is refused.</summary>
        [Fact]
        public void Parse_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ProgramDataPath.Parse(null!));
        }

        /// <summary>Proves a dot inside a filter value is refused, so the grammar stays unambiguous.</summary>
        [Fact]
        public void Parse_DotInsideFilter_Throws()
        {
            Assert.Throws<ArgumentException>(() => ProgramDataPath.Parse("programs[name=Yo.uth].participants"));
        }

        /// <summary>Proves a filter without a value is refused.</summary>
        [Fact]
        public void Parse_FilterWithoutValue_Throws()
        {
            Assert.Throws<ArgumentException>(() => ProgramDataPath.Parse("programs[name=]"));
        }

        /// <summary>Proves a step with no name is refused.</summary>
        [Fact]
        public void Parse_StepWithoutName_Throws()
        {
            Assert.Throws<ArgumentException>(() => ProgramDataPath.Parse(".name"));
        }
    }
}
