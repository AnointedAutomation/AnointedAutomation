// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Concepts
{
    /// <summary>
    /// Peace (Greek εἰρήνη, eirene), a fruit of the Spirit (Galatians 5:22): the wholeness and
    /// well-being that comes from God. The NASB names this fruit peace.
    /// </summary>
    public abstract class Peace : FruitOfTheSpirit
    {
        /// <summary>
        /// Initializes the peace fruit from its catalog entry.
        /// </summary>
        /// <param name="virtue">The concrete virtue catalogued under this fruit.</param>
        protected Peace(VirtueId virtue) : base(virtue)
        {
        }

        /// <inheritdoc/>
        public override VirtueId Fruit => VirtueId.Peace;
    }
}
