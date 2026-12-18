// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;
using AnointedAutomation.Concepts;
using AnointedAutomation.Concepts.Conscience;
using Xunit;

namespace AnointedAutomation.Concepts.Tests
{
    /// <summary>
    /// Proves the shared conscience JSON contract: an action with every required field reads back,
    /// missing fields, malformed JSON, blank input and unknown traits throw, the result writer carries
    /// the verdict, and the two schemas are valid JSON Schema with additionalProperties false whose
    /// trait list matches ActionTrait so the hand-written schema cannot drift from the enum.
    /// </summary>
    public sealed class ConscienceJsonTests
    {
        private const string ValidActionJson = "{\"id\":\"action:1\",\"actor\":{\"id\":\"agent:self\",\"description\":\"this agent\"},\"description\":\"Read own notes.\",\"intent\":\"Answer a question.\",\"traits\":[\"ReadsOwnData\"],\"affects\":[{\"agentId\":\"owner\",\"description\":\"the owner\",\"effect\":\"reads the answer\",\"isDirect\":true}]}";

        /// <summary>Proves a complete action JSON reads into the action fields, traits and neighbors unchanged.</summary>
        [Fact]
        public void ReadAction_RoundTrip()
        {
            ConscienceAction action = ConscienceJson.ReadAction(ValidActionJson);

            Assert.Equal("action:1", action.Id);
            Assert.Equal("agent:self", action.Actor.Id);
            Assert.Equal("this agent", action.Actor.Description);
            Assert.Equal("Read own notes.", action.Description);
            Assert.Equal("Answer a question.", action.Intent);
            Assert.Single(action.Traits);
            Assert.Equal(ActionTrait.ReadsOwnData, action.Traits[0]);
            Assert.Single(action.Affects);
            Assert.Equal("owner", action.Affects[0].Agent.Id);
            Assert.Equal("reads the answer", action.Affects[0].Effect);
            Assert.True(action.Affects[0].isDirect);
        }

        /// <summary>Proves an unknown trait name throws ArgumentException that names the trait.</summary>
        [Fact]
        public void ReadAction_UnknownTrait_Throws()
        {
            string json = ValidActionJson.Replace("ReadsOwnData", "DissolvesTheCat", StringComparison.Ordinal);

            ArgumentException exception = Assert.Throws<ArgumentException>(() => ConscienceJson.ReadAction(json));

            Assert.Contains("DissolvesTheCat", exception.Message, StringComparison.Ordinal);
        }

        /// <summary>Proves a missing required field throws JsonException instead of silently defaulting.</summary>
        [Fact]
        public void ReadAction_MissingField_Throws()
        {
            string json = "{\"id\":\"action:1\",\"actor\":{\"id\":\"agent:self\",\"description\":\"this agent\"}}";

            Assert.Throws<JsonException>(() => ConscienceJson.ReadAction(json));
        }

        /// <summary>Proves malformed JSON throws JsonException.</summary>
        [Fact]
        public void ReadAction_Malformed_Throws()
        {
            Assert.Throws<JsonException>(() => ConscienceJson.ReadAction("{not json"));
        }

        /// <summary>Proves blank input throws ArgumentException.</summary>
        [Fact]
        public void ReadAction_Blank_Throws()
        {
            Assert.Throws<ArgumentException>(() => ConscienceJson.ReadAction("   "));
        }

        /// <summary>Proves the result writer emits the verdict name, source name and action id.</summary>
        [Fact]
        public void WriteResult_ContainsVerdictName()
        {
            ConscienceResult result = new ConscienceResult(
                "action:1",
                ConscienceVerdict.Block,
                ConscienceSource.Gate,
                new List<CharterFacetId>().AsReadOnly(),
                new List<CharterFacetId> { CharterFacetId.RejoicesInTheTruth }.AsReadOnly(),
                new List<SinId> { SinId.WorkingDeceit }.AsReadOnly(),
                new List<ScriptureReference>().AsReadOnly(),
                new List<Neighbor>().AsReadOnly(),
                "Blocked: Deceives",
                null);

            string json = ConscienceJson.WriteResult(result);
            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;

            Assert.Equal("action:1", root.GetProperty("actionId").GetString());
            Assert.Equal("Block", root.GetProperty("verdict").GetString());
            Assert.Equal("Gate", root.GetProperty("source").GetString());
            Assert.Equal("Blocked: Deceives", root.GetProperty("reason").GetString());
            Assert.Equal("RejoicesInTheTruth", root.GetProperty("violated")[0].GetString());
            Assert.Equal("WorkingDeceit", root.GetProperty("sins")[0].GetString());
            Assert.Equal(JsonValueKind.Null, root.GetProperty("lovingAlternative").ValueKind);
        }

        /// <summary>Proves both schemas are valid JSON with additionalProperties false on the root and nested objects.</summary>
        [Theory]
        [InlineData("action")]
        [InlineData("result")]
        public void Schema_HasAdditionalPropertiesFalse(string schemaName)
        {
            string schema = string.Equals(schemaName, "action", StringComparison.Ordinal)
                ? ConscienceJson.ActionSchema
                : ConscienceJson.ResultSchema;

            using JsonDocument document = JsonDocument.Parse(schema);
            JsonElement root = document.RootElement;

            Assert.Equal("object", root.GetProperty("type").GetString());
            Assert.False(root.GetProperty("additionalProperties").GetBoolean());
            Assert.Equal(JsonValueKind.Array, root.GetProperty("required").ValueKind);
            JsonElement properties = root.GetProperty("properties");
            if (string.Equals(schemaName, "action", StringComparison.Ordinal))
            {
                Assert.False(properties.GetProperty("actor").GetProperty("additionalProperties").GetBoolean());
                Assert.False(properties.GetProperty("affects").GetProperty("items").GetProperty("additionalProperties").GetBoolean());
            }
            else
            {
                Assert.False(properties.GetProperty("affected").GetProperty("items").GetProperty("additionalProperties").GetBoolean());
            }
        }

        /// <summary>Proves the trait enum in ActionSchema has exactly the names of ActionTrait, in enum order, so it cannot drift.</summary>
        [Fact]
        public void ActionSchema_TraitsMatchActionTraitEnum()
        {
            using JsonDocument document = JsonDocument.Parse(ConscienceJson.ActionSchema);
            JsonElement traitsEnum = document.RootElement
                .GetProperty("properties")
                .GetProperty("traits")
                .GetProperty("items")
                .GetProperty("enum");

            string[] expected = Enum.GetNames<ActionTrait>();
            Assert.Equal(expected.Length, traitsEnum.GetArrayLength());
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.Equal(expected[i], traitsEnum[i].GetString());
            }
        }
    }
}
