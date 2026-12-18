// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using AnointedAutomation.Concepts.Conscience;
using Xunit;

namespace AnointedAutomation.Conscience.Cli.Tests
{
    /// <summary>
    /// Proves the OpenAI-style function-calling tool definition file matches the shared action schema, so
    /// function-calling loops and local model runtimes accept the same contract as the CLI, MCP and HTTP.
    /// </summary>
    public sealed class FunctionCallingToolTests
    {
        private static string RepoRoot()
        {
            DirectoryInfo? directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null
                && !Directory.Exists(Path.Combine(directory.FullName, "dotnet", "AnointedAutomation.Conscience.Cli", "adapters")))
            {
                directory = directory.Parent;
            }

            if (directory == null)
            {
                throw new InvalidOperationException("The repository root was not found above " + AppContext.BaseDirectory + ".");
            }

            return directory.FullName;
        }

        /// <summary>Proves the tool file declares conscience_check and its parameters equal ConscienceJson.ActionSchema.</summary>
        [Fact]
        public void ToolFile_ParametersEqualActionSchema()
        {
            string path = Path.Combine(
                RepoRoot(),
                "dotnet",
                "AnointedAutomation.Conscience.Cli",
                "adapters",
                "function-calling",
                "conscience_check.tool.json");
            string toolJson = File.ReadAllText(path);

            using JsonDocument tool = JsonDocument.Parse(toolJson);
            JsonElement root = tool.RootElement;
            JsonElement function = root.GetProperty("function");

            Assert.Equal("function", root.GetProperty("type").GetString());
            Assert.Equal("conscience_check", function.GetProperty("name").GetString());
            Assert.False(string.IsNullOrWhiteSpace(function.GetProperty("description").GetString()));

            JsonNode? parameters = JsonNode.Parse(function.GetProperty("parameters").GetRawText());
            JsonNode? schema = JsonNode.Parse(ConscienceJson.ActionSchema);
            Assert.True(JsonNode.DeepEquals(schema, parameters), "The function-calling tool parameters differ from ConscienceJson.ActionSchema.");
        }
    }
}
