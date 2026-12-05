// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

namespace AnointedAutomation.Concepts
{
    /// <summary>
    /// The root of the project's concept model: an idea modeled as first-class code rather than a
    /// magic string. Two kinds descend from it, and distinguishing them in the type system is itself
    /// meaningful, because a sin is not the same kind of thing as a situation:
    /// <list type="bullet">
    /// <item><description>A <see cref="MoralConcept"/> bears on the facets of God's character: it is
    /// a virtue or a sin (Compassion, Murder), with a Scripture, a stance, and a gravity.</description></item>
    /// <item><description>A <see cref="Circumstance"/> is a state of the world that love responds to
    /// (hunger, enmity, grief). It carries no moral weight of its own; it is simply the case.</description></item>
    /// </list>
    /// </summary>
    public abstract class Concept
    {
        /// <summary>
        /// The name of this concept.
        /// </summary>
        public abstract string Name
        {
            get;
        }
    }
}
