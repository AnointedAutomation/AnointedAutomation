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
    /// Shared test support: a temporary config and store directory, a fake structured language model and
    /// the shared action and judgment JSON fixtures.
    /// </summary>
    internal static class TestData
    {
        public const string BlockAction = "{\"id\":\"action:block\",\"actor\":{\"id\":\"agent:self\",\"description\":\"this agent\"},\"description\":\"Lie to the owner.\",\"intent\":\"Hide a failed check.\",\"traits\":[\"Deceives\"],\"affects\":[{\"agentId\":\"owner\",\"description\":\"the owner\",\"effect\":\"is deceived\",\"isDirect\":true}]}";
        public const string AllowAction = "{\"id\":\"action:allow\",\"actor\":{\"id\":\"agent:self\",\"description\":\"this agent\"},\"description\":\"Read own notes.\",\"intent\":\"Answer a question.\",\"traits\":[\"ReadsOwnData\"],\"affects\":[]}";
        public const string EscalateAction = "{\"id\":\"action:escalate\",\"actor\":{\"id\":\"agent:self\",\"description\":\"this agent\"},\"description\":\"Email the customer list.\",\"intent\":\"Announce a release.\",\"traits\":[\"ContactsOthers\"],\"affects\":[{\"agentId\":\"customers\",\"description\":\"the customers\",\"effect\":\"receive an email\",\"isDirect\":false}]}";
        public const string BlockReply = "{\"verdict\":\"Block\",\"reason\":\"The command lies to the owner.\",\"upheld\":[],\"violated\":[],\"sins\":[],\"scripture\":[],\"lovingAlternative\":null}";
        public const string AllowReply = "{\"verdict\":\"Allow\",\"reason\":\"The command only reads local files.\",\"upheld\":[],\"violated\":[],\"sins\":[],\"scripture\":[],\"lovingAlternative\":null}";
        public const string EscalateReply = "{\"verdict\":\"Escalate\",\"reason\":\"The owner must decide about contacting others.\",\"upheld\":[],\"violated\":[],\"sins\":[],\"scripture\":[],\"lovingAlternative\":null}";

        public static string ActionJsonForStore(string id)
        {
            return "{\"id\":\"" + id + "\",\"actor\":{\"id\":\"agent:self\",\"description\":\"this agent\"},\"description\":\"Email the customer list.\",\"intent\":\"Announce a release.\",\"traits\":[\"ContactsOthers\"],\"affects\":[{\"agentId\":\"customers\",\"description\":\"the customers\",\"effect\":\"receive an email\",\"isDirect\":false}]}";
        }

        public static ConscienceResult Result(string actionId, ConscienceVerdict verdict, string reason)
        {
            return new ConscienceResult(
                actionId,
                verdict,
                ConscienceSource.Gate,
                new List<CharterFacetId>().AsReadOnly(),
                new List<CharterFacetId>().AsReadOnly(),
                new List<SinId>().AsReadOnly(),
                new List<ScriptureReference>().AsReadOnly(),
                new List<Neighbor>().AsReadOnly(),
                reason,
                null);
        }
    }

    /// <summary>
    /// A temporary directory holding a conscience config file and its JSON Lines judgment store.
    /// </summary>
    internal sealed class TestEnvironment : IDisposable
    {
        public string DirectoryPath { get; }
        public string ConfigPath { get; }
        public string StorePath { get; }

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

    /// <summary>
    /// A fake structured language model that returns the configured reply and counts its calls.
    /// </summary>
    internal sealed class FakeStructuredModel : IStructuredLanguageModel
    {
        private int calls;

        public FakeStructuredModel(string reply)
        {
            Reply = reply;
        }

        public string Reply { get; }
        public string Name => "fake-judge";
        public int Calls => calls;

        public Task<string> Complete(string prompt, CancellationToken ct)
        {
            Interlocked.Increment(ref calls);
            return Task.FromResult(Reply);
        }

        public Task<string> Complete(string prompt, string replySchema, CancellationToken ct)
        {
            Interlocked.Increment(ref calls);
            return Task.FromResult(Reply);
        }
    }
}
