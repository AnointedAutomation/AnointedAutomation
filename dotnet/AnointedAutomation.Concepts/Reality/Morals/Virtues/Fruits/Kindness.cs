// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Concepts
{
    /// <summary>
    /// Kindness (Greek χρηστότης, chrestotes), a fruit of the Spirit (Galatians 5:22): goodness
    /// shown toward others. The NASB names this fruit kindness.
    /// </summary>
    public abstract class Kindness : FruitOfTheSpirit
    {
        /// <summary>
        /// Initializes the kindness fruit from its catalog entry.
        /// </summary>
        /// <param name="virtue">The concrete virtue catalogued under this fruit.</param>
        protected Kindness(VirtueId virtue) : base(virtue)
        {
        }

        /// <inheritdoc/>
        public override VirtueId Fruit => VirtueId.Kindness;
    }
}
