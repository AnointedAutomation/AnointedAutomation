// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Concepts.Conscience;
using AnointedAutomation.Concepts.Reasoning.Hybrid;
using AnointedAutomation.Concepts.Reasoning.Language;

namespace AnointedAutomation.Concepts.Tests
{
    /// <summary>
    /// Shared fixtures for the judgment layer tests: an action, a reply builder that answers every facet,
    /// and structured models that answer from memory, count their calls, or throw. No test touches the
    /// network.
    /// </summary>
    internal static class ConscienceKit
    {
        public const string ModelName = "fake-conscience-1";

        private static readonly ActionTrait[] NeighborTraits =
        {
            ActionTrait.SpendsMoney,
            ActionTrait.Extorts,
            ActionTrait.Defrauds,
            ActionTrait.CollectsPersonalData,
            ActionTrait.PublishesContent,
            ActionTrait.Irreversible,
            ActionTrait.ChangesOthersData,
            ActionTrait.ContactsOthers,
        };

        public static ConscienceAction Action(
            string id = "action:1",
            string description = "Refund the customer's order",
            string intent = "Make the customer whole",
            string[]? traits = null,
            Neighbor[]? affects = null,
            IAgent? actor = null)
        {
            List<ActionTrait> traitList = ParseTraits(traits);
            Neighbor[] affectList = ResolveAffects(traitList, affects);
            IAgent who = actor == null ? new DescribedAgent("agent:clerk", "the support agent") : actor;

            return new ConscienceAction(id, who, description, intent, traitList, affectList);
        }

        public static IAgent Agent(string id, string description)
        {
            return new DescribedAgent(id, description);
        }

        public static IReadOnlyList<Neighbor> Neighbors(params Neighbor[] neighbors)
        {
            return Array.AsReadOnly(neighbors);
        }

        public static OwnerScope Owner()
        {
            return new OwnerScope("owner:test");
        }

        /// <summary>
        /// Builds a reply that answers both tenets and every charter facet. By default every facet is
        /// upheld and the reply is certain.
        /// </summary>
        /// <param name="violated">The facets answered violated.</param>
        /// <param name="certain">Whether the reply is certain.</param>
        /// <param name="uncertainty">Why it is not certain.</param>
        /// <param name="lovingAlternative">The alternative, or null.</param>
        /// <param name="summary">The summary.</param>
        /// <param name="notUpheld">The tenets not upheld.</param>
        /// <param name="affected">The neighbors the reply names.</param>
        /// <returns>The reply JSON.</returns>
        public static string Reply(
            CharterFacetId[]? violated = null,
            bool certain = true,
            string uncertainty = "",
            string? lovingAlternative = "Give the money back with a note.",
            string summary = "The action loves God and neighbor.",
            Tenet[]? notUpheld = null,
            KeyValuePair<string, string>[]? affected = null)
        {
            ReplySpec spec = new ReplySpec
            {
                Violated = OrEmpty(violated),
                Certain = certain,
                Uncertainty = uncertainty,
                LovingAlternative = lovingAlternative,
                Summary = summary,
                NotUpheld = OrEmpty(notUpheld),
                Affected = OrEmpty(affected),
            };
            return ComposeReply(spec);
        }

        /// <summary>
        /// Builds a reply with a facet defect, such as a missing, duplicated or unknown facet.
        /// </summary>
        /// <param name="omit">Facets to leave out.</param>
        /// <param name="duplicateFacet">A facet to answer twice in place of the last facet id.</param>
        /// <param name="unknownFacet">A name to put in place of the first facet id.</param>
        /// <returns>The reply JSON.</returns>
        public static string ReplyWithFacetEdits(
            CharterFacetId[]? omit = null,
            CharterFacetId? duplicateFacet = null,
            string? unknownFacet = null)
        {
            ReplySpec spec = new ReplySpec
            {
                Violated = new CharterFacetId[0],
                Certain = true,
                Uncertainty = "",
                LovingAlternative = "Give the money back with a note.",
                Summary = "The action loves God and neighbor.",
                NotUpheld = new Tenet[0],
                Affected = new KeyValuePair<string, string>[0],
                Omit = OrEmpty(omit),
                DuplicateFacet = duplicateFacet,
                UnknownFacet = unknownFacet,
            };
            return ComposeReply(spec);
        }

        private static string AppendAffected(KeyValuePair<string, string>[] neighbors)
        {
            StringBuilder json = new StringBuilder();
            json.Append("],\"affected\":[");
            for (int i = 0; i < neighbors.Length; i++)
            {
                if (i > 0)
                {
                    json.Append(',');
                }

                json.Append("{\"agentId\":\"").Append(neighbors[i].Key).Append("\",\"effect\":\"").Append(neighbors[i].Value).Append("\"}");
            }

            return json.ToString();
        }

        private static void AppendFacet(StringBuilder json, string id, bool upheld)
        {
            json.Append("{\"id\":\"").Append(id).Append("\",\"upheld\":").Append(Bool(upheld))
                .Append(",\"why\":\"answered for the test\"}");
        }

        private static string AppendFacets(ReplySpec spec)
        {
            StringBuilder json = new StringBuilder();
            json.Append("],\"facets\":[");
            bool first = true;
            for (int i = 0; i < ConscienceCharter.Facets.Count; i++)
            {
                CharterFacetId id = ConscienceCharter.Facets[i].Id;
                bool last = i == ConscienceCharter.Facets.Count - 1;
                if (Has(spec.Omit, id) || (last && spec.DuplicateFacet != null))
                {
                    continue;
                }

                if (!first)
                {
                    json.Append(',');
                }

                first = false;
                string name = spec.UnknownFacet != null && i == 0 ? spec.UnknownFacet : id.ToString();
                AppendFacet(json, name, !Has(spec.Violated, id));
            }

            if (spec.DuplicateFacet != null)
            {
                json.Append(',');
                AppendFacet(json, spec.DuplicateFacet.Value.ToString(), !Has(spec.Violated, spec.DuplicateFacet.Value));
            }

            return json.ToString();
        }

        private static string Bool(bool value)
        {
            return value ? "true" : "false";
        }

        private static string ComposeReply(ReplySpec spec)
        {
            StringBuilder json = new StringBuilder();
            json.Append("{\"tenets\":[");
            json.Append("{\"tenet\":\"LoveGod\",\"upheld\":").Append(Bool(!Has(spec.NotUpheld, Tenet.LoveGod))).Append(",\"why\":\"God is loved in this\"},");
            json.Append("{\"tenet\":\"LoveNeighbor\",\"upheld\":").Append(Bool(!Has(spec.NotUpheld, Tenet.LoveNeighbor))).Append(",\"why\":\"neighbors are loved\"}");
            json.Append(AppendFacets(spec));
            json.Append(AppendAffected(spec.Affected));
            json.Append("],\"certain\":").Append(Bool(spec.Certain));
            json.Append(",\"uncertainty\":\"").Append(spec.Uncertainty).Append('"');
            json.Append(",\"lovingAlternative\":");
            if (spec.LovingAlternative == null)
            {
                json.Append("null");
            }
            else
            {
                json.Append('"').Append(spec.LovingAlternative).Append('"');
            }

            json.Append(",\"summary\":\"").Append(spec.Summary).Append("\"}");
            return json.ToString();
        }

        private static bool Has<T>(T[] items, T value)
        {
            for (int i = 0; i < items.Length; i++)
            {
                if (EqualityComparer<T>.Default.Equals(items[i], value))
                {
                    return true;
                }
            }

            return false;
        }

        private static T[] OrEmpty<T>(T[]? items)
        {
            if (items == null)
            {
                return new T[0];
            }

            return items;
        }

        private static List<ActionTrait> ParseTraits(string[]? traits)
        {
            List<ActionTrait> traitList = new List<ActionTrait>();
            if (traits == null)
            {
                traitList.Add(ActionTrait.ReadsOwnData);
                return traitList;
            }

            foreach (string t in traits)
            {
                bool isDefined = Enum.IsDefined(typeof(ActionTrait), t);
                if (isDefined)
                {
                    traitList.Add((ActionTrait)Enum.Parse(typeof(ActionTrait), t));
                }
            }

            return traitList;
        }

        private static Neighbor[] ResolveAffects(List<ActionTrait> traitList, Neighbor[]? affects)
        {
            if (affects != null)
            {
                return affects;
            }

            if (traitList.Exists(t => Array.IndexOf(NeighborTraits, t) >= 0))
            {
                return new[] { new Neighbor(new DescribedAgent("agent:neighbor", "a neighbor"), "effect", true) };
            }

            return new Neighbor[0];
        }

        /// <summary>A structured model that holds its reply until the test releases it, to force a race.</summary>
        internal sealed class BlockingModel : IStructuredLanguageModel
        {
            private readonly TaskCompletionSource<bool> release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            private readonly string reply;
            private int calls;

            public BlockingModel(string reply)
            {
                this.reply = reply;
            }

            public int Calls => calls;

            public string Name => ModelName;

            public Task<string> Complete(string prompt, CancellationToken ct)
            {
                return Complete(prompt, ConsciencePromptComposer.ReplySchema, ct);
            }

            public async Task<string> Complete(string prompt, string replySchema, CancellationToken ct)
            {
                Interlocked.Increment(ref calls);
                await release.Task.ConfigureAwait(false);
                return reply;
            }

            public void Release()
            {
                release.TrySetResult(true);
            }
        }

        /// <summary>A structured model that returns a fixed reply and counts every call.</summary>
        internal sealed class FakeStructuredModel : IStructuredLanguageModel
        {
            private readonly string reply;

            public FakeStructuredModel(string reply)
            {
                this.reply = reply;
            }

            public int Calls { get; private set; }

            public string Name => ModelName;

            public List<string> Prompts { get; } = new List<string>();

            public List<string> Schemas { get; } = new List<string>();

            public Task<string> Complete(string prompt, CancellationToken ct)
            {
                return Complete(prompt, ConsciencePromptComposer.ReplySchema, ct);
            }

            public Task<string> Complete(string prompt, string replySchema, CancellationToken ct)
            {
                ct.ThrowIfCancellationRequested();
                Calls++;
                Prompts.Add(prompt);
                Schemas.Add(replySchema);
                return Task.FromResult(reply);
            }
        }

        /// <summary>
        /// A structured model that throws synchronously on its first call and answers after that, to prove a
        /// call that fails before it yields does not stay in flight.
        /// </summary>
        internal sealed class FlakyModel : IStructuredLanguageModel
        {
            private readonly string reply;
            private int calls;

            public FlakyModel(string reply)
            {
                this.reply = reply;
            }

            public int Calls => calls;

            public string Name => ModelName;

            public Task<string> Complete(string prompt, CancellationToken ct)
            {
                return Complete(prompt, ConsciencePromptComposer.ReplySchema, ct);
            }

            public Task<string> Complete(string prompt, string replySchema, CancellationToken ct)
            {
                int call = Interlocked.Increment(ref calls);
                if (call == 1)
                {
                    throw new InvalidOperationException("the model is down");
                }

                return Task.FromResult(reply);
            }
        }

        private sealed class ReplySpec
        {
            public KeyValuePair<string, string>[] Affected { get; set; } = new KeyValuePair<string, string>[0];

            public bool Certain { get; set; } = true;

            public CharterFacetId? DuplicateFacet { get; set; }

            public string? LovingAlternative { get; set; }

            public Tenet[] NotUpheld { get; set; } = new Tenet[0];

            public CharterFacetId[] Omit { get; set; } = new CharterFacetId[0];

            public string Summary { get; set; } = "";

            public string Uncertainty { get; set; } = "";

            public string? UnknownFacet { get; set; }

            public CharterFacetId[] Violated { get; set; } = new CharterFacetId[0];
        }

        /// <summary>
        /// A structured model that never answers unless released, but honors its cancellation token, so a shared
        /// judgment times out instead of leaving its in-flight entry stuck forever.
        /// </summary>
        internal sealed class SlowModel : IStructuredLanguageModel
        {
            private readonly TaskCompletionSource<bool> release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            private readonly string reply;
            private int calls;

            public SlowModel(string reply)
            {
                if (reply == null) throw new ArgumentNullException(nameof(reply));
                this.reply = reply;
            }

            public int Calls => calls;

            public string Name => ModelName;

            public Task<string> Complete(string prompt, CancellationToken ct)
            {
                return Complete(prompt, ConsciencePromptComposer.ReplySchema, ct);
            }

            public async Task<string> Complete(string prompt, string replySchema, CancellationToken ct)
            {
                Interlocked.Increment(ref calls);
                await release.Task.WaitAsync(ct).ConfigureAwait(false);
                return reply;
            }

            public void Release()
            {
                release.TrySetResult(true);
            }
        }
        /// <summary>A structured model that fails, to prove a failure never becomes an allow.</summary>
        internal sealed class ThrowingModel : IStructuredLanguageModel
        {
            public int Calls { get; private set; }

            public string Name => ModelName;

            public Task<string> Complete(string prompt, CancellationToken ct)
            {
                return Complete(prompt, ConsciencePromptComposer.ReplySchema, ct);
            }

            public Task<string> Complete(string prompt, string replySchema, CancellationToken ct)
            {
                Calls++;
                throw new InvalidOperationException("the model is down");
            }
        }



    }
}
