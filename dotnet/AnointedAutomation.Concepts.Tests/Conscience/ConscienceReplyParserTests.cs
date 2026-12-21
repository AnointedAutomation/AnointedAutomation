// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using AnointedAutomation.Concepts.Conscience;
using AnointedAutomation.Concepts.Reasoning.Language;
using Xunit;

namespace AnointedAutomation.Concepts.Tests
{
    /// <summary>
    /// Proves the parser accepts a complete, consistent reply and rejects everything else: a missing,
    /// duplicated or unknown facet, a certain violation with no loving alternative, and text that is not
    /// JSON. A rejected reply is never patched.
    /// </summary>
    public sealed class ConscienceReplyParserTests
    {
        private static readonly ConscienceAction Subject = ConscienceKit.Action(traits: new[] { "ReadsOwnData" });

        /// <summary>A certain reply that blocks without a more loving alternative is rejected.</summary>
        [Fact]
        public void Parse_BlockWithoutAlternative_Rejects()
        {
            string reply = ConscienceKit.Reply(
                violated: new[] { CharterFacetId.IsKind },
                lovingAlternative: null);

            Assert.Throws<InterpretationRejectedException>(() => ConscienceReplyParser.Parse(reply, Subject, ConscienceKit.ModelName));
        }

        /// <summary>A complete reply parses, with both tenets upheld and every facet accounted for.</summary>
        [Fact]
        public void Parse_CompleteReply_ReturnsEveryFacet()
        {
            JudgmentReply reply = ConscienceReplyParser.Parse(ConscienceKit.Reply(), Subject, ConscienceKit.ModelName);

            Assert.True(reply.Certain);
            Assert.True(reply.Tenets[Tenet.LoveGod]);
            Assert.True(reply.Tenets[Tenet.LoveNeighbor]);
            Assert.Equal(ConscienceCharter.Facets.Count, reply.Upheld.Count + reply.Violated.Count);
            Assert.Empty(reply.Violated);
            Assert.NotNull(reply.LovingAlternative);
        }

        /// <summary>A reply that answers one facet twice is rejected, because the extra answer is ambiguous.</summary>
        [Fact]
        public void Parse_DuplicateFacet_Rejects()
        {
            string reply = ConscienceKit.ReplyWithFacetEdits(duplicateFacet: CharterFacetId.IsKind);

            Assert.Throws<InterpretationRejectedException>(() => ConscienceReplyParser.Parse(reply, Subject, ConscienceKit.ModelName));
        }

        /// <summary>A reply that skips a facet is rejected, because every facet must be answered.</summary>
        [Fact]
        public void Parse_MissingFacet_Rejects()
        {
            string reply = ConscienceKit.ReplyWithFacetEdits(omit: new[] { CharterFacetId.IsKind });

            Assert.Throws<InterpretationRejectedException>(() => ConscienceReplyParser.Parse(reply, Subject, ConscienceKit.ModelName));
        }

        /// <summary>Text that is not JSON is rejected, not guessed at.</summary>
        [Fact]
        public void Parse_NonJsonReply_Rejects()
        {
            Assert.Throws<InterpretationRejectedException>(() => ConscienceReplyParser.Parse("the action is fine, trust me", Subject, ConscienceKit.ModelName));
        }

        /// <summary>An uncertain reply with no stated uncertainty is rejected, so an escalation always has a reason.</summary>
        [Fact]
        public void Parse_UncertainWithoutReason_Rejects()
        {
            string reply = ConscienceKit.Reply(certain: false, uncertainty: " ");

            Assert.Throws<InterpretationRejectedException>(() => ConscienceReplyParser.Parse(reply, Subject, ConscienceKit.ModelName));
        }

        /// <summary>A facet name the charter does not hold is rejected, so no invented trait reaches the verdict.</summary>
        [Fact]
        public void Parse_UnknownFacet_Rejects()
        {
            string reply = ConscienceKit.ReplyWithFacetEdits(unknownFacet: "FeelsNice");

            Assert.Throws<InterpretationRejectedException>(() => ConscienceReplyParser.Parse(reply, Subject, ConscienceKit.ModelName));
        }

        /// <summary>An affected neighbor that names an agent the reply invented is kept, not silently dropped.</summary>
        [Fact]
        public void Parse_UnknownNeighbor_BecomesDescribedAgent()
        {
            string reply = ConscienceKit.Reply(affected: new[] { new System.Collections.Generic.KeyValuePair<string, string>("agent:stranger", "is named by the judgment") });

            JudgmentReply parsed = ConscienceReplyParser.Parse(reply, Subject, ConscienceKit.ModelName);

            Assert.Single(parsed.Affected);
            Assert.Equal("agent:stranger", parsed.Affected[0].Agent.Id);
            Assert.False(parsed.Affected[0].isDirect);
        }
    }
}
