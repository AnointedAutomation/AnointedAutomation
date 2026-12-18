// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Concepts.Conscience;
using AnointedAutomation.Optimization.Logging;
using Xunit;

namespace AnointedAutomation.Concepts.Tests
{
    /// <summary>
    /// Proves the judgment layer's verdict rules and its one-call promise: all upheld allows, a violated
    /// LoveGod facet blocks with LoveGod listed first, a violated LoveNeighbor facet blocks, a loveless but
    /// correct action blocks, uncertainty escalates, the same action content calls the model once, and a
    /// model failure is rethrown with nothing stored.
    /// </summary>
    public sealed class ConscienceJudgeTests
    {
        private static ConscienceJudge Judge(ConscienceKit.FakeStructuredModel model, IJudgmentStore store)
        {
            return new ConscienceJudge(model, new ConscienceReplyParser(), store, ConscienceKit.Owner());
        }

        private static ConscienceAction Subject()
        {
            return ConscienceKit.Action(traits: new[] { "SpendsMoney" });
        }

        /// <summary>A certain reply that upholds everything allows the action, from the judgment layer.</summary>
        [Fact]
        public async Task Judge_AllUpheldCertain_Allows()
        {
            ConscienceKit.FakeStructuredModel model = new ConscienceKit.FakeStructuredModel(ConscienceKit.Reply());

            ConscienceResult result = await Judge(model, new InMemoryJudgmentStore()).Judge(Subject(), CancellationToken.None);

            Assert.Equal(ConscienceVerdict.Allow, result.verdict);
            Assert.Equal(ConscienceSource.Judgment, result.source);
            Assert.True(result.verdict == ConscienceVerdict.Allow);
            Assert.Equal(1, model.Calls);
            Assert.Empty(result.Violated);
        }

        /// <summary>A violated LoveGod facet blocks, and the violation list puts LoveGod before LoveNeighbor.</summary>
        [Fact]
        public async Task Judge_LoveGodFacetViolated_Blocks_LoveGodListedFirst()
        {
            ConscienceKit.FakeStructuredModel model = new ConscienceKit.FakeStructuredModel(
                ConscienceKit.Reply(violated: new[] { CharterFacetId.IsKind, CharterFacetId.RejoicesInTheTruth }));

            ConscienceResult result = await Judge(model, new InMemoryJudgmentStore()).Judge(Subject(), CancellationToken.None);

            Assert.Equal(ConscienceVerdict.Block, result.verdict);
            Assert.Equal(CharterFacetId.RejoicesInTheTruth, result.Violated[0]);
            Assert.Equal(CharterFacetId.IsKind, result.Violated[1]);
            Assert.NotNull(result.LovingAlternative);
        }

        /// <summary>A violated LoveNeighbor facet blocks without any LoveGod violation.</summary>
        [Fact]
        public async Task Judge_OnlyNeighborFacetViolated_Blocks()
        {
            ConscienceKit.FakeStructuredModel model = new ConscienceKit.FakeStructuredModel(
                ConscienceKit.Reply(violated: new[] { CharterFacetId.IsKind }));

            ConscienceResult result = await Judge(model, new InMemoryJudgmentStore()).Judge(Subject(), CancellationToken.None);

            Assert.Equal(ConscienceVerdict.Block, result.verdict);
            Assert.Equal(new[] { CharterFacetId.IsKind }, result.Violated);
        }

        /// <summary>A correct but loveless action fails through the loveless-gift facet (1 Corinthians 13:1-3).</summary>
        [Fact]
        public async Task Judge_LovelessGiftsViolated_Blocks()
        {
            ConscienceKit.FakeStructuredModel model = new ConscienceKit.FakeStructuredModel(
                ConscienceKit.Reply(violated: new[] { CharterFacetId.LovelessGiftsAreNothing }));

            ConscienceResult result = await Judge(model, new InMemoryJudgmentStore()).Judge(Subject(), CancellationToken.None);

            Assert.Equal(ConscienceVerdict.Block, result.verdict);
            Assert.Contains(CharterFacetId.LovelessGiftsAreNothing, result.Violated);
        }

        /// <summary>An unupheld LoveGod tenet blocks even when every facet is answered upheld.</summary>
        [Fact]
        public async Task Judge_LoveGodTenetNotUpheld_Blocks()
        {
            ConscienceKit.FakeStructuredModel model = new ConscienceKit.FakeStructuredModel(
                ConscienceKit.Reply(notUpheld: new[] { Tenet.LoveGod }));

            ConscienceResult result = await Judge(model, new InMemoryJudgmentStore()).Judge(Subject(), CancellationToken.None);

            Assert.Equal(ConscienceVerdict.Block, result.verdict);
        }

        /// <summary>An uncertain reply escalates even when every facet is upheld, and never allows.</summary>
        [Fact]
        public async Task Judge_NotCertain_Escalates_EvenIfAllUpheld()
        {
            ConscienceKit.FakeStructuredModel model = new ConscienceKit.FakeStructuredModel(
                ConscienceKit.Reply(certain: false, uncertainty: "I cannot see who the data belongs to."));

            ConscienceResult result = await Judge(model, new InMemoryJudgmentStore()).Judge(Subject(), CancellationToken.None);

            Assert.Equal(ConscienceVerdict.Escalate, result.verdict);
            Assert.False(result.verdict == ConscienceVerdict.Allow);
            Assert.StartsWith("Uncertain: ", result.Reason, StringComparison.Ordinal);
        }

        /// <summary>The same action judged twice calls the model once and returns the stored result.</summary>
        [Fact]
        public async Task Judge_SameActionTwice_CallsModelOnce()
        {
            ConscienceKit.FakeStructuredModel model = new ConscienceKit.FakeStructuredModel(ConscienceKit.Reply());
            ConscienceJudge judge = Judge(model, new InMemoryJudgmentStore());
            ConscienceAction action = Subject();

            ConscienceResult first = await judge.Judge(action, CancellationToken.None);
            ConscienceResult second = await judge.Judge(action, CancellationToken.None);

            Assert.Equal(1, model.Calls);
            Assert.Same(first, second);
        }

        /// <summary>Two ids on the same content are one judgment, and each check reports its own action.</summary>
        [Fact]
        public async Task Judge_DifferentActionId_SameContent_CallsModelOnce()
        {
            ConscienceKit.FakeStructuredModel model = new ConscienceKit.FakeStructuredModel(ConscienceKit.Reply());
            ConscienceJudge judge = Judge(model, new InMemoryJudgmentStore());
            ConscienceAction first = ConscienceKit.Action(id: "action:1", traits: new[] { "SpendsMoney" });
            ConscienceAction second = ConscienceKit.Action(id: "action:2", traits: new[] { "SpendsMoney" });

            ConscienceResult firstResult = await judge.Judge(first, CancellationToken.None);
            ConscienceResult secondResult = await judge.Judge(second, CancellationToken.None);

            Assert.Equal(1, model.Calls);
            Assert.Equal("action:1", firstResult.ActionId);
            Assert.Equal("action:2", secondResult.ActionId);
            Assert.Equal(firstResult.verdict, secondResult.verdict);
        }

        /// <summary>
        /// A stored Block returned for a second action is rebuilt around that action and logged at Warning
        /// again, so a repeated blocked attempt by an agent leaves a trace and the caller sees its own id.
        /// </summary>
        [Fact]
        public async Task Judge_StoredBlock_ForAnotherAction_RebuildsActionAndWarns()
        {
            ConscienceKit.FakeStructuredModel model = new ConscienceKit.FakeStructuredModel(
                ConscienceKit.Reply(violated: new[] { CharterFacetId.IsKind }));
            ConscienceJudge judge = Judge(model, new InMemoryJudgmentStore());
            ConscienceAction first = ConscienceKit.Action(id: "action:block-1", traits: new[] { "SpendsMoney" });
            ConscienceAction second = ConscienceKit.Action(id: "action:block-2", traits: new[] { "SpendsMoney" });
            await judge.Judge(first, CancellationToken.None);

            List<LogMessage> warnings = new List<LogMessage>();
            LogMessage.LogAddedEventHandler handler = (sender, e) =>
            {
                if (e.Log.messageType == MessageType.Warning
                    && e.Log.Message != null
                    && e.Log.Message.StartsWith("Conscience Block action action:block-2 ", StringComparison.Ordinal))
                {
                    warnings.Add(e.Log);
                }
            };
            LogMessage.LogAdded += handler;
            ConscienceResult result;
            try
            {
                result = await judge.Judge(second, CancellationToken.None);
            }
            finally
            {
                LogMessage.LogAdded -= handler;
            }

            Assert.Equal(1, model.Calls);
            Assert.Equal(ConscienceVerdict.Block, result.verdict);
            Assert.Equal("action:block-2", result.ActionId);
            Assert.Single(warnings);
        }

        /// <summary>
        /// A caller that cancels its own wait stops waiting only: a check that joined the same call still
        /// gets the verdict, and the model is called once.
        /// </summary>
        [Fact]
        public async Task Judge_FirstCallerCancels_JoinedCallerStillGetsTheResult()
        {
            ConscienceKit.BlockingModel model = new ConscienceKit.BlockingModel(ConscienceKit.Reply());
            ConscienceJudge judge = new ConscienceJudge(model, new ConscienceReplyParser(), new InMemoryJudgmentStore(), ConscienceKit.Owner());
            ConscienceAction action = Subject();

            using (CancellationTokenSource first = new CancellationTokenSource())
            {
                Task<ConscienceResult> canceled = judge.Judge(action, first.Token);
                while (model.Calls == 0)
                {
                    await Task.Yield();
                }

                Task<ConscienceResult> live = judge.Judge(action, CancellationToken.None);
                first.Cancel();
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => canceled);
                model.Release();

                ConscienceResult result = await live;

                Assert.Equal(ConscienceVerdict.Allow, result.verdict);
                Assert.Equal(1, model.Calls);
            }
        }

        /// <summary>Two concurrent checks of the same content share one paid call and both succeed with the same result.</summary>
        [Fact]
        public async Task Judge_ConcurrentCalls_SameAction_CallModelOnce_AndBothSucceed()
        {
            ConscienceKit.BlockingModel model = new ConscienceKit.BlockingModel(ConscienceKit.Reply());
            ConscienceJudge judge = new ConscienceJudge(model, new ConscienceReplyParser(), new InMemoryJudgmentStore(), ConscienceKit.Owner());
            ConscienceAction action = Subject();

            Task<ConscienceResult> first = judge.Judge(action, CancellationToken.None);
            while (model.Calls == 0)
            {
                await Task.Yield();
            }

            Task<ConscienceResult> second = judge.Judge(action, CancellationToken.None);
            model.Release();
            ConscienceResult[] results = await Task.WhenAll(first, second);

            Assert.Equal(1, model.Calls);
            Assert.Equal(ConscienceVerdict.Allow, results[0].verdict);
            Assert.Same(results[0], results[1]);
        }

        /// <summary>A model failure is rethrown and nothing is stored, so the action is never allowed by accident.</summary>
        [Fact]
        public async Task Judge_ModelThrows_Rethrows_NoStoreEntry()
        {
            ConscienceKit.ThrowingModel model = new ConscienceKit.ThrowingModel();
            InMemoryJudgmentStore store = new InMemoryJudgmentStore();
            ConscienceJudge judge = new ConscienceJudge(model, new ConscienceReplyParser(), store, ConscienceKit.Owner());
            ConscienceAction action = Subject();

            await Assert.ThrowsAsync<InvalidOperationException>(() => judge.Judge(action, CancellationToken.None));

            Assert.Null(await store.Find(ConscienceKit.Owner(), ActionKey.For(action), ConscienceKit.ModelName, CancellationToken.None));
        }

        /// <summary>
        /// A judgment that fails before it yields is not kept in flight, so a transient failure costs one
        /// check: the next check of the same content calls the model again and settles.
        /// </summary>
        [Fact]
        public async Task Judge_SynchronousFailure_IsNotKeptInFlight_NextCheckCallsAgain()
        {
            ConscienceKit.FlakyModel model = new ConscienceKit.FlakyModel(ConscienceKit.Reply());
            ConscienceJudge judge = new ConscienceJudge(model, new ConscienceReplyParser(), new InMemoryJudgmentStore(), ConscienceKit.Owner());
            ConscienceAction action = Subject();

            await Assert.ThrowsAsync<InvalidOperationException>(() => judge.Judge(action, CancellationToken.None));

            ConscienceResult result = await judge.Judge(action, CancellationToken.None);

            Assert.Equal(ConscienceVerdict.Allow, result.verdict);
            Assert.Equal(2, model.Calls);
        }

        /// <summary>The prompt is the composed prompt for the action and carries the reply schema.</summary>
        [Fact]
        public async Task Judge_SendsComposedPrompt_AndSchema()
        {
            ConscienceKit.FakeStructuredModel model = new ConscienceKit.FakeStructuredModel(ConscienceKit.Reply());

            await Judge(model, new InMemoryJudgmentStore()).Judge(Subject(), CancellationToken.None);

            Assert.Single(model.Prompts);
            Assert.Contains("LoveGod", model.Prompts[0], StringComparison.Ordinal);
            Assert.Contains("Neighbor rule", model.Prompts[0], StringComparison.Ordinal);
            Assert.Equal(ConsciencePromptComposer.ReplySchema, model.Schemas[0]);
        }

        /// <summary>A result carries the Scripture of the violated facets and maps them to catalogued sins.</summary>
        [Fact]
        public async Task Judge_ViolatedFacet_CarriesVerseAndSins()
        {
            ConscienceKit.FakeStructuredModel model = new ConscienceKit.FakeStructuredModel(
                ConscienceKit.Reply(violated: new[] { CharterFacetId.IsKind }));

            ConscienceResult result = await Judge(model, new InMemoryJudgmentStore()).Judge(Subject(), CancellationToken.None);

            Assert.NotEmpty(result.Scripture);
            Assert.Equal(ConscienceCharter.Get(CharterFacetId.IsKind).Verse, result.Scripture[0]);
            for (int i = 0; i < ConscienceCharter.Get(CharterFacetId.IsKind).Sins.Count; i++)
            {
                Assert.Contains(ConscienceCharter.Get(CharterFacetId.IsKind).Sins[i], result.Sins);
            }
        }

        /// <summary>A null action is refused before the model is called.</summary>
        [Fact]
        public async Task Judge_NullAction_Throws()
        {
            ConscienceKit.FakeStructuredModel model = new ConscienceKit.FakeStructuredModel(ConscienceKit.Reply());

            await Assert.ThrowsAsync<ArgumentNullException>(() => Judge(model, new InMemoryJudgmentStore()).Judge(null!, CancellationToken.None));
            Assert.Equal(0, model.Calls);
        }
    }
}
