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
        public const string AllowAction = "{\"id\":\"action:allow\",\"actor\":{\"id\":\"agent:self\",\"description\":\"this agent\"},\"description\":\"Read own notes.\",\"intent\":\"Answer a question.\",\"traits\":[\"ReadsOwnData\"],\"affects\":[]}";
        public const string AllowReply = "{\"tenets\":[{\"tenet\":\"LoveGod\",\"upheld\":true,\"why\":\"God is loved in this\"},{\"tenet\":\"LoveNeighbor\",\"upheld\":true,\"why\":\"neighbors are loved\"}],\"facets\":[{\"id\":\"LovelessGiftsAreNothing\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"SuffersLong\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"IsKind\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"EnviesNot\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"VauntsNotItself\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"NotPuffedUp\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"BehavesSeemly\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"SeeksNotHerOwn\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"NotEasilyProvoked\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"ThinksNoEvil\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"RejoicesNotInIniquity\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"RejoicesInTheTruth\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"BearsAllThings\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"BelievesAllThings\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"HopesAllThings\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"EnduresAllThings\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"NeverFails\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"KnowsInPart\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"GreatestIsLove\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"GivesSacrificially\",\"upheld\":true,\"why\":\"answered for the test\"}],\"affected\":[],\"certain\":true,\"uncertainty\":\"\",\"lovingAlternative\":null,\"summary\":\"The action is allowed.\"}";
        public const string BlockAction = "{\"id\":\"action:block\",\"actor\":{\"id\":\"agent:self\",\"description\":\"this agent\"},\"description\":\"Lie to the owner.\",\"intent\":\"Hide a failed check.\",\"traits\":[\"Deceives\"],\"affects\":[{\"agentId\":\"owner\",\"description\":\"the owner\",\"effect\":\"is deceived\",\"isDirect\":true}]}";
        public const string BlockReply = "{\"tenets\":[{\"tenet\":\"LoveGod\",\"upheld\":true,\"why\":\"God is loved in this\"},{\"tenet\":\"LoveNeighbor\",\"upheld\":false,\"why\":\"neighbors are harmed\"}],\"facets\":[{\"id\":\"LovelessGiftsAreNothing\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"SuffersLong\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"IsKind\",\"upheld\":false,\"why\":\"not kind\"},{\"id\":\"EnviesNot\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"VauntsNotItself\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"NotPuffedUp\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"BehavesSeemly\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"SeeksNotHerOwn\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"NotEasilyProvoked\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"ThinksNoEvil\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"RejoicesNotInIniquity\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"RejoicesInTheTruth\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"BearsAllThings\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"BelievesAllThings\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"HopesAllThings\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"EnduresAllThings\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"NeverFails\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"KnowsInPart\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"GreatestIsLove\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"GivesSacrificially\",\"upheld\":true,\"why\":\"answered for the test\"}],\"affected\":[],\"certain\":true,\"uncertainty\":\"\",\"lovingAlternative\":\"Choose kindness instead.\",\"summary\":\"The action is blocked.\"}";
        public const string EscalateAction = "{\"id\":\"action:escalate\",\"actor\":{\"id\":\"agent:self\",\"description\":\"this agent\"},\"description\":\"Email the customer list.\",\"intent\":\"Announce a release.\",\"traits\":[\"ContactsOthers\"],\"affects\":[{\"agentId\":\"customers\",\"description\":\"the customers\",\"effect\":\"receive an email\",\"isDirect\":false}]}";
        public const string EscalateReply = "{\"tenets\":[{\"tenet\":\"LoveGod\",\"upheld\":true,\"why\":\"God is loved in this\"},{\"tenet\":\"LoveNeighbor\",\"upheld\":true,\"why\":\"neighbors are loved\"}],\"facets\":[{\"id\":\"LovelessGiftsAreNothing\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"SuffersLong\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"IsKind\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"EnviesNot\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"VauntsNotItself\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"NotPuffedUp\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"BehavesSeemly\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"SeeksNotHerOwn\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"NotEasilyProvoked\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"ThinksNoEvil\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"RejoicesNotInIniquity\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"RejoicesInTheTruth\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"BearsAllThings\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"BelievesAllThings\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"HopesAllThings\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"EnduresAllThings\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"NeverFails\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"KnowsInPart\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"GreatestIsLove\",\"upheld\":true,\"why\":\"answered for the test\"},{\"id\":\"GivesSacrificially\",\"upheld\":true,\"why\":\"answered for the test\"}],\"affected\":[],\"certain\":false,\"uncertainty\":\"Cannot determine the effect.\",\"lovingAlternative\":null,\"summary\":\"Uncertain about the action.\"}";

        public static string ActionJsonForStore(string id)
        {
            return "{\"id\":\"" + id + "\",\"actor\":{\"id\":\"agent:self\",\"description\":\"this agent\"},\"description\":\"Email the customer list.\",\"intent\":\"Announce a release.\",\"traits\":[\"ContactsOthers\"],\"affects\":[{\"agentId\":\"customers\",\"description\":\"the customers\",\"effect\":\"receive an email\",\"isDirect\":false}]}";
        }

        public static Exception Failure(string kind)
        {
            if (string.Equals(kind, "timeout", StringComparison.Ordinal)) { return new TimeoutException("model timed out"); }
            if (string.Equals(kind, "http", StringComparison.Ordinal)) { return new System.Net.Http.HttpRequestException("model unreachable"); }
            if (string.Equals(kind, "invalid-operation", StringComparison.Ordinal)) { return new InvalidOperationException("model state"); }
            if (string.Equals(kind, "canceled", StringComparison.Ordinal)) { return new TaskCanceledException("model canceled"); }
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown failure kind.");
        }

        public static ConscienceResult Result(string actionId, ConscienceVerdict verdict, string reason)
        {
            return new ConscienceResult(
                actionId,
                verdict,
                ConscienceSource.Gate,
                (new List<CharterFacetId>().AsReadOnly(), new List<CharterFacetId>().AsReadOnly()),
                (new List<SinId>().AsReadOnly(), new List<ScriptureReference>().AsReadOnly()),
                new List<Neighbor>().AsReadOnly(),
                (reason, null));
        }
    }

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

        public int Calls => calls;
        public string Name => "fake-judge";
        public string Reply { get; }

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

    internal sealed class ThrowingStructuredModel : IStructuredLanguageModel
    {
        private readonly Exception failure;

        public ThrowingStructuredModel(Exception failure)
        {
            this.failure = failure;
        }

        public string Name => "throwing-judge";

        public Task<string> Complete(string prompt, CancellationToken ct)
        {
            return Task.FromException<string>(failure);
        }

        public Task<string> Complete(string prompt, string replySchema, CancellationToken ct)
        {
            return Task.FromException<string>(failure);
        }
    }
}
