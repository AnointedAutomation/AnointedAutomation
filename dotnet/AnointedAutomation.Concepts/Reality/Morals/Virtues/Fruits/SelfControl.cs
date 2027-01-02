// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Concepts
{
    /// <summary>
    /// SelfControl (Greek ἐγκράτεια, egkrateia), a fruit of the Spirit (Galatians 5:23): mastery
    /// over one's desires. The NASB names this fruit self-control.
    /// </summary>
    public abstract class SelfControl : FruitOfTheSpirit
    {
        /// <summary>
        /// Initializes the self-control fruit from its catalog entry.
        /// </summary>
        /// <param name="virtue">The concrete virtue catalogued under this fruit.</param>
        protected SelfControl(VirtueId virtue) : base(virtue)
        {
        }

        /// <inheritdoc/>
        public override VirtueId Fruit => VirtueId.SelfControl;
    }
}
