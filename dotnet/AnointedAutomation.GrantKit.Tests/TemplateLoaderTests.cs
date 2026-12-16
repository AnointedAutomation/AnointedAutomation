// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using AnointedAutomation.GrantKit.Templates;
using Xunit;

namespace AnointedAutomation.GrantKit.Tests
{
    public sealed class TemplateLoaderTests
    {
        private static readonly string[] MalformedFiles =
        {
            "duplicate-field-id.json",
            "duplicate-key.yaml",
            "unknown-key.yaml",
            "missing-id.yaml",
            "missing-required.yaml",
            "unknown-type.json",
            "unknown-unit.yaml",
            "max-not-integer.yaml",
            "max-below-one.yaml",
            "both-source-and-banktag.yaml",
            "neither-source-nor-banktag.yaml",
            "unknown-transform.yaml",
            "transform-with-banktag.yaml",
            "blank-source.yaml",
            "empty-sections.json",
            "empty-fields.json",
            "schema-version-not-one.yaml",
            "yaml-anchor.yaml",
            "yaml-tag.yaml",
            "yaml-flow-style.yaml",
        };

        /// <summary>Supplies each malformed fixture name to the theory.</summary>
        /// <returns>One row per fixture.</returns>
        public static IEnumerable<object[]> MalformedCases()
        {
            for (int i = 0; i < MalformedFiles.Length; i++)
            {
                yield return new object[] { MalformedFiles[i] };
            }
        }

        /// <summary>The JSON and the YAML form of one template load to the same model, proved by identical JSON.</summary>
        /// <param name="name">The fixture name without an extension.</param>
        [Theory]
        [InlineData("foundation-report")]
        [InlineData("government-progress")]
        public void FromJsonAndFromYaml_SameTemplate_IdenticalToJson(string name)
        {
            ReportTemplate fromJson = TemplateLoader.FromJson(ReadFixture(name + ".json"));
            ReportTemplate fromYaml = TemplateLoader.FromYaml(ReadFixture(name + ".yaml"));

            Assert.Equal(fromJson.ToJson(), fromYaml.ToJson());
        }

        /// <summary>An anchor fails at the line that holds it.</summary>
        [Fact]
        public void FromYaml_Anchor_ThrowsWithLine()
        {
            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(
                () => TemplateLoader.FromYaml(ReadFixture("malformed/yaml-anchor.yaml")));

            Assert.Equal(3, error.line);
            Assert.Contains("anchor", error.Message, StringComparison.Ordinal);
        }

        /// <summary>A tag fails at the line that holds it.</summary>
        [Fact]
        public void FromYaml_Tag_ThrowsWithLine()
        {
            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(
                () => TemplateLoader.FromYaml(ReadFixture("malformed/yaml-tag.yaml")));

            Assert.Equal(3, error.line);
            Assert.Contains("tag", error.Message, StringComparison.Ordinal);
        }

        /// <summary>Flow style fails, because the subset has block style only.</summary>
        [Fact]
        public void FromYaml_FlowStyle_Throws()
        {
            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(
                () => TemplateLoader.FromYaml(ReadFixture("malformed/yaml-flow-style.yaml")));

            Assert.Equal(4, error.line);
            Assert.Contains("Flow style", error.Message, StringComparison.Ordinal);
        }

        /// <summary>A tab in the indentation fails and names the line.</summary>
        [Fact]
        public void FromYaml_TabIndent_Throws()
        {
            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(
                () => TemplateLoader.FromYaml("schemaVersion: 1\n\tid: tab\n"));

            Assert.Equal(2, error.line);
            Assert.Contains("tab", error.Message, StringComparison.Ordinal);
        }

        /// <summary>A literal block keeps its line breaks and a folded block joins its lines with spaces.</summary>
        [Fact]
        public void FromYaml_LiteralAndFoldedBlocks_Parsed()
        {
            string yaml = "literal: |\n  first line\n  second line\nfolded: >\n  first line\n  second line\n";

            TemplateNode root = YamlSubsetReader.Read(yaml);

            Assert.Equal("first line\nsecond line", root.Entries[0].Value.Scalar);
            Assert.Equal("first line second line", root.Entries[1].Value.Scalar);
        }

        /// <summary>Broken JSON text fails as a JSON syntax error, not as a template rule.</summary>
        [Fact]
        public void FromJson_MalformedSyntax_ThrowsJsonException()
        {
            Assert.ThrowsAny<JsonException>(() => TemplateLoader.FromJson("{ \"schemaVersion\": 1, "));
        }

        /// <summary>An unknown transform fails and the message names it.</summary>
        [Fact]
        public void FromJson_UnknownTransform_Throws()
        {
            string json = "{ \"schemaVersion\": 1, \"id\": \"x\", \"name\": \"X\", \"sections\": ["
                + " { \"id\": \"s\", \"title\": \"S\", \"fields\": ["
                + " { \"id\": \"f\", \"label\": \"F\", \"type\": \"text\", \"required\": true,"
                + " \"source\": \"a.b\", \"transform\": \"shout\" } ] } ] }";

            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(
                () => TemplateLoader.FromJson(json));

            Assert.Contains("shout", error.Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves a transform that needs an argument fails at load when the template writes it bare, so
        /// <c>round</c>, <c>currency</c>, <c>percent</c>, <c>join</c> and <c>date-format</c> with no argument
        /// never reach a report; an argument where none belongs (<c>sum:2</c>) fails the same way.
        /// </summary>
        /// <param name="transform">The transform text as written in the template.</param>
        [Theory]
        [InlineData("round")]
        [InlineData("currency")]
        [InlineData("percent")]
        [InlineData("join")]
        [InlineData("date-format")]
        [InlineData("sum:2")]
        public void FromJson_TransformWithMissingOrExtraArgument_Throws(string transform)
        {
            string json = "{ \"schemaVersion\": 1, \"id\": \"x\", \"name\": \"X\", \"sections\": ["
                + " { \"id\": \"s\", \"title\": \"S\", \"fields\": ["
                + " { \"id\": \"f\", \"label\": \"F\", \"type\": \"text\", \"required\": true,"
                + " \"source\": \"a.b\", \"transform\": \"" + transform + "\" } ] } ] }";

            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(
                () => TemplateLoader.FromJson(json));

            Assert.Contains(transform, error.Message, StringComparison.Ordinal);
        }

        /// <summary>Proves a source that is not a program data path fails at load, with the position of the field.</summary>
        [Fact]
        public void FromJson_BadSourcePath_ThrowsWithPosition()
        {
            string json = "{ \"schemaVersion\": 1, \"id\": \"x\", \"name\": \"X\", \"sections\": ["
                + " { \"id\": \"s\", \"title\": \"S\", \"fields\": ["
                + " { \"id\": \"f\", \"label\": \"F\", \"type\": \"text\", \"required\": true,"
                + " \"source\": \"9bad\" } ] } ] }";

            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(
                () => TemplateLoader.FromJson(json));

            Assert.True(error.line > 0);
            Assert.True(error.column > 0);
            Assert.Contains("9bad", error.Message, StringComparison.Ordinal);
        }

        /// <summary>A JSON object that repeats a key fails, and the message names the key.</summary>
        [Fact]
        public void FromJson_DuplicateKey_Throws()
        {
            string json = "{ \"schemaVersion\": 1, \"id\": \"x\", \"name\": \"X\", \"name\": \"Y\", \"sections\": [] }";

            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(
                () => TemplateLoader.FromJson(json));

            Assert.Contains("'name'", error.Message, StringComparison.Ordinal);
        }

        /// <summary>Blank JSON text is an argument error.</summary>
        [Fact]
        public void FromJson_Blank_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => TemplateLoader.FromJson("  "));
        }

        /// <summary>Blank YAML text is an argument error.</summary>
        [Fact]
        public void FromYaml_Blank_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => TemplateLoader.FromYaml(" \n "));
        }

        /// <summary>Every malformed fixture fails as a format error that names a position and a cause.</summary>
        /// <param name="fileName">The fixture file name.</param>
        [Theory]
        [MemberData(nameof(MalformedCases))]
        public void Malformed_EachFixture_ThrowsWithPosition(string fileName)
        {
            string text = ReadFixture("malformed/" + fileName);

            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(() => Load(fileName, text));

            Assert.True(error.line > 0);
            Assert.True(error.column > 0);
            Assert.False(string.IsNullOrWhiteSpace(error.Message));
        }

        /// <summary>The twenty malformed fixtures give twenty different messages, so each cause stands alone.</summary>
        [Fact]
        public void Malformed_EachFixture_DistinctMessage()
        {
            HashSet<string> messages = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < MalformedFiles.Length; i++)
            {
                string fileName = MalformedFiles[i];
                string text = ReadFixture("malformed/" + fileName);
                GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(() => Load(fileName, text));
                messages.Add(error.Message);
            }

            Assert.Equal(20, MalformedFiles.Length);
            Assert.Equal(20, messages.Count);
        }

        /// <summary>An alias fails, because the subset has no anchor it could point to.</summary>
        [Fact]
        public void FromYaml_Alias_Throws()
        {
            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(
                () => TemplateLoader.FromYaml("schemaVersion: 1\nid: *shared\n"));

            Assert.Equal(2, error.line);
            Assert.Contains("alias", error.Message, StringComparison.Ordinal);
        }

        /// <summary>A merge key fails, because the subset has no alias whose entries it could merge.</summary>
        [Fact]
        public void FromYaml_MergeKey_Throws()
        {
            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(
                () => TemplateLoader.FromYaml("schemaVersion: 1\n<<: shared\n"));

            Assert.Equal(2, error.line);
            Assert.Contains("merge key", error.Message, StringComparison.Ordinal);
        }

        /// <summary>A complex key fails, because the subset has plain keys only.</summary>
        [Fact]
        public void FromYaml_ComplexKey_Throws()
        {
            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(
                () => TemplateLoader.FromYaml("? name: x\nschemaVersion: 1\n"));

            Assert.Equal(1, error.line);
            Assert.Contains("complex key", error.Message, StringComparison.Ordinal);
        }

        /// <summary>An odd indent fails, because the subset indents by 2 spaces.</summary>
        [Fact]
        public void FromYaml_OddIndent_Throws()
        {
            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(
                () => TemplateLoader.FromYaml("schemaVersion: 1\n id: odd\n"));

            Assert.Equal(2, error.line);
            Assert.Contains("multiple of 2", error.Message, StringComparison.Ordinal);
        }

        /// <summary>A document end marker fails, because one template is one document.</summary>
        [Fact]
        public void FromYaml_EndMarker_Throws()
        {
            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(
                () => TemplateLoader.FromYaml("schemaVersion: 1\n...\n"));

            Assert.Equal(2, error.line);
            Assert.Contains("one document", error.Message, StringComparison.Ordinal);
        }

        /// <summary>A block string modifier fails, because the subset takes '|' or '>' alone.</summary>
        [Fact]
        public void FromYaml_BlockStringModifier_Throws()
        {
            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(
                () => TemplateLoader.FromYaml("name: |-\n  Example\n"));

            Assert.Equal(1, error.line);
            Assert.Contains("no modifier", error.Message, StringComparison.Ordinal);
        }

        /// <summary>Single-quoted and double-quoted scalars lose their quotes and keep their inner text.</summary>
        [Fact]
        public void FromYaml_QuotedScalars_Parsed()
        {
            TemplateNode root = YamlSubsetReader.Read("single: 'it''s here'\ndouble: \"say \\\"hi\\\"\"\n");

            Assert.Equal("it's here", root.Entries[0].Value.Scalar);
            Assert.Equal("say \"hi\"", root.Entries[1].Value.Scalar);
        }

        private static ReportTemplate Load(string fileName, string text)
        {
            if (fileName.EndsWith(".json", StringComparison.Ordinal))
            {
                return TemplateLoader.FromJson(text);
            }
            return TemplateLoader.FromYaml(text);
        }

        private static string ReadFixture(string relativePath)
        {
            string path = Path.Combine(
                AppContext.BaseDirectory,
                "Fixtures",
                "templates",
                relativePath.Replace('/', Path.DirectorySeparatorChar));
            return File.ReadAllText(path);
        }
    }
}
