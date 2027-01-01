// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Concepts
{
    /// <summary>
    /// Joy (Greek χαρά, chara), a fruit of the Spirit (Galatians 5:22): the gladness of heart that
    /// rests in God and His goodness. The NASB names this fruit joy.
    /// </summary>
    public abstract class Joy : FruitOfTheSpirit
    {
        /// <summary>
        /// Initializes the joy fruit from its catalog entry.
        /// </summary>
        /// <param name="virtue">The concrete virtue catalogued under this fruit.</param>
        protected Joy(VirtueId virtue) : base(virtue)
        {
        }

        /// <inheritdoc/>
        public override VirtueId Fruit => VirtueId.Joy;
    }
}
