// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Concepts
{
    /// <summary>
    /// Gentleness (Greek πραΰτης, prautes), a fruit of the Spirit (Galatians 5:23): a humble,
    /// gentle strength. The NASB names this fruit gentleness.
    /// </summary>
    public abstract class Gentleness : FruitOfTheSpirit
    {
        /// <summary>
        /// Initializes the gentleness fruit from its catalog entry.
        /// </summary>
        protected Gentleness() : base(VirtueId.Gentleness)
        {
        }

        /// <inheritdoc/>
        public override VirtueId Fruit => VirtueId.Gentleness;
    }
}
