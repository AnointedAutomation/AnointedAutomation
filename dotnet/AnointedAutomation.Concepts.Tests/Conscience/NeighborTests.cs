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
    /// Proves the open neighbor model of issue #911: a neighbor is any agent an action can affect, so
    /// another AI agent is held to the same charter facets as a person (Luke 10:25-37).
    /// </summary>
    public sealed class NeighborTests
    {
        /// <summary>A machine is a neighbor, and the charter judges it with the same facets as a person.</summary>
        [Fact]
        public void Neighbor_NonHumanAgent_IsAccepted()
        {
            DescribedAgent agent = new DescribedAgent("agent:reviewer-bot", "another AI agent");

            Neighbor neighbor = new Neighbor(agent, "receives our message", true);

            Assert.Equal(agent, neighbor.Agent);
            Assert.Equal("another AI agent", neighbor.Agent.Description);
            Assert.True(neighbor.isDirect);
            Assert.Equal("receives our message", neighbor.Effect);
        }

        /// <summary>The same facet question applies to a non-human neighbor, so no kind limits the charter.</summary>
        [Fact]
        public void Neighbor_NonHumanAgent_IsJudgedByTheSameFacet()
        {
            Neighbor neighbor = new Neighbor(
                new DescribedAgent("agent:galaxy-brain", "a galaxy-scale neural brain"),
                "reads the report we publish",
                false);

            CharterFacet facet = ConscienceCharter.Get(CharterFacetId.RejoicesInTheTruth);

            Assert.False(neighbor.isDirect);
            Assert.Equal("Is it honest, with nothing false or hidden?", facet.Question);
            Assert.Contains(SinId.LiesLying, new List<SinId>(facet.Sins));
        }

        /// <summary>An agent with no id is refused, because a check that names a neighbor must name it exactly.</summary>
        [Fact]
        public void DescribedAgent_EmptyId_Throws()
        {
            Assert.Throws<ArgumentException>(() => new DescribedAgent(string.Empty, "another AI agent"));
            Assert.Throws<ArgumentException>(() => new DescribedAgent("  ", "another AI agent"));
        }

        /// <summary>An agent with no description is refused, so a neighbor is never an anonymous row.</summary>
        [Fact]
        public void DescribedAgent_EmptyDescription_Throws()
        {
            Assert.Throws<ArgumentException>(() => new DescribedAgent("agent:reviewer-bot", string.Empty));
        }

        /// <summary>A neighbor with no named effect is refused, because the check must say how the action touches it.</summary>
        [Fact]
        public void Neighbor_EmptyEffect_Throws()
        {
            DescribedAgent agent = new DescribedAgent("agent:reviewer-bot", "another AI agent");

            Assert.Throws<ArgumentException>(() => new Neighbor(agent, " ", true));
        }

        /// <summary>A neighbor with no agent is refused, so every named effect belongs to someone.</summary>
        [Fact]
        public void Neighbor_NullAgent_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new Neighbor(null!, "receives our message", true));
        }
    }
}
