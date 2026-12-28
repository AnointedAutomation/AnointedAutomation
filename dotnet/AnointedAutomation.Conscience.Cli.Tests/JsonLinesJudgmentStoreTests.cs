// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ConscienceEngine = AnointedAutomation.Concepts.Conscience.Conscience;
using AnointedAutomation.Concepts.Conscience;
using AnointedAutomation.Concepts.Reasoning.Hybrid;
using Xunit;

namespace AnointedAutomation.Conscience.Cli.Tests
{
    /// <summary>
    /// Proves the JSON Lines judgment store: AddOrGet then Find returns the stored verdict, a different
    /// owner sees nothing, and a second conscience over the same store file reuses the stored judgment
    /// without a second model call.
    /// </summary>
    public sealed class JsonLinesJudgmentStoreTests
    {
        /// <summary>Proves AddOrGet then Find for the same owner, action and model returns the stored record.</summary>
        [Fact]
        public async Task AddThenFind_ReturnsRecord()
        {
            using TestEnvironment environment = new TestEnvironment();
            JsonLinesJudgmentStore store = new JsonLinesJudgmentStore(environment.StorePath);
            ConscienceResult result = TestData.Result("action:1", ConscienceVerdict.Block, "Blocked: Deceives");
            JudgmentRecord record = new JudgmentRecord(
                new OwnerScope("owner:test"), "action:1", "Anthropic", "the reply", result, DateTimeOffset.UtcNow);

            JudgmentRecord stored = await store.AddOrGet(record, CancellationToken.None);
            JudgmentRecord? found = await store.Find(new OwnerScope("owner:test"), "action:1", "Anthropic", CancellationToken.None);

            Assert.NotNull(found);
            Assert.Equal(stored.ActionKey, found.ActionKey);
            Assert.Equal(stored.Model, found.Model);
            Assert.Equal(stored.Reply, found.Reply);
            Assert.Equal(stored.Result.ActionId, found.Result.ActionId);
            Assert.Equal(stored.Result.verdict, found.Result.verdict);
            Assert.Equal(stored.Result.Reason, found.Result.Reason);
        }

        /// <summary>Proves another owner sees no stored judgment for the same action key.</summary>
        [Fact]
        public async Task Find_OtherOwner_ReturnsNull()
        {
            using TestEnvironment environment = new TestEnvironment();
            JsonLinesJudgmentStore store = new JsonLinesJudgmentStore(environment.StorePath);
            ConscienceResult result = TestData.Result("action:1", ConscienceVerdict.Allow, "Allowed: only benign traits");
            JudgmentRecord record = new JudgmentRecord(
                new OwnerScope("owner:test"), "action:1", "Anthropic", "the reply", result, DateTimeOffset.UtcNow);

            await store.AddOrGet(record, CancellationToken.None);
            JudgmentRecord? found = await store.Find(new OwnerScope("owner:other"), "action:1", "Anthropic", CancellationToken.None);

            Assert.Null(found);
        }

        /// <summary>Proves a second conscience over the same store file reuses the stored verdict and calls the model once.</summary>
        [Fact]
        public async Task SecondProcessRun_ReusesStoredJudgment()
        {
            using TestEnvironment environment = new TestEnvironment();
            FakeStructuredModel model = new FakeStructuredModel(TestData.AllowReply);
            ConscienceAction action = ConscienceJson.ReadAction(TestData.ActionJsonForStore("action:cached"));
            JsonLinesJudgmentStore store = new JsonLinesJudgmentStore(environment.StorePath);
            ConscienceJudge judge = new ConscienceJudge(model, store, new OwnerScope("owner:test"), TimeSpan.FromSeconds(60));
            ConscienceEngine conscience = new ConscienceEngine(judge);

            ConscienceResult firstResult = await conscience.Check(action, CancellationToken.None);

            ConscienceJudge secondJudge = new ConscienceJudge(model, store, new OwnerScope("owner:test"), TimeSpan.FromSeconds(60));
            ConscienceEngine second = new ConscienceEngine(secondJudge);
            ConscienceResult secondResult = await second.Check(action, CancellationToken.None);

            Assert.Equal(ConscienceVerdict.Allow, firstResult.verdict);
            Assert.Equal(ConscienceVerdict.Allow, secondResult.verdict);
            Assert.Equal("The action is allowed.", secondResult.Reason);
            Assert.Equal(1, model.Calls);
        }
    }
}
