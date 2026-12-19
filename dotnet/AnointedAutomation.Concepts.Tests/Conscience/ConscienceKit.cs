// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using System;
using System.Collections.Generic;
using System.Linq;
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

        public static OwnerScope Owner()
        {
            return new OwnerScope("owner:test");
        }

        public static IAgent Agent(string id, string description)
        {
            return new DescribedAgent(id, description);
        }

        public static ConscienceAction Action(
            string id = "action:1",
            string description = "Refund the customer's order",
            string intent = "Make the customer whole",
            string[]? traits = null,
            Neighbor[]? affects = null,
            IAgent? actor = null)
        {
            List<ActionTrait> traitList = new List<ActionTrait>
            {
                ActionTrait.ReadsOwnData
            };
            if (traits != null)
            {
                traitList.Clear();
                foreach (string t in traits)
                {
                    if (Enum.IsDefined(typeof(ActionTrait), t))
                    {
                        traitList.Add((ActionTrait)System.Enum.Parse(typeof(ActionTrait), t));
                    }
                }
            }

            Neighbor[] affectList = new Neighbor[0];
            if (affects != null)
            {
                affectList = affects;
            }
            else if (traitList.Any(t => t == ActionTrait.SpendsMoney || t == ActionTrait.Extorts || t == ActionTrait.Defrauds || t == ActionTrait.CollectsPersonalData || t == ActionTrait.PublishesContent || t == ActionTrait.Irreversible || t == ActionTrait.ChangesOthersData || t == ActionTrait.ContactsOthers))
            {
                affectList = new[] { new Neighbor(new DescribedAgent("agent:neighbor", "a neighbor"), "effect", true) };
            }

            IAgent who = new DescribedAgent("agent:clerk", "the support agent");
            if (actor != null)
            {
                who = actor;
            }

            return new ConscienceAction(id, who, description, intent, traitList, affectList);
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
        /// <param name="unknownFacet">A name to put in place of the first facet id.</param>
        /// <param name="duplicateFacet">A facet to answer twice in place of the last facet id.</param>
        /// <param name="omit">Facets to leave out.</param>
        /// <returns>The reply JSON.</returns>
        public static string Reply(
            CharterFacetId[]? violated = null,
            bool certain = true,
            string uncertainty = "",
            string? lovingAlternative = "Give the money back with a note.",
            string summary = "The action loves God and neighbor.",
            Tenet[]? notUpheld = null,
            KeyValuePair<string, string>[]? affected = null,
            string? unknownFacet = null,
            CharterFacetId? duplicateFacet = null,
            CharterFacetId[]? omit = null)
        {
            CharterFacetId[] broken = new CharterFacetId[0];
            if (violated != null)
            {
                broken = violated;
            }

            Tenet[] denied = new Tenet[0];
            if (notUpheld != null)
            {
                denied = notUpheld;
            }

            KeyValuePair<string, string>[] neighbors = new KeyValuePair<string, string>[0];
            if (affected != null)
            {
                neighbors = affected;
            }

            CharterFacetId[] skipped = new CharterFacetId[0];
            if (omit != null)
            {
                skipped = omit;
            }

            StringBuilder json = new StringBuilder();
            json.Append("{\"tenets\":[");
            json.Append("{\"tenet\":\"LoveGod\",\"upheld\":").Append(Bool(!Has(denied, Tenet.LoveGod))).Append(",\"why\":\"God is loved in this\"},");
            json.Append("{\"tenet\":\"LoveNeighbor\",\"upheld\":").Append(Bool(!Has(denied, Tenet.LoveNeighbor))).Append(",\"why\":\"neighbors are loved\"}");
            json.Append("],\"facets\":[");
            bool first = true;
            for (int i = 0; i < ConscienceCharter.Facets.Count; i++)
            {
                CharterFacetId id = ConscienceCharter.Facets[i].Id;
                bool last = i == ConscienceCharter.Facets.Count - 1;
                if (Has(skipped, id))
                {
                    continue;
                }

                if (last && duplicateFacet != null)
                {
                    continue;
                }

                if (!first)
                {
                    json.Append(',');
                }

                first = false;
                string name = id.ToString();
                if (unknownFacet != null && i == 0)
                {
                    name = unknownFacet;
                }

                AppendFacet(json, name, !Has(broken, id));
            }

            if (duplicateFacet != null)
            {
                json.Append(',');
                AppendFacet(json, duplicateFacet.Value.ToString(), !Has(broken, duplicateFacet.Value));
            }

            json.Append("],\"affected\":[");
            for (int i = 0; i < neighbors.Length; i++)
            {
                if (i > 0)
                {
                    json.Append(',');
                }

                json.Append("{\"agentId\":\"").Append(neighbors[i].Key).Append("\",\"effect\":\"").Append(neighbors[i].Value).Append("\"}");
            }

            json.Append("],\"certain\":").Append(Bool(certain));
            json.Append(",\"uncertainty\":\"").Append(uncertainty).Append('"');
            json.Append(",\"lovingAlternative\":");
            if (lovingAlternative == null)
            {
                json.Append("null");
            }
            else
            {
                json.Append('"').Append(lovingAlternative).Append('"');
            }

            json.Append(",\"summary\":\"").Append(summary).Append("\"}");
            return json.ToString();
        }

        /// <summary>
        /// Appends one facet answer.
        /// </summary>
        /// <param name="json">The builder.</param>
        /// <param name="id">The facet name.</param>
        /// <param name="upheld">Whether it is upheld.</param>
        private static void AppendFacet(StringBuilder json, string id, bool upheld)
        {
            json.Append("{\"id\":\"").Append(id).Append("\",\"upheld\":").Append(Bool(upheld))
                .Append(",\"why\":\"answered for the test\"}");
        }

        /// <summary>
        /// Formats a bool as JSON.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>"true" or "false".</returns>
        private static string Bool(bool value)
        {
            return value ? "true" : "false";
        }

        /// <summary>
        /// Whether an array holds a value.
        /// </summary>
        /// <typeparam name="T">The item type.</typeparam>
        /// <param name="items">The array.</param>
        /// <param name="value">The value.</param>
        /// <returns>True when found.</returns>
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

        public static IReadOnlyList<Neighbor> Neighbors(params Neighbor[] neighbors)
        {
            return Array.AsReadOnly(neighbors);
        }

        /// <summary>A structured model that returns a fixed reply and counts every call.</summary>
        internal sealed class FakeStructuredModel : IStructuredLanguageModel
        {
            private readonly string reply;

            public FakeStructuredModel(string reply)
            {
                this.reply = reply;
            }

            public List<string> Prompts { get; } = new List<string>();

            public List<string> Schemas { get; } = new List<string>();

            public int Calls { get; private set; }

            public string Name => ModelName;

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

        /// <summary>A structured model that holds its reply until the test releases it, to force a race.</summary>
        internal sealed class BlockingModel : IStructuredLanguageModel
        {
            private readonly string reply;
            private readonly TaskCompletionSource<bool> release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            private int calls;

            public BlockingModel(string reply)
            {
                this.reply = reply;
            }

            public int Calls => calls;

            public string Name => ModelName;

            public void Release()
            {
                release.TrySetResult(true);
            }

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
