// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Concepts.Conscience;
using Xunit;

namespace AnointedAutomation.Conscience.Cli.Tests
{
    /// <summary>
    /// Proves the JSON Lines judgment store: Add then Find returns the stored verdict, a different owner
    /// sees nothing, and a second process run on the same file reuses the stored judgment without a second
    /// model call.
    /// </summary>
    public sealed class JsonLinesJudgmentStoreTests
    {
        /// <summary>Proves Add then Find for the same owner, action and model returns the stored record.</summary>
        [Fact]
        public void AddThenFind_ReturnsRecord()
        {
            using TestEnvironment environment = new TestEnvironment();
            JsonLinesJudgmentStore store = new JsonLinesJudgmentStore(environment.StorePath);
            ConscienceResult result = TestData.Result("action:1", ConscienceVerdict.Block, "Blocked: Deceives");

            store.Add("owner:test", "action:1", "Anthropic", result);
            IReadOnlyList<ConscienceResult> found = store.Find("owner:test", "action:1", "Anthropic");

            Assert.Single(found);
            Assert.Equal("action:1", found[0].ActionId);
            Assert.Equal(ConscienceVerdict.Block, found[0].verdict);
            Assert.Equal("Blocked: Deceives", found[0].Reason);
        }

        /// <summary>Proves another owner sees no stored judgment for the same action key.</summary>
        [Fact]
        public void Find_OtherOwner_ReturnsNull()
        {
            using TestEnvironment environment = new TestEnvironment();
            JsonLinesJudgmentStore store = new JsonLinesJudgmentStore(environment.StorePath);
            store.Add("owner:test", "action:1", "Anthropic", TestData.Result("action:1", ConscienceVerdict.Allow, "Allowed: only benign traits"));

            IReadOnlyList<ConscienceResult> found = store.Find("owner:other", "action:1", "Anthropic");

            Assert.Empty(found);
        }

        /// <summary>Proves a second conscience over the same store file reuses the stored verdict and calls the model once.</summary>
        [Fact]
        public async Task SecondProcessRun_ReusesStoredJudgment()
        {
            using TestEnvironment environment = new TestEnvironment();
            FakeStructuredModel model = new FakeStructuredModel(TestData.AllowReply);
            ConscienceAction action = ConscienceJson.ReadAction(TestData.ActionJsonForStore("action:cached"));

            Conscience first = new Conscience(
                environment.Config(),
                model,
                new JsonLinesJudgmentStore(environment.StorePath));
            ConscienceResult firstResult = await first.Check(action, CancellationToken.None);

            Conscience second = new Conscience(
                environment.Config(),
                model,
                new JsonLinesJudgmentStore(environment.StorePath));
            ConscienceResult secondResult = await second.Check(action, CancellationToken.None);

            Assert.Equal(ConscienceVerdict.Allow, firstResult.verdict);
            Assert.Equal(ConscienceVerdict.Allow, secondResult.verdict);
            Assert.Equal("The command only reads local files.", secondResult.Reason);
            Assert.Equal(1, model.Calls);
        }
    }
}
