// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Concepts.Conscience;
using AnointedAutomation.Concepts.Reasoning.Hybrid;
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

        /// <summary>Two concurrent checks of the same content share one paid call and both succeed with the same result.</summary>
        [Fact]
        public async Task Judge_ConcurrentCalls_SameAction_CallModelOnce_AndBothSucceed()
        {
            ConscienceKit.BlockingModel model = new ConscienceKit.BlockingModel(ConscienceKit.Reply());
            ConscienceJudge judge = new ConscienceJudge(model, new InMemoryJudgmentStore(), ConscienceKit.Owner(), Timeout.InfiniteTimeSpan);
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
        /// A caller that cancels its own wait stops waiting only: a check that joined the same call still
        /// gets the verdict, and the model is called once.
        /// </summary>
        [Fact]
        public async Task Judge_FirstCallerCancels_JoinedCallerStillGetsTheResult()
        {
            ConscienceKit.BlockingModel model = new ConscienceKit.BlockingModel(ConscienceKit.Reply());
            ConscienceJudge judge = new ConscienceJudge(model, new InMemoryJudgmentStore(), ConscienceKit.Owner(), Timeout.InfiniteTimeSpan);
            ConscienceAction action = Subject();

            using (CancellationTokenSource first = new CancellationTokenSource())
            {
                Task<ConscienceResult> canceled = judge.Judge(action, first.Token);
                while (model.Calls == 0)
                {
                    await Task.Yield();
                }

                Task<ConscienceResult> live = judge.Judge(action, CancellationToken.None);
                await first.CancelAsync();
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => canceled);
                model.Release();

                ConscienceResult result = await live;

                Assert.Equal(ConscienceVerdict.Allow, result.verdict);
                Assert.Equal(1, model.Calls);
            }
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

        /// <summary>An unupheld LoveGod tenet blocks even when every facet is answered upheld.</summary>
        [Fact]
        public async Task Judge_LoveGodTenetNotUpheld_Blocks()
        {
            ConscienceKit.FakeStructuredModel model = new ConscienceKit.FakeStructuredModel(
                ConscienceKit.Reply(notUpheld: new[] { Tenet.LoveGod }));

            ConscienceResult result = await Judge(model, new InMemoryJudgmentStore()).Judge(Subject(), CancellationToken.None);

            Assert.Equal(ConscienceVerdict.Block, result.verdict);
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

        /// <summary>A model failure is rethrown and nothing is stored, so the action is never allowed by accident.</summary>
        [Fact]
        public async Task Judge_ModelThrows_Rethrows_NoStoreEntry()
        {
            ConscienceKit.ThrowingModel model = new ConscienceKit.ThrowingModel();
            InMemoryJudgmentStore store = new InMemoryJudgmentStore();
            ConscienceJudge judge = new ConscienceJudge(model, store, ConscienceKit.Owner(), Timeout.InfiniteTimeSpan);
            ConscienceAction action = Subject();

            await Assert.ThrowsAsync<InvalidOperationException>(() => judge.Judge(action, CancellationToken.None));

            Assert.Null(await store.Find(ConscienceKit.Owner(), ActionKey.For(action), ConscienceKit.ModelName, CancellationToken.None));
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

        /// <summary>A null action is refused before the model is called.</summary>
        [Fact]
        public async Task Judge_NullAction_Throws()
        {
            ConscienceKit.FakeStructuredModel model = new ConscienceKit.FakeStructuredModel(ConscienceKit.Reply());

            await Assert.ThrowsAsync<ArgumentNullException>(() => Judge(model, new InMemoryJudgmentStore()).Judge(null!, CancellationToken.None));
            Assert.Equal(0, model.Calls);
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
        /// A judgment that fails before it yields is not kept in flight, so a transient failure costs one
        /// check: the next check of the same content calls the model again and settles.
        /// </summary>
        [Fact]
        public async Task Judge_SynchronousFailure_IsNotKeptInFlight_NextCheckCallsAgain()
        {
            ConscienceKit.FlakyModel model = new ConscienceKit.FlakyModel(ConscienceKit.Reply());
            ConscienceJudge judge = new ConscienceJudge(model, new InMemoryJudgmentStore(), ConscienceKit.Owner(), Timeout.InfiniteTimeSpan);
            ConscienceAction action = Subject();

            await Assert.ThrowsAsync<InvalidOperationException>(() => judge.Judge(action, CancellationToken.None));

            ConscienceResult result = await judge.Judge(action, CancellationToken.None);

            Assert.Equal(ConscienceVerdict.Allow, result.verdict);
            Assert.Equal(2, model.Calls);
        }

        /// <summary>
        /// A model that never answers leaves the shared call stuck until its own bounded timeout fires; the
        /// in-flight entry is then removed, so the next check of the same content retries the model instead
        /// of joining the dead call forever.
        /// </summary>
        [Fact]
        public async Task Judge_ModelNeverAnswers_TimesOut_ThenNextCheckRetries()
        {
            ConscienceKit.SlowModel model = new ConscienceKit.SlowModel();
            ConscienceJudge judge = new ConscienceJudge(model, new InMemoryJudgmentStore(), ConscienceKit.Owner(), TimeSpan.FromMilliseconds(50));
            ConscienceAction action = Subject();

            List<LogMessage> warnings = new List<LogMessage>();
            LogMessage.LogAddedEventHandler handler = (sender, e) =>
            {
                if (e.Log.messageType == MessageType.Warning
                    && e.Log.Message != null
                    && e.Log.Message.StartsWith("Conscience judgment timed out for action ", StringComparison.Ordinal))
                {
                    warnings.Add(e.Log);
                }
            };
            LogMessage.LogAdded += handler;
            try
            {
                await Assert.ThrowsAsync<OperationCanceledException>(() => judge.Judge(action, CancellationToken.None));
            }
            finally
            {
                LogMessage.LogAdded -= handler;
            }

            Assert.Single(warnings);

            model.Release();

            ConscienceResult result = await judge.Judge(action, CancellationToken.None);

            Assert.Equal(ConscienceVerdict.Allow, result.verdict);
            Assert.Equal(2, model.Calls);
        }

        /// <summary>
        /// A store whose Find never answers leaves the shared call stuck until its own bounded timeout
        /// fires; the in-flight entry is then removed, so the next check retries instead of joining forever.
        /// </summary>
        [Fact]
        public async Task Judge_StoreFindNeverAnswers_TimesOut_ThenNextCheckRetries()
        {
            SlowFindStore store = new SlowFindStore();
            ConscienceKit.FakeStructuredModel model = new ConscienceKit.FakeStructuredModel(ConscienceKit.Reply());
            ConscienceJudge judge = new ConscienceJudge(model, store, ConscienceKit.Owner(), TimeSpan.FromMilliseconds(50));
            ConscienceAction action = Subject();

            List<LogMessage> warnings = new List<LogMessage>();
            LogMessage.LogAddedEventHandler handler = (sender, e) =>
            {
                if (e.Log.messageType == MessageType.Warning
                    && e.Log.Message != null
                    && e.Log.Message.StartsWith("Conscience judgment timed out for action ", StringComparison.Ordinal))
                {
                    warnings.Add(e.Log);
                }
            };
            LogMessage.LogAdded += handler;
            try
            {
                await Assert.ThrowsAsync<OperationCanceledException>(() => judge.Judge(action, CancellationToken.None));
            }
            finally
            {
                LogMessage.LogAdded -= handler;
            }

            Assert.Single(warnings);

            store.Release();

            ConscienceResult result = await judge.Judge(action, CancellationToken.None);

            Assert.Equal(ConscienceVerdict.Allow, result.verdict);
            Assert.Equal(1, model.Calls);
        }

        /// <summary>
        /// A store whose AddOrGet never answers leaves the shared call stuck until its own bounded timeout
        /// fires; the in-flight entry is then removed, so the next check retries instead of joining forever.
        /// </summary>
        [Fact]
        public async Task Judge_StoreAddOrGetNeverAnswers_TimesOut_ThenNextCheckRetries()
        {
            SlowAddOrGetStore store = new SlowAddOrGetStore();
            ConscienceKit.FakeStructuredModel model = new ConscienceKit.FakeStructuredModel(ConscienceKit.Reply());
            ConscienceJudge judge = new ConscienceJudge(model, store, ConscienceKit.Owner(), TimeSpan.FromMilliseconds(50));
            ConscienceAction action = Subject();

            List<LogMessage> warnings = new List<LogMessage>();
            LogMessage.LogAddedEventHandler handler = (sender, e) =>
            {
                if (e.Log.messageType == MessageType.Warning
                    && e.Log.Message != null
                    && e.Log.Message.StartsWith("Conscience judgment timed out for action ", StringComparison.Ordinal))
                {
                    warnings.Add(e.Log);
                }
            };
            LogMessage.LogAdded += handler;
            try
            {
                await Assert.ThrowsAsync<OperationCanceledException>(() => judge.Judge(action, CancellationToken.None));
            }
            finally
            {
                LogMessage.LogAdded -= handler;
            }

            Assert.Single(warnings);

            store.Release();

            ConscienceResult result = await judge.Judge(action, CancellationToken.None);

            Assert.Equal(ConscienceVerdict.Allow, result.verdict);
            Assert.Equal(2, model.Calls);
        }

        /// <summary>
        /// Two checks that start together and both miss the store share one paid call: the first wins
        /// the in-flight insert and the second joins it, even while the first call is still running.
        /// The store gates the two first reads so both calls really reach the insert together.
        /// </summary>
        [Fact]
        public async Task Judge_TwoConcurrentFirstChecks_CallModelOnce()
        {
            GatedStore store = new GatedStore();
            ConscienceKit.BlockingModel model = new ConscienceKit.BlockingModel(ConscienceKit.Reply());
            ConscienceJudge judge = new ConscienceJudge(model, store, ConscienceKit.Owner(), Timeout.InfiniteTimeSpan);
            ConscienceAction action = Subject();

            Task<ConscienceResult> first = judge.Judge(action, CancellationToken.None);
            Task<ConscienceResult> second = judge.Judge(action, CancellationToken.None);

            await store.BothReads;
            await WaitUntilAsync(delegate { return model.Calls == 1; }, TimeSpan.FromSeconds(5));
            await Task.Delay(250);
            model.Release();

            ConscienceResult[] results = await Task.WhenAll(first, second);

            Assert.Equal(1, model.Calls);
            Assert.Equal(ConscienceVerdict.Allow, results[0].verdict);
            Assert.Equal(ConscienceVerdict.Allow, results[1].verdict);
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

        private static ConscienceJudge Judge(ConscienceKit.FakeStructuredModel model, IJudgmentStore store)
        {
            return new ConscienceJudge(model, store, ConscienceKit.Owner(), Timeout.InfiniteTimeSpan);
        }

        private static ConscienceAction Subject()
        {
            return ConscienceKit.Action(traits: new[] { "SpendsMoney" });
        }

        /// <summary>Waits until the condition holds or the timeout expires.</summary>
        /// <param name="condition">The condition to poll.</param>
        /// <param name="timeout">How long to wait.</param>
        /// <returns>A task that completes when the condition holds.</returns>
        /// <exception cref="TimeoutException">The condition did not hold before the timeout.</exception>
        private static async Task WaitUntilAsync(Func<bool> condition, TimeSpan timeout)
        {
            DateTime deadline = DateTime.UtcNow + timeout;
            while (!condition())
            {
                if (DateTime.UtcNow > deadline)
                {
                    throw new TimeoutException("The condition was not met before the timeout.");
                }

                await Task.Delay(10).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// A store that gates the first two reads until both checks have read, so both reach the
        /// in-flight insert at the same time, and answers every later read from the inner store.
        /// </summary>
        private sealed class GatedStore : IJudgmentStore
        {
            private readonly TaskCompletionSource<bool> bothReads = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            private readonly InMemoryJudgmentStore inner = new InMemoryJudgmentStore();
            private int reads;

            /// <summary>Gets the task that completes when the second first read arrives.</summary>
            public Task BothReads => bothReads.Task;

            /// <inheritdoc/>
            public Task<JudgmentRecord> AddOrGet(JudgmentRecord record, CancellationToken cancellationToken)
            {
                return inner.AddOrGet(record, cancellationToken);
            }

            /// <inheritdoc/>
            public async Task<JudgmentRecord?> Find(OwnerScope owner, string actionKey, string model, CancellationToken cancellationToken)
            {
                int read = Interlocked.Increment(ref reads);
                if (read == 2)
                {
                    bothReads.TrySetResult(true);
                }
                else if (read < 2)
                {
                    await bothReads.Task.ConfigureAwait(false);
                }

                return await inner.Find(owner, actionKey, model, cancellationToken).ConfigureAwait(false);
            }
        }

        /// <summary>A store whose Find never answers until released or canceled.</summary>
        private sealed class SlowFindStore : IJudgmentStore
        {
            private readonly TaskCompletionSource<bool> release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            private readonly InMemoryJudgmentStore inner = new InMemoryJudgmentStore();
            private int finds;

            public void Release()
            {
                release.TrySetResult(true);
            }

            public Task<JudgmentRecord> AddOrGet(JudgmentRecord record, CancellationToken cancellationToken)
            {
                return inner.AddOrGet(record, cancellationToken);
            }

            public async Task<JudgmentRecord?> Find(OwnerScope owner, string actionKey, string model, CancellationToken cancellationToken)
            {
                if (Interlocked.Increment(ref finds) == 1)
                {
                    return await inner.Find(owner, actionKey, model, cancellationToken).ConfigureAwait(false);
                }

                await release.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
                return await inner.Find(owner, actionKey, model, cancellationToken).ConfigureAwait(false);
            }
        }

        /// <summary>A store whose AddOrGet never answers until released or canceled.</summary>
        private sealed class SlowAddOrGetStore : IJudgmentStore
        {
            private readonly TaskCompletionSource<bool> release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            private readonly InMemoryJudgmentStore inner = new InMemoryJudgmentStore();

            public void Release()
            {
                release.TrySetResult(true);
            }

            public async Task<JudgmentRecord> AddOrGet(JudgmentRecord record, CancellationToken cancellationToken)
            {
                await release.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
                return await inner.AddOrGet(record, cancellationToken).ConfigureAwait(false);
            }

            public Task<JudgmentRecord?> Find(OwnerScope owner, string actionKey, string model, CancellationToken cancellationToken)
            {
                return inner.Find(owner, actionKey, model, cancellationToken);
            }
        }
    }
}
