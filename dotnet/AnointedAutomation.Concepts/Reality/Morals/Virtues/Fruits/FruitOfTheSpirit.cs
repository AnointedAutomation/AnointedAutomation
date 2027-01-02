// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Concepts
{
    /// <summary>
    /// Base of the fruits of the Spirit (Galatians 5:22-23). Each concrete fruit reads its
    /// <see cref="Name"/>, <see cref="Restoration"/>, <see cref="Scripture"/> and
    /// <see cref="Upholds(DivineAttribute)"/> answer from its <see cref="VirtueCatalog"/> entry, so
    /// no fruit stores its own copy of the catalog data.
    /// </summary>
    public abstract class FruitOfTheSpirit : MoralConcept, IFruitOfTheSpirit
    {
        private readonly VirtueEntry entry;

        /// <summary>
        /// Initializes the fruit from its catalog entry.
        /// </summary>
        /// <param name="fruit">The id of the concrete virtue in <see cref="VirtueCatalog"/>.</param>
        protected FruitOfTheSpirit(VirtueId fruit)
        {
            entry = VirtueCatalog.Get(fruit);
        }

        /// <summary>
        /// Gets which of the nine fruits of the Spirit this type is.
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public abstract VirtueId Fruit { get; }

        /// <inheritdoc/>
        public override string Name => VirtueConceptData.NameOf(entry);

        /// <inheritdoc/>
        public override double Restoration => VirtueConceptData.RestorationOf(entry);

        /// <inheritdoc/>
        public override string Scripture => VirtueConceptData.ScriptureOf(entry);

        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => VirtueConceptData.Upholds(entry, facet);
    }
}
