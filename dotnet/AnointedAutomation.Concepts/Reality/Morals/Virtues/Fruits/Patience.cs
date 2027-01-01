// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Concepts
{
    /// <summary>
    /// Patience (Greek μακροθυμία, makrothymia), a fruit of the Spirit (Galatians 5:22): patient
    /// endurance with others. The NASB names this fruit patience.
    /// </summary>
    public abstract class Patience : FruitOfTheSpirit
    {
        /// <summary>
        /// Initializes the patience fruit from its catalog entry.
        /// </summary>
        protected Patience() : base(VirtueId.Patience)
        {
        }

        /// <inheritdoc/>
        public override VirtueId Fruit => VirtueId.Patience;
    }
}
