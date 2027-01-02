// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Concepts;
using AnointedAutomation.Concepts.Conscience;
using AnointedAutomation.Concepts.Reasoning.Language;


namespace AnointedAutomation.Conscience.Cli.Tests
{
    /// <summary>
    /// A temporary directory holding a conscience config file and its JSON Lines judgment store.
    /// </summary>
    internal sealed class TestEnvironment : IDisposable
    {
        public TestEnvironment()
        {
            DirectoryPath = Path.Combine(Path.GetTempPath(), "conscience-cli-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(DirectoryPath);
            StorePath = Path.Combine(DirectoryPath, "judgments.jsonl");
            ConfigPath = Path.Combine(DirectoryPath, "conscience.json");
            string configJson = "{\n  \"Conscience\": {\n    \"Owner\": \"owner:test\",\n    \"Provider\": \"Anthropic\",\n    \"StorePath\": "
                + JsonSerializer.Serialize(StorePath)
                + ",\n    \"HookTools\": [\"Bash\", \"Write\"]\n  }\n}";
            File.WriteAllText(ConfigPath, configJson);
        }

        public string ConfigPath { get; }
        public string DirectoryPath { get; }
        public string StorePath { get; }

        public ConscienceConfig Config()
        {
            return new ConscienceConfig(
                "owner:test",
                "Anthropic",
                StorePath,
                new List<string> { "Bash", "Write" }.AsReadOnly());
        }

        public void Dispose()
        {
            if (Directory.Exists(DirectoryPath))
            {
                Directory.Delete(DirectoryPath, true);
            }
        }
    }
}
