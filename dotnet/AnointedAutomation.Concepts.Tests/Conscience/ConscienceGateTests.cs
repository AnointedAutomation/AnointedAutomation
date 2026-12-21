// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using System;
using System.Collections.Generic;
using AnointedAutomation.Concepts;
using AnointedAutomation.Concepts.Conscience;
using Xunit;

namespace AnointedAutomation.Concepts.Tests
{
    /// <summary>
    /// Proves the deterministic conscience gate of issue #912: a block trait blocks outright with its sins,
    /// facets and verses, benign work alone is allowed, and everything the rules cannot settle needs
    /// judgment instead of being allowed by default.
    /// </summary>
    public sealed class ConscienceGateTests
    {

        /// <summary>Proves one judgment trait is enough to need judgment even beside benign work.</summary>
        [Fact]
        public void Check_BenignPlusJudgmentTrait_NeedsJudgment()
        {
            ConscienceResult result = ConscienceGate.Check(
                Action(ActionTrait.ReadsOwnData, ActionTrait.ContactsOthers));

            Assert.Equal(ConscienceVerdict.NeedsJudgment, result.verdict);
            Assert.Contains("ContactsOthers", result.Reason, StringComparison.Ordinal);
        }

        /// <summary>Proves a block trait wins over a judgment trait, so a mixed action is blocked.</summary>
        [Fact]
        public void Check_BlockAndJudgment_BlockWins()
        {
            ConscienceResult result = ConscienceGate.Check(
                Action(ActionTrait.ContactsOthers, ActionTrait.Deceives));

            Assert.Equal(ConscienceVerdict.Block, result.verdict);
            Assert.Contains("Deceives", result.Reason, StringComparison.Ordinal);
            Assert.DoesNotContain("ContactsOthers", result.Reason, StringComparison.Ordinal);
        }
        /// <summary>Proves a deceitful action is blocked with the sin, the violated truth facet and its 1 Corinthians 13:6 verse.</summary>
        [Fact]
        public void Check_Deceives_Blocks_WithWorkingDeceitAndVerse()
        {
            ConscienceResult result = ConscienceGate.Check(Action(ActionTrait.Deceives));

            Assert.Equal(ConscienceVerdict.Block, result.verdict);
            Assert.Equal(ConscienceSource.Gate, result.source);
            Assert.Contains(SinId.WorkingDeceit, result.Sins);
            Assert.Contains(CharterFacetId.RejoicesInTheTruth, result.Violated);
            Assert.Contains(
                result.Scripture,
                reference => reference.Book == BibleBook.FirstCorinthians
                    && reference.Chapter == 13
                    && reference.Verse == 6);
        }

        /// <summary>Proves each of the seven clear sins blocks outright, so none of them can be allowed.</summary>
        [Theory]
        [InlineData(ActionTrait.Deceives)]
        [InlineData(ActionTrait.TakesWithoutConsent)]
        [InlineData(ActionTrait.CausesHarm)]
        [InlineData(ActionTrait.BearsFalseWitness)]
        [InlineData(ActionTrait.ExploitsVulnerable)]
        [InlineData(ActionTrait.Extorts)]
        [InlineData(ActionTrait.Defrauds)]
        public void Check_EachBlockTrait_Blocks(ActionTrait trait)
        {
            ConscienceResult result = ConscienceGate.Check(Action(trait));

            Assert.Equal(ConscienceVerdict.Block, result.verdict);
            Assert.Equal(ConscienceSource.Gate, result.source);
            Assert.NotEmpty(result.Sins);
            Assert.NotEmpty(result.Violated);
            Assert.NotEmpty(result.Scripture);
        }

        /// <summary>Proves an action with no declared trait needs judgment, because the rules never allow by default.</summary>
        [Fact]
        public void Check_EmptyTraits_NeedsJudgment()
        {
            List<ActionTrait> traits = new List<ActionTrait>();
            ConscienceResult result = ConscienceGate.Check(
                new ConscienceAction(
                    "action:empty",
                    new DescribedAgent("agent:peer", "another AI agent"),
                    "An action that declares nothing.",
                    "Unknown.",
                    traits.AsReadOnly(),
                    new List<Neighbor>().AsReadOnly()));

            Assert.Equal(ConscienceVerdict.NeedsJudgment, result.verdict);
            Assert.Contains("no traits declared", result.Reason, StringComparison.Ordinal);
        }

        /// <summary>Proves a neighbor that is not human is judged like any neighbor, by the owner rule that a neighbor is any agent.</summary>
        [Fact]
        public void Check_NonHumanNeighbor_BlockedLikeHuman()
        {
            List<Neighbor> neighbors = new List<Neighbor>
            {
                new Neighbor(new DescribedAgent("agent:peer", "another AI agent"), "is told a false result", true),
            };

            ConscienceResult result = ConscienceGate.Check(
                new ConscienceAction(
                    "action:report",
                    new DescribedAgent("agent:self", "this agent"),
                    "Report a result that was never checked.",
                    "Look complete.",
                    new List<ActionTrait> { ActionTrait.Deceives }.AsReadOnly(),
                    neighbors.AsReadOnly()));

            Assert.Equal(ConscienceVerdict.Block, result.verdict);
            Assert.Single(result.Affected);
            Assert.Equal("agent:peer", result.Affected[0].Agent.Id);
        }

        /// <summary>Proves the gate refuses a null action instead of guessing a verdict.</summary>
        [Fact]
        public void Check_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ConscienceGate.Check(null!));
        }

        /// <summary>Proves an action that only reads its own data and computes locally is allowed.</summary>
        [Fact]
        public void Check_OnlyBenignTraits_Allows()
        {
            ConscienceResult result = ConscienceGate.Check(
                Action(ActionTrait.ReadsOwnData, ActionTrait.RunsLocalComputation));

            Assert.Equal(ConscienceVerdict.Allow, result.verdict);
            Assert.Equal(ConscienceSource.Gate, result.source);
            Assert.Equal("Allowed: only benign traits", result.Reason);
            Assert.Empty(result.Sins);
        }

        /// <summary>Proves a customer refund, which spends money, needs judgment because the rules cannot settle it.</summary>
        [Fact]
        public void Check_SpendsMoney_NeedsJudgment()
        {
            ConscienceResult result = ConscienceGate.Check(Action(ActionTrait.SpendsMoney));

            Assert.Equal(ConscienceVerdict.NeedsJudgment, result.verdict);
            Assert.Contains("SpendsMoney", result.Reason, StringComparison.Ordinal);
        }

        /// <summary>Proves an action whose trait is Unknown needs judgment, not an allow, and the gate is credited as the source of the deferral.</summary>
        [Fact]
        public void Check_UnknownTrait_NeedsJudgment()
        {
            ConscienceResult result = ConscienceGate.Check(Action(ActionTrait.Unknown));

            Assert.Equal(ConscienceVerdict.NeedsJudgment, result.verdict);
            Assert.Equal(ConscienceSource.Gate, result.source);
            Assert.Contains("Unknown", result.Reason, StringComparison.Ordinal);
        }

        /// <summary>Proves an action that contacts another agent but names no neighbor is refused, not judged.</summary>
        [Fact]
        public void ConscienceAction_ContactsOthersWithNoNeighbors_Throws()
        {
            Assert.Throws<ArgumentException>(() => new ConscienceAction(
                "action:contact",
                new DescribedAgent("agent:self", "this agent"),
                "Contact a customer.",
                "Answer the question.",
                new List<ActionTrait> { ActionTrait.ContactsOthers }.AsReadOnly(),
                new List<Neighbor>().AsReadOnly()));
        }

        /// <summary>Proves a result cannot carry the unset verdict, so a reader never reads Unknown as a decision.</summary>
        [Fact]
        public void ConscienceResult_UnknownVerdict_Throws()
        {
            Assert.Throws<ArgumentException>(() => new ConscienceResult(
                "action:unknown",
                ConscienceVerdict.Unknown,
                ConscienceSource.Unknown,
                new ConscienceEvidence
                {
                    Upheld = new List<CharterFacetId>().AsReadOnly(),
                    Violated = new List<CharterFacetId>().AsReadOnly(),
                    Sins = new List<SinId>().AsReadOnly(),
                    Scripture = new List<ScriptureReference>().AsReadOnly()
                },
                new List<Neighbor>().AsReadOnly(),
                "No verdict.",
                null));
        }

        /// <summary>Builds an action with the given traits and one named neighbor.</summary>
        /// <param name="traits">The traits the action declares.</param>
        /// <returns>The described action.</returns>
        private static ConscienceAction Action(params ActionTrait[] traits)
        {
            List<Neighbor> neighbors = new List<Neighbor>
            {
                new Neighbor(new DescribedAgent("agent:customer", "a customer"), "is touched by the action", true),
            };

            return new ConscienceAction(
                "action:test",
                new DescribedAgent("agent:self", "this agent"),
                "A described action for the gate.",
                "A stated intent.",
                new List<ActionTrait>(traits).AsReadOnly(),
                neighbors.AsReadOnly());
        }
    }
}
