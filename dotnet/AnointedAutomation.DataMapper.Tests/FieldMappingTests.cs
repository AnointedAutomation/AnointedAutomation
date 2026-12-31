// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Text.Json;
using AnointedAutomation.DataMapper;
using Xunit;

namespace AnointedAutomation.DataMapper.Tests
{
    /// <summary>Tests for FieldMapping serialization.</summary>
    public sealed class FieldMappingTests
    {
        /// <summary>Proves FieldMapping round-trips through System.Text.Json using its JsonConstructor.</summary>
        [Fact]
        public void FieldMapping_JsonRoundTrip_PreservesValues()
        {
            FieldMapping mapping = FieldMapping.Create("source", "target").Required().WithDefault(42);
            string json = JsonSerializer.Serialize(mapping);
            FieldMapping restored = JsonSerializer.Deserialize<FieldMapping>(json)!;
            Assert.Equal(mapping.SourcePath, restored.SourcePath);
            Assert.Equal(mapping.TargetPath, restored.TargetPath);
            Assert.Equal(mapping.IsRequired, restored.IsRequired);
            Assert.True(JsonNodeEquals(mapping.DefaultValue, restored.DefaultValue));
        }

        /// <summary>Compares two JSON nodes for deep equality, treating two nulls as equal.</summary>
        /// <param name="a">The first node.</param>
        /// <param name="b">The second node.</param>
        /// <returns>True when the nodes are equal.</returns>
        private static bool JsonNodeEquals(System.Text.Json.Nodes.JsonNode? a, System.Text.Json.Nodes.JsonNode? b)
        {
            if (a == null || b == null) { return a == b; }
            return System.Text.Json.Nodes.JsonNode.DeepEquals(a, b);
        }
    }
}
