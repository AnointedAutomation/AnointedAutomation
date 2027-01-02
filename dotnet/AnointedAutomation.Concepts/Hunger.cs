// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

namespace AnointedAutomation.Concepts
{
    // Well-known states of the world that love responds to, each a first-class circumstance rather
    // than a string. Many answer to the works of mercy (Matthew 25:35-36). A circumstance never
    // named here can still be expressed with `new Circumstance("...")`, so any situation is possible.

    /// <summary>Hunger: someone is hungry. "I was hungry and you gave me something to eat." (Matthew 25:35)</summary>
    public sealed class Hunger : Circumstance
    {
        /// <summary>Initializes a new instance of the <see cref="Hunger"/> class.</summary>
        public Hunger() : base("hungry")
        {
        }
    }
}
