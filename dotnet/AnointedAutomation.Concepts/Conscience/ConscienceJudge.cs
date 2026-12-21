// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Concepts.Reasoning.Hybrid;
using AnointedAutomation.Concepts.Reasoning.Language;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Concepts.Conscience
{
    /// <summary>
    /// The judgment layer: for an action the deterministic gate cannot settle, it makes ONE structured
    /// language-model call that reports whether the two tenets and every charter facet are upheld, then
    /// decides the verdict in deterministic code. Uncertainty escalates to the owner and never allows; a
    /// violated LoveGod facet blocks before any LoveNeighbor facet is weighed. The answer is stored per
    /// owner, action content and model, so the same action never costs a second paid call, and it is
    /// never promoted into <see cref="Reasoning.CanonFacts"/>.
    /// </summary>
    public sealed class ConscienceJudge
    {
        private readonly TimeSpan judgmentTimeout;
        private readonly ConcurrentDictionary<string, Lazy<Task<ConscienceResult>>> inFlight;
        /// <summary>The structured language model the judge calls once per action.</summary>
        private readonly IStructuredLanguageModel model;
        private readonly OwnerScope owner;
        private readonly IJudgmentStore store;

        /// <summary>
        /// Initializes a new instance of the <see cref="ConscienceJudge"/> class.
        /// </summary>
        /// <param name="model">The structured language model; not null.</param>
        /// <param name="store">Where judgments are kept; not null.</param>
        /// <param name="owner">The owner judgments are private to; not null.</param>
        /// <param name="judgmentTimeout">The bounded time the shared judgment may spend on <see cref="IJudgmentStore.Find"/>, <see cref="IStructuredLanguageModel.Complete"/> and <see cref="IJudgmentStore.AddOrGet"/> before it gives up and leaves the in-flight map; must be positive, or Timeout.InfiniteTimeSpan for no limit.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="judgmentTimeout"/> is not positive and not <see cref="Timeout.InfiniteTimeSpan"/>.</exception>
        public ConscienceJudge(IStructuredLanguageModel model, IJudgmentStore store, OwnerScope owner, TimeSpan judgmentTimeout)
        {
            if (model == null)
            {
                throw new ArgumentNullException(nameof(model));
            }

            if (store == null)
            {
                throw new ArgumentNullException(nameof(store));
            }

            if (owner == null)
            {
                throw new ArgumentNullException(nameof(owner));
            }

            if (judgmentTimeout != Timeout.InfiniteTimeSpan && judgmentTimeout <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(judgmentTimeout), judgmentTimeout, "The judgment timeout must be positive, or Timeout.InfiniteTimeSpan for no limit.");
            }

            this.model = model;
            this.store = store;
            this.owner = owner;
            this.judgmentTimeout = judgmentTimeout;
            inFlight = new ConcurrentDictionary<string, Lazy<Task<ConscienceResult>>>(StringComparer.Ordinal);
        }

        /// <summary>Gets the model name recorded with each judgment.</summary>
        public string ModelName => model.Name;

        /// <summary>
        /// Judges an action. A stored judgment for the same owner, action content and model answers
        /// without a model call; otherwise one structured call is made, parsed, decided, stored and
        /// returned. Concurrent checks of the same content share one in-flight call, and the store keeps
        /// the first answer, so a race never pays twice and never fails a valid check. Every caller gets
        /// the result rebuilt around its own action, and every Block or Escalate is logged for it, also
        /// when the answer came from the store or a shared call. A model or parse failure is logged and
        /// rethrown, and never becomes an allow.
        /// </summary>
        /// <param name="action">The action to judge; not null.</param>
        /// <param name="ct">Cancels this caller's wait; the shared call keeps running and is stored.</param>
        /// <returns>The result.</returns>
        /// <exception cref="ArgumentNullException">The action is null.</exception>
        /// <exception cref="InterpretationRejectedException">The model reply is not a valid judgment reply.</exception>
        public async Task<ConscienceResult> Judge(ConscienceAction action, CancellationToken ct)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            ConscienceResult settled = await Resolve(action, ct).ConfigureAwait(false);
            ConscienceResult result;
            if (!string.Equals(settled.ActionId, action.Id, StringComparison.Ordinal))
            {
                result = new ConscienceResult(
                    action.Id,
                    settled.verdict,
                    settled.source,
                    (settled.Upheld, settled.Violated),
                    (settled.Sins, settled.Scripture),
                    settled.Affected,
                    (settled.Reason, settled.LovingAlternative));
            }
            else
            {
                result = settled;
            }

            if (result.verdict != ConscienceVerdict.Allow)
            {
                LogMessage.Warning($"Conscience {result.verdict} action {action.Id} by {action.Actor.Id}: {result.Reason}");
            }

            return result;
        }

        /// <summary>
        /// Adds a Scripture reference once, keeping the first position.
        /// </summary>
        /// <param name="list">The list.</param>
        /// <param name="reference">The reference.</param>
        private static void AddOnce(List<ScriptureReference> list, ScriptureReference reference)
        {
            if (!list.Contains(reference))
            {
                list.Add(reference);
            }
        }

        /// <summary>
        /// Compares two facets by tenet, then by id.
        /// </summary>
        /// <param name="left">The left facet.</param>
        /// <param name="right">The right facet.</param>
        /// <returns>A negative, zero or positive number.</returns>
        private static int CompareFacets(CharterFacetId left, CharterFacetId right)
        {
            int byTenet = ((int)ConscienceCharter.Get(left).Tenet).CompareTo((int)ConscienceCharter.Get(right).Tenet);
            if (byTenet != 0)
            {
                return byTenet;
            }

            return ((uint)left).CompareTo((uint)right);
        }

        /// <summary>
        /// Turns the parsed facts into a verdict, in the fixed order: not certain escalates; a violated
        /// LoveGod facet or an unupheld LoveGod tenet blocks; a violated LoveNeighbor facet or an unupheld
        /// LoveNeighbor tenet blocks; otherwise the action is allowed.
        /// </summary>
        /// <param name="action">The action judged.</param>
        /// <param name="reply">The parsed reply.</param>
        /// <returns>The result.</returns>
        private static ConscienceResult Decide(ConscienceAction action, JudgmentReply reply)
        {
            (bool loveGod, bool loveNeighbor) = ViolatedTenets(reply);
            ConscienceVerdict verdict = DecideVerdict(reply, loveGod, loveNeighbor, out string reason);
            List<CharterFacetId> violated = Ordered(reply.Violated);
            List<CharterFacetId> upheld = Ordered(reply.Upheld);
            List<ScriptureReference> scripture = ScriptureFor(violated, upheld);
            List<SinId> sins = SinsFor(violated);
            string? alternative = verdict == ConscienceVerdict.Block ? reply.LovingAlternative : null;
            return new ConscienceResult(
                action.Id,
                verdict,
                ConscienceSource.Judgment,
                (upheld.AsReadOnly(), violated.AsReadOnly()),
                (sins.AsReadOnly(), scripture.AsReadOnly()),
                action.Affects,
                (reason, alternative));
        }

        private static ConscienceVerdict DecideVerdict(
            JudgmentReply reply,
            bool loveGod,
            bool loveNeighbor,
            out string reason)
        {
            if (!reply.Certain)
            {
                reason = "Uncertain: " + reply.Uncertainty;
                return ConscienceVerdict.Escalate;
            }

            reason = reply.Summary;
            return loveGod || loveNeighbor ? ConscienceVerdict.Block : ConscienceVerdict.Allow;
        }

        /// <summary>
        /// Returns the in-flight call for the content, starting one only for the caller that wins the
        /// insert. The value is a Lazy so the factory never starts the paid call; only the first caller
        /// to reach it starts the shared task, and every other caller joins that same task.
        /// </summary>
        /// <param name="cacheKey">The in-flight key.</param>
        /// <param name="action">The action the winning call judges.</param>
        /// <param name="actionKey">The action key.</param>
        /// <returns>The shared call, already stored or newly created.</returns>
        private Lazy<Task<ConscienceResult>> InFlight(string cacheKey, ConscienceAction action, string actionKey)
        {
            Lazy<Task<ConscienceResult>>? found;
            while (true)
            {
                if (inFlight.TryGetValue(cacheKey, out found))
                {
                    return found;
                }

                Lazy<Task<ConscienceResult>> created = new Lazy<Task<ConscienceResult>>(
                    () => JudgeOnce(action, actionKey),
                    LazyThreadSafetyMode.ExecutionAndPublication);
                if (inFlight.TryAdd(cacheKey, created))
                {
                    return created;
                }
            }
        }

        /// <summary>
        /// Makes the one paid judgment for an action content when no other check is making it. It reads the
        /// store once more (another judge may have stored the answer after the first miss), then composes,
        /// calls, parses and decides, and keeps whichever record the store holds first. The shared call runs
        /// with its own bounded timeout so a model that never answers cannot leave the in-flight entry stuck
        /// forever; when the timeout fires the shared task faults, <see cref="Leave"/> removes this exact
        /// entry, and the next check retries. It does not take a caller's token, because other checks may
        /// have joined it.
        /// </summary>
        /// <param name="action">The action to judge.</param>
        /// <param name="actionKey">The action key.</param>
        /// <returns>The result.</returns>
        private async Task<ConscienceResult> JudgeOnce(ConscienceAction action, string actionKey)
        {
            using CancellationTokenSource judgmentTimeoutSource = new CancellationTokenSource(judgmentTimeout);
            CancellationToken judgmentToken = judgmentTimeoutSource.Token;
            try
            {
                JudgmentRecord? stored = await store.Find(owner, actionKey, model.Name, judgmentToken).ConfigureAwait(false);
                if (stored != null)
                {
                    return stored.Result;
                }

                ComposedPrompt prompt = ConsciencePromptComposer.Compose(action);
                string reply = await model.Complete(prompt.Text, ConsciencePromptComposer.ReplySchema, judgmentToken).ConfigureAwait(false);
                JudgmentReply parsed = ConscienceReplyParser.Parse(reply, action, model.Name);

                ConscienceResult result = Decide(action, parsed);
                JudgmentRecord record = new JudgmentRecord(owner, actionKey, model.Name, reply, result, DateTimeOffset.UtcNow);
                JudgmentRecord kept = await store.AddOrGet(record, judgmentToken).ConfigureAwait(false);
                return kept.Result;
            }
            catch (OperationCanceledException exception) when (judgmentTimeoutSource.IsCancellationRequested)
            {
                LogMessage.Warning($"Conscience judgment timed out for action {action.Id} model {model.Name} after {judgmentTimeout}");
                throw new OperationCanceledException(exception.Message, exception, judgmentToken);
            }
            catch (Exception exception)
            {
                LogMessage.Error($"Conscience judgment failed for action {action.Id} model {model.Name}", exception);
                throw;
            }
        }

        /// <summary>
        /// Removes the in-flight entry when the shared call finishes. The removal is attached to the
        /// task and not run inside it, because a call that never yields would leave the map before
        /// <c>TryAdd</c> stored it, and the finished task would then stay for good and be answered to
        /// every later check. It removes only this exact entry, so it never removes a newer one for the
        /// same content.
        /// </summary>
        /// <param name="cacheKey">The in-flight key.</param>
        /// <param name="lazy">The shared call, including the task that finishes it.</param>
        private void Leave(string cacheKey, Lazy<Task<ConscienceResult>> lazy)
        {
            KeyValuePair<string, Lazy<Task<ConscienceResult>>> entry = new KeyValuePair<string, Lazy<Task<ConscienceResult>>>(cacheKey, lazy);
            lazy.Value.ContinueWith(
                delegate (Task finished) { inFlight.TryRemove(entry); },
                CancellationToken.None,
                TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default);
        }

        /// <summary>
        /// Orders facets the way the charter weighs them: the LoveGod facets first, then the LoveNeighbor
        /// facets, each by id (verse 13 puts love first, and God comes first).
        /// </summary>
        /// <param name="ids">The facets.</param>
        /// <returns>The ordered facets.</returns>
        private static List<CharterFacetId> Ordered(IReadOnlyList<CharterFacetId> ids)
        {
            List<CharterFacetId> ordered = new List<CharterFacetId>();
            for (int i = 0; i < ids.Count; i++)
            {
                ordered.Add(ids[i]);
            }

            ordered.Sort(CompareFacets);
            return ordered;
        }

        /// <summary>
        /// Finds the judgment for the action content: from the store, from a call already in flight for the
        /// same content, or from a new call. The wait uses the caller's token, so one caller cancelling
        /// never cancels the call that the other callers joined. A started call leaves the in-flight map
        /// when it finishes, whether it answers or fails, so a failure costs one check and not all of them.
        /// </summary>
        /// <param name="action">The action to judge.</param>
        /// <param name="ct">Cancels this caller's wait.</param>
        /// <returns>The result.</returns>
        private async Task<ConscienceResult> Resolve(ConscienceAction action, CancellationToken ct)
        {
            string actionKey = ActionKey.For(action);
            JudgmentRecord? stored = await store.Find(owner, actionKey, model.Name, ct).ConfigureAwait(false);
            if (stored != null)
            {
                return stored.Result;
            }

            string cacheKey = owner.OwnerId + "|" + actionKey + "|" + model.Name;
            Lazy<Task<ConscienceResult>> lazy = InFlight(cacheKey, action, actionKey);
            Task<ConscienceResult> shared;
            try
            {
                shared = lazy.Value;
            }
            catch (Exception exception)
            {
                LogMessage.Error($"Conscience judgment failed for action {action.Id} model {model.Name}", exception);
                inFlight.TryRemove(new KeyValuePair<string, Lazy<Task<ConscienceResult>>>(cacheKey, lazy));
                throw;
            }

            Leave(cacheKey, lazy);

            return await shared.WaitAsync(ct).ConfigureAwait(false);
        }

        private static List<ScriptureReference> ScriptureFor(
            List<CharterFacetId> violated,
            List<CharterFacetId> upheld)
        {
            List<ScriptureReference> scripture = new List<ScriptureReference>();
            for (int i = 0; i < violated.Count; i++)
            {
                AddOnce(scripture, ConscienceCharter.Get(violated[i]).Verse);
            }

            for (int i = 0; i < upheld.Count; i++)
            {
                AddOnce(scripture, ConscienceCharter.Get(upheld[i]).Verse);
            }

            return scripture;
        }

        private static List<SinId> SinsFor(List<CharterFacetId> violated)
        {
            List<SinId> sins = new List<SinId>();
            for (int i = 0; i < violated.Count; i++)
            {
                IReadOnlyList<SinId> mapped = ConscienceCharter.Get(violated[i]).Sins;
                for (int j = 0; j < mapped.Count; j++)
                {
                    if (!sins.Contains(mapped[j]))
                    {
                        sins.Add(mapped[j]);
                    }
                }
            }

            return sins;
        }

        /// <summary>
        /// Reads whether a tenet is upheld; a missing tenet is not upheld.
        /// </summary>
        /// <param name="reply">The parsed reply.</param>
        /// <param name="tenet">The tenet.</param>
        /// <returns>True when the reply upholds it.</returns>
        private static bool Upheld(JudgmentReply reply, Tenet tenet)
        {
            bool upheld;
            if (reply.Tenets.TryGetValue(tenet, out upheld))
            {
                return upheld;
            }

            return false;
        }

        private static (bool LoveGod, bool LoveNeighbor) ViolatedTenets(JudgmentReply reply)
        {
            bool loveGod = !Upheld(reply, Tenet.LoveGod);
            bool loveNeighbor = !Upheld(reply, Tenet.LoveNeighbor);
            for (int i = 0; i < reply.Violated.Count; i++)
            {
                Tenet tenet = ConscienceCharter.Get(reply.Violated[i]).Tenet;
                if (tenet == Tenet.LoveGod)
                {
                    loveGod = true;
                }
                else
                {
                    loveNeighbor = true;
                }
            }

            return (loveGod, loveNeighbor);
        }
    }
}
