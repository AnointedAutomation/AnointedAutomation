// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Concepts
{
    /// <summary>
    /// Fidelity (Greek πίστις, pistis), a fruit of the Spirit (Galatians 5:22): faithfulness and
    /// trust. The NASB calls this fruit faithfulness; the class is named Fidelity because
    /// <see cref="Faithfulness"/> is already a <see cref="DivineAttribute"/>.
    /// </summary>
    public abstract class Fidelity : FruitOfTheSpirit
    {
        /// <summary>
        /// Initializes the fidelity fruit from its catalog entry.
        /// </summary>
        protected Fidelity() : base(VirtueId.Fidelity)
        {
        }

        /// <inheritdoc/>
        public override VirtueId Fruit => VirtueId.Fidelity;
    }
}
