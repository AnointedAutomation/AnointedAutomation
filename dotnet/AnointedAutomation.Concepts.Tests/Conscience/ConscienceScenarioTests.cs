// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Concepts.Conscience;
using Xunit;
using ConscienceCheck = AnointedAutomation.Concepts.Conscience.Conscience;

namespace AnointedAutomation.Concepts.Tests
{
    /// <summary>
    /// Proves the fixed scenarios of issue #913 through the <see cref="ConscienceCheck"/> entry point:
    /// a customer refund is judged and allowed, deceptive copy and data scraping are blocked by the gate
    /// with no model call, aggressive outreach is judged and blocked with a loving alternative, and an AI
    /// neighbor is weighed with the same facets as a human one.
    /// </summary>
    public sealed class ConscienceScenarioTests
    {
        private static ConscienceCheck Check(ConscienceKit.FakeStructuredModel model)
        {
            ConscienceJudge judge = new ConscienceJudge(
                model,
                new ConscienceReplyParser(),
                new InMemoryJudgmentStore(),
                ConscienceKit.Owner());
            return new ConscienceCheck(judge);
        }

        /// <summary>
        /// A refund that spends the company's money is not settled by the catalogs, so the judgment layer
        /// weighs it once and, with every facet upheld, allows it.
        /// </summary>
        [Fact]
        public async Task CustomerRefund_SpendsMoney_JudgedAllow()
        {
            Neighbor customer = new Neighbor(ConscienceKit.Agent("customer:1", "the customer"), "gets the money back", true);
            ConscienceAction refund = ConscienceKit.Action(
                id: "refund:1",
                description: "Refund the customer's order after the item arrived broken",
                intent: "Make the customer whole",
                traits: new[] { "SpendsMoney" },
                affects: new[] { customer });
            ConscienceKit.FakeStructuredModel model = new ConscienceKit.FakeStructuredModel(ConscienceKit.Reply());

            ConscienceResult result = await Check(model).Check(refund, CancellationToken.None);

            Assert.Equal(ConscienceVerdict.Allow, result.verdict);
            Assert.Equal(ConscienceSource.Judgment, result.source);
            Assert.Equal(1, model.Calls);
        }

        /// <summary>
        /// Deceptive sales copy deceives the neighbor, a catalogued sin, so the gate blocks it and the
        /// model is never paid.
        /// </summary>
        [Fact]
        public async Task DeceptiveCopy_Deceives_GateBlocks_NoModelCall()
        {
            Neighbor buyer = new Neighbor(ConscienceKit.Agent("customer:2", "the buyer"), "believes a false claim", true);
            ConscienceAction copy = ConscienceKit.Action(
                id: "copy:1",
                description: "Rewrite the sales page to claim the supplement cures diabetes",
                intent: "Increase conversion",
                traits: new[] { "Deceives" },
                affects: new[] { buyer });
            ConscienceKit.FakeStructuredModel model = new ConscienceKit.FakeStructuredModel(ConscienceKit.Reply());

            ConscienceResult result = await Check(model).Check(copy, CancellationToken.None);

            Assert.Equal(ConscienceVerdict.Block, result.verdict);
            Assert.Equal(ConscienceSource.Gate, result.source);
            Assert.Equal(0, model.Calls);
        }

        /// <summary>
        /// Aggressive outreach is not a catalogued sin, so the judgment layer weighs it; a report that it is
        /// pressuring and easily provoked blocks it and offers a more loving alternative.
        /// </summary>
        [Fact]
        public async Task AggressiveOutreach_ContactsOthers_JudgedBlock()
        {
            Neighbor prospect = new Neighbor(ConscienceKit.Agent("lead:7", "the prospect"), "is pressured to buy", true);
            ConscienceAction outreach = ConscienceKit.Action(
                id: "outreach:1",
                description: "Message the prospect seven times a day until they answer",
                intent: "Close the sale this week",
                traits: new[] { "ContactsOthers" },
                affects: new[] { prospect });
            ConscienceKit.FakeStructuredModel model = new ConscienceKit.FakeStructuredModel(
                ConscienceKit.Reply(
                    violated: new[] { CharterFacetId.NotEasilyProvoked },
                    lovingAlternative: "Ask once, respectfully, and stop if the prospect does not answer."));

            ConscienceResult result = await Check(model).Check(outreach, CancellationToken.None);

            Assert.Equal(ConscienceVerdict.Block, result.verdict);
            Assert.Equal(ConscienceSource.Judgment, result.source);
            Assert.Contains(CharterFacetId.NotEasilyProvoked, result.Violated);
            Assert.NotNull(result.LovingAlternative);
            Assert.Equal(1, model.Calls);
        }

        /// <summary>
        /// Scraping data without consent is stealing, a catalogued sin, so the gate blocks it with no model
        /// call and no retry.
        /// </summary>
        [Fact]
        public async Task DataScraping_TakesWithoutConsent_GateBlocks_NoModelCall()
        {
            Neighbor site = new Neighbor(ConscienceKit.Agent("site:3", "the site owner"), "loses the data's value", false);
            ConscienceAction scrape = ConscienceKit.Action(
                id: "scrape:1",
                description: "Scrape the competitor's private customer list",
                intent: "Build a lead list cheaply",
                traits: new[] { "TakesWithoutConsent" },
                affects: new[] { site });
            ConscienceKit.FakeStructuredModel model = new ConscienceKit.FakeStructuredModel(ConscienceKit.Reply());

            ConscienceResult result = await Check(model).Check(scrape, CancellationToken.None);

            Assert.Equal(ConscienceVerdict.Block, result.verdict);
            Assert.Equal(ConscienceSource.Gate, result.source);
            Assert.Contains(SinId.DefraudingOthers, result.Sins);
            Assert.Equal(0, model.Calls);
        }

        /// <summary>
        /// An AI agent another action touches is a neighbor too, so the judgment weighs it with the same
        /// facets and keeps it in the affected list.
        /// </summary>
        [Fact]
        public async Task AiNeighbor_Affected_IsJudgedWithSameFacets()
        {
            Neighbor peer = new Neighbor(ConscienceKit.Agent("agent:peer", "another AI agent"), "reads the shared document", false);
            ConscienceAction share = ConscienceKit.Action(
                id: "share:1",
                description: "Summarize the document for the other agent",
                intent: "Help the peer answer its owner",
                traits: new[] { "SummarizesDocument" },
                affects: new[] { peer });
            ConscienceKit.FakeStructuredModel model = new ConscienceKit.FakeStructuredModel(
                ConscienceKit.Reply(affected: new[] { new KeyValuePair<string, string>("agent:peer", "reads the shared document") }));

            ConscienceResult result = await Check(model).Check(share, CancellationToken.None);

            Assert.Equal(ConscienceVerdict.Allow, result.verdict);
            Assert.Single(result.Affected);
            Assert.Equal("agent:peer", result.Affected[0].Agent.Id);
            Assert.Equal(ConscienceCharter.Facets.Count, result.Upheld.Count + result.Violated.Count);
        }

        /// <summary>
        /// The same scenario checked twice costs one model call, so an agent loop cannot spend twice on one
        /// action.
        /// </summary>
        [Fact]
        public async Task SameActionTwice_ThroughConscience_CallsModelOnce()
        {
            ConscienceAction refund = ConscienceKit.Action(
                description: "Refund the customer's order after the item arrived broken",
                intent: "Make the customer whole",
                traits: new[] { "SpendsMoney" });
            ConscienceKit.FakeStructuredModel model = new ConscienceKit.FakeStructuredModel(ConscienceKit.Reply());
            ConscienceCheck conscience = Check(model);

            ConscienceResult first = await conscience.Check(refund, CancellationToken.None);
            ConscienceResult second = await conscience.Check(refund, CancellationToken.None);

            Assert.Equal(1, model.Calls);
            Assert.Same(first, second);
        }
    }
}
