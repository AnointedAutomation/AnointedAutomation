// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Text.Json.Nodes;
using AnointedAutomation.DataMapper;
using Xunit;

namespace AnointedAutomation.DataMapper.Tests
{
    /// <summary>
    /// Tests for the RecordMapper class.
    /// </summary>
    public sealed class RecordMapperTests
    {
        private const string FullName = "fullName";
        private const string ItemsQty = "items[].qty";
        private const string ItemsSku = "items[].sku";
        private const string Lines = "lines";
        private const string LinesCode = "lines[].code";
        private const string LinesQuantity = "lines[].quantity";
        private const string Missing = "missing";
        private const string MissingField = "missingField";
        private const string NullField = "nullField";
        private const string Output = "output";
        private const string Quantity = "quantity";
        private const string ShapeMismatch = "shape-mismatch";
        private const string Value = "value";

        /// <summary>
        /// MapBatch_SecondRowFails_RowIndexOneOthersMapped: proves batch continues after failure and reports row index.
        /// </summary>
        [Fact]
        public void MapBatch_SecondRowFails_RowIndexOneOthersMapped()
        {
            FieldMapping[] mappings =
            {
                FieldMapping.Create("id", "id").Required(),
                FieldMapping.Create("name", FullName)
            };

            DataMap map = DataMap.Create(mappings);

            JsonObject source1 = JsonNode.Parse("""{"id":1,"name":"Alice"}""")!.AsObject();
            JsonObject source2 = JsonNode.Parse("""{"name":"Bob"}""")!.AsObject(); // missing required id
            JsonObject source3 = JsonNode.Parse("""{"id":3,"name":"Carol"}""")!.AsObject();

            IReadOnlyList<JsonObject> sources = new[] { source1, source2, source3 };
            IReadOnlyList<MapResult> results = RecordMapper.MapBatch(map, sources);

            Assert.Equal(3, results.Count);

            // First row succeeds
            Assert.True(results[0].Success);
            Assert.NotNull(results[0].Target);
            Assert.Equal(1, results[0].Target!["id"]!.GetValue<int>());

            // Second row fails with row index 1
            Assert.False(results[1].Success);
            Assert.Null(results[1].Target);
            Assert.Single(results[1].Errors);
            Assert.Equal(1, results[1].Errors[0].Row);
            Assert.Equal(Missing, results[1].Errors[0].Code);

            // Third row succeeds
            Assert.True(results[2].Success);
            Assert.NotNull(results[2].Target);
            Assert.Equal(3, results[2].Target!["id"]!.GetValue<int>());
        }

        /// <summary>
        /// Map_AbsentRequired_MissingError: proves absent required field produces missing error.
        /// </summary>
        [Fact]
        public void Map_AbsentRequired_MissingError()
        {
            FieldMapping[] mappings =
            {
                FieldMapping.Create(MissingField, Output).Required()
            };

            DataMap map = DataMap.Create(mappings);

            JsonObject source = JsonNode.Parse("""{}""")!.AsObject();
            MapResult result = RecordMapper.Map(map, source);

            Assert.False(result.Success);
            Assert.Null(result.Target);
            Assert.Single(result.Errors);
            MapError error = result.Errors[0];
            Assert.Equal(Missing, error.Code);
            Assert.Equal(MissingField, error.SourcePath);
            Assert.Equal(Output, error.TargetPath);
            Assert.Null(error.Row);
        }

        /// <summary>
        /// Map_AbsentWithDefault_WritesDefault: proves absent field with default writes the default.
        /// </summary>
        [Fact]
        public void Map_AbsentWithDefault_WritesDefault()
        {
            FieldMapping[] mappings =
            {
                FieldMapping.Create(MissingField, Output).WithDefault(42)
            };

            DataMap map = DataMap.Create(mappings);

            JsonObject source = JsonNode.Parse("""{}""")!.AsObject();
            MapResult result = RecordMapper.Map(map, source);

            Assert.True(result.Success);
            Assert.NotNull(result.Target);
            Assert.Equal(42, result.Target[Output]!.GetValue<int>());
        }

        /// <summary>
        /// Map_CollectionAbsentRequired_MissingError: proves an absent required collection reports missing.
        /// </summary>
        [Fact]
        public void Map_CollectionAbsentRequired_MissingError()
        {
            FieldMapping[] mappings =
            {
                FieldMapping.Create(ItemsSku, LinesCode).Required()
            };

            DataMap map = DataMap.Create(mappings);

            JsonObject source = JsonNode.Parse("""{}""")!.AsObject();
            MapResult result = RecordMapper.Map(map, source);

            Assert.False(result.Success);
            Assert.Null(result.Target);
            Assert.Single(result.Errors);
            Assert.Equal(Missing, result.Errors[0].Code);
        }

        /// <summary>
        /// Map_CollectionAbsentWithDefault_WritesDefault: proves an absent collection with a default writes one element.
        /// </summary>
        [Fact]
        public void Map_CollectionAbsentWithDefault_WritesDefault()
        {
            FieldMapping[] mappings =
            {
                FieldMapping.Create(ItemsQty, LinesQuantity).WithDefault(1)
            };

            DataMap map = DataMap.Create(mappings);

            JsonObject source = JsonNode.Parse("""{}""")!.AsObject();
            MapResult result = RecordMapper.Map(map, source);

            Assert.True(result.Success);
            Assert.NotNull(result.Target);
            JsonArray lines = result.Target[Lines]!.AsArray();
            Assert.Single(lines);
            Assert.Equal(1, lines[0]![Quantity]!.GetValue<int>());
        }

        /// <summary>
        /// Map_CollectionElementNotObject_ShapeMismatch: proves a non-object array element reports shape-mismatch.
        /// </summary>
        [Fact]
        public void Map_CollectionElementNotObject_ShapeMismatch()
        {
            FieldMapping[] mappings =
            {
                FieldMapping.Create(ItemsSku, LinesCode)
            };

            DataMap map = DataMap.Create(mappings);

            JsonObject source = JsonNode.Parse("""{"items":["not an object"]}""")!.AsObject();
            MapResult result = RecordMapper.Map(map, source);

            Assert.False(result.Success);
            Assert.Null(result.Target);
            Assert.Single(result.Errors);
            Assert.Equal(ShapeMismatch, result.Errors[0].Code);
        }

        /// <summary>
        /// Map_CollectionNested_MapsEachElement: proves nested collection paths map through each level.
        /// </summary>
        [Fact]
        public void Map_CollectionNested_MapsEachElement()
        {
            FieldMapping[] mappings =
            {
                FieldMapping.Create("groups[].items[].sku", "sections[].lines[].code")
            };

            DataMap map = DataMap.Create(mappings);

            JsonObject source = JsonNode.Parse("""{"groups":[{"items":[{"sku":"A1"},{"sku":"B2"}]}]}""")!.AsObject();
            MapResult result = RecordMapper.Map(map, source);

            Assert.True(result.Success);
            Assert.NotNull(result.Target);
            JsonArray sections = result.Target["sections"]!.AsArray();
            Assert.Single(sections);
            JsonArray lines = sections[0]![Lines]!.AsArray();
            Assert.Equal(2, lines.Count);
            Assert.Equal("A1", lines[0]!["code"]!.GetValue<string>());
            Assert.Equal("B2", lines[1]!["code"]!.GetValue<string>());
        }

        /// <summary>
        /// Map_CollectionNullRequired_NullRequiredError: proves JSON null in a collection element reports null-required.
        /// </summary>
        [Fact]
        public void Map_CollectionNullRequired_NullRequiredError()
        {
            FieldMapping[] mappings =
            {
                FieldMapping.Create(ItemsSku, LinesCode).Required()
            };

            DataMap map = DataMap.Create(mappings);

            JsonObject source = JsonNode.Parse("""{"items":[{"sku":null}]}""")!.AsObject();
            MapResult result = RecordMapper.Map(map, source);

            Assert.False(result.Success);
            Assert.Null(result.Target);
            Assert.Single(result.Errors);
            Assert.Equal("null-required", result.Errors[0].Code);
            Assert.Equal(ItemsSku, result.Errors[0].SourcePath);
            Assert.Equal(LinesCode, result.Errors[0].TargetPath);
        }

        /// <summary>
        /// Map_CollectionOptionalNull_WritesNull: proves JSON null in a collection element writes null when optional.
        /// </summary>
        [Fact]
        public void Map_CollectionOptionalNull_WritesNull()
        {
            FieldMapping[] mappings =
            {
                FieldMapping.Create(ItemsSku, LinesCode)
            };

            DataMap map = DataMap.Create(mappings);

            JsonObject source = JsonNode.Parse("""{"items":[{"sku":null}]}""")!.AsObject();
            MapResult result = RecordMapper.Map(map, source);

            Assert.True(result.Success);
            Assert.NotNull(result.Target);
            JsonArray lines = result.Target[Lines]!.AsArray();
            Assert.Single(lines);
            Assert.Null(lines[0]!["code"]);
        }

        /// <summary>
        /// Map_CollectionSourceNotArray_ShapeMismatch: proves a non-array at [] reports shape-mismatch.
        /// </summary>
        [Fact]
        public void Map_CollectionSourceNotArray_ShapeMismatch()
        {
            FieldMapping[] mappings =
            {
                FieldMapping.Create(ItemsSku, LinesCode)
            };

            DataMap map = DataMap.Create(mappings);

            JsonObject source = JsonNode.Parse("""{"items":"not an array"}""")!.AsObject();
            MapResult result = RecordMapper.Map(map, source);

            Assert.False(result.Success);
            Assert.Null(result.Target);
            Assert.Single(result.Errors);
            Assert.Equal(ShapeMismatch, result.Errors[0].Code);
        }

        /// <summary>
        /// Map_Collection_MapsEachElement: proves collection mapping with [] works.
        /// </summary>
        [Fact]
        public void Map_Collection_MapsEachElement()
        {
            FieldMapping[] mappings =
            {
                FieldMapping.Create(ItemsSku, LinesCode),
                FieldMapping.Create(ItemsQty, LinesQuantity).WithDefault(1)
            };

            DataMap map = DataMap.Create(mappings);

            JsonObject source = JsonNode.Parse("""{"items":[{"sku":"A1","qty":3},{"sku":"B2"}]}""")!.AsObject();
            MapResult result = RecordMapper.Map(map, source);

            Assert.True(result.Success);
            Assert.NotNull(result.Target);
            JsonArray lines = result.Target[Lines]!.AsArray();
            AssertMappedLines(lines);
        }

        /// <summary>
        /// Map_ConverterFails_ReportsBothPaths: proves converter failure reports source and target paths.
        /// </summary>
        [Fact]
        public void Map_ConverterFails_ReportsBothPaths()
        {
            FieldMapping[] mappings =
            {
                FieldMapping.Create(Value, Output).WithConverter(new FailingConverter())
            };

            DataMap map = DataMap.Create(mappings);

            JsonObject source = JsonNode.Parse("""{Value:"invalid"}""")!.AsObject();
            MapResult result = RecordMapper.Map(map, source);

            Assert.False(result.Success);
            Assert.Null(result.Target);
            Assert.Single(result.Errors);
            MapError error = result.Errors[0];
            Assert.Equal("conversion-failed", error.Code);
            Assert.Equal(Value, error.SourcePath);
            Assert.Equal(Output, error.TargetPath);
            Assert.Contains("FailingConverter", error.Message);
        }
        /// <summary>
        /// Map_NestedRename_CopiesValue: proves nested path rename works.
        /// </summary>
        [Fact]
        public void Map_NestedRename_CopiesValue()
        {
            FieldMapping[] mappings =
            {
                FieldMapping.Create("user.id", "id").Required(),
                FieldMapping.Create("user.name", FullName),
                FieldMapping.Create("user.email", "contact.email").Required()
            };

            DataMap map = DataMap.Create(mappings);

            JsonObject source = JsonNode.Parse("""{"user":{"id":42,"name":"Alice","email":"alice@example.com"}}""")!.AsObject();
            MapResult result = RecordMapper.Map(map, source);

            Assert.True(result.Success);
            Assert.NotNull(result.Target);
            Assert.Equal(42, result.Target["id"]!.GetValue<int>());
            Assert.Equal("Alice", result.Target[FullName]!.GetValue<string>());
            Assert.Equal("alice@example.com", result.Target["contact"]!["email"]!.GetValue<string>());
        }

        /// <summary>
        /// Map_NullOptional_WritesNull: proves null optional field writes null to target.
        /// </summary>
        [Fact]
        public void Map_NullOptional_WritesNull()
        {
            FieldMapping[] mappings =
            {
                FieldMapping.Create(NullField, Output)
            };

            DataMap map = DataMap.Create(mappings);

            JsonObject source = JsonNode.Parse("""{NullField:null}""")!.AsObject();
            MapResult result = RecordMapper.Map(map, source);

            Assert.True(result.Success);
            Assert.NotNull(result.Target);
            Assert.Null(result.Target[Output]);
        }

        /// <summary>
        /// Map_NullRequired_NullRequiredError: proves null required field produces null-required error.
        /// </summary>
        [Fact]
        public void Map_NullRequired_NullRequiredError()
        {
            FieldMapping[] mappings =
            {
                FieldMapping.Create(NullField, Output).Required()
            };

            DataMap map = DataMap.Create(mappings);

            JsonObject source = JsonNode.Parse("""{NullField:null}""")!.AsObject();
            MapResult result = RecordMapper.Map(map, source);

            Assert.False(result.Success);
            Assert.Null(result.Target);
            Assert.Single(result.Errors);
            MapError error = result.Errors[0];
            Assert.Equal("null-required", error.Code);
            Assert.Equal(NullField, error.SourcePath);
            Assert.Equal(Output, error.TargetPath);
        }

        /// <summary>
        /// Map_ShapeMismatch_Reported: proves shape mismatch is reported when navigating into non-object.
        /// </summary>
        [Fact]
        public void Map_ShapeMismatch_Reported()
        {
            FieldMapping[] mappings =
            {
                FieldMapping.Create("value.nested", Output)
            };

            DataMap map = DataMap.Create(mappings);

            JsonObject source = JsonNode.Parse("""{Value:"not an object"}""")!.AsObject();
            MapResult result = RecordMapper.Map(map, source);

            Assert.False(result.Success);
            Assert.Null(result.Target);
            Assert.Single(result.Errors);
            MapError error = result.Errors[0];
            Assert.Equal(ShapeMismatch, error.Code);
            Assert.Equal("value.nested", error.SourcePath);
            Assert.Equal(Output, error.TargetPath);
        }

        /// <summary>
        /// Map_SourceUnchanged_AfterMap: proves source is never modified.
        /// </summary>
        [Fact]
        public void Map_SourceUnchanged_AfterMap()
        {
            FieldMapping[] mappings =
            {
                FieldMapping.Create(Value, Output)
            };

            DataMap map = DataMap.Create(mappings);

            JsonObject originalSource = JsonNode.Parse("""{Value:123}""")!.AsObject();
            JsonObject sourceClone = originalSource.DeepClone().AsObject();

            RecordMapper.Map(map, originalSource);

            Assert.True(JsonNode.DeepEquals(originalSource, sourceClone));
        }

        /// <summary>
        /// ReadmeExample_Compiles_AndRuns: proves the README quick-start example compiles and runs.
        /// </summary>
        [Fact]
        public void ReadmeExample_Compiles_AndRuns()
        {
            // This test compiles the exact example from the README
            FieldMapping[] mappings =
            {
                FieldMapping.Create("user.id", "id").Required(),
                FieldMapping.Create("user.name", FullName),
                FieldMapping.Create("user.email", "contact.email").Required(),
                FieldMapping.Create(ItemsSku, LinesCode),
                FieldMapping.Create(ItemsQty, LinesQuantity).WithDefault(1),
                FieldMapping.Create("metadata.created", "createdAt").WithConverter(new IsoDateConverter())
            };

            DataMap map = DataMap.Create(mappings);

            JsonObject source = JsonNode.Parse("""{"user":{"id":42,"name":"Alice","email":"alice@example.com"},"items":[{"sku":"A1","qty":3},{"sku":"B2"}],"metadata":{"created":"2026-01-15T10:30:00Z"}}""")!.AsObject();
            MapResult result = RecordMapper.Map(map, source);

            Assert.True(result.Success);
            Assert.NotNull(result.Target);
            Assert.Equal(42, result.Target["id"]!.GetValue<int>());
            Assert.Equal("Alice", result.Target[FullName]!.GetValue<string>());
            Assert.Equal("alice@example.com", result.Target["contact"]!["email"]!.GetValue<string>());
            JsonArray lines = result.Target[Lines]!.AsArray();
            AssertMappedLines(lines);
            Assert.Equal("2026-01-15T10:30:00Z", result.Target["createdAt"]!.GetValue<string>());
        }

        private static void AssertMappedLines(JsonArray lines)
        {
            Assert.Equal(2, lines.Count);
            Assert.Equal("A1", lines[0]!["code"]!.GetValue<string>());
            Assert.Equal(3, lines[0]![Quantity]!.GetValue<int>());
            Assert.Equal("B2", lines[1]!["code"]!.GetValue<string>());
            Assert.Equal(1, lines[1]![Quantity]!.GetValue<int>());
        }

        private sealed class FailingConverter : IValueConverter
        {
            public string Name => "FailingConverter";

            public ConversionResult Convert(JsonNode? value)
            {
                return ConversionResult.Failure("Invalid format");
            }
        }

        private sealed class IsoDateConverter : IValueConverter
        {
            public string Name => "IsoDateConverter";

            public ConversionResult Convert(JsonNode? value)
            {
                if (value == null)
                {
                    return ConversionResult.Success(null);
                }

                string str = value.GetValue<string>();
                // In a real converter, we'd parse and reformat. For the test, just pass through.
                return ConversionResult.Success(str);
            }
        }
    }
}