// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

namespace AnointedAutomation.Concepts
{
    /// <summary>
    /// A sacred mystery: a redemptive act of God or a sacrament of the Church, not a moral virtue or
    /// sin but a holy work in which the whole character of God is present. The engine previously
    /// could only model the moral character of an act; the per-book agents kept reaching for the
    /// Incarnation, the Resurrection, the Eucharist, and could only approximate them with adjacent
    /// virtues. A mystery is its own kind of concept: it embodies every facet of God's character at
    /// once, so it reads as a fully coherent divine act that destabilizes nothing.
    /// </summary>
    public abstract class SacredMystery : MoralConcept
    {
        /// <summary>A holy mystery embodies the whole character of God; it offends no facet.</summary>
        /// <param name="facet">A facet of God's character.</param>
        /// <returns>Always <c>true</c>: the mystery upholds every facet.</returns>
        public override bool Upholds(DivineAttribute facet)
        {
            return true;
        }
    }
}
