// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Concepts
{
    /// <summary>
    /// Goodness (Greek ἀγαθωσύνη, agathosyne), a fruit of the Spirit (Galatians 5:22): moral
    /// excellence and generosity. The NASB names this fruit goodness.
    /// </summary>
    public abstract class Goodness : FruitOfTheSpirit
    {
        /// <summary>
        /// Initializes the goodness fruit from its catalog entry.
        /// </summary>
        protected Goodness() : base(VirtueId.Goodness)
        {
        }

        /// <inheritdoc/>
        public override VirtueId Fruit => VirtueId.Goodness;
    }
}
