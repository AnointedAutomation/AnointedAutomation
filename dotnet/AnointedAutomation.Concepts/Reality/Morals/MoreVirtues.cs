// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

namespace AnointedAutomation.Concepts
{
    // Further virtues the broader canon calls for. Per the owner decision recorded in
    // docs/decisions/2026-12-09-virtue-catalog.md, these classes stay as thin catalog-backed facades: the catalog is
    // the single source of each virtue's name, Scripture, category and terms, and the class keeps only its stance
    // toward God's character. Removing them would be a breaking change outside the issue's scope.

    /// <summary>Humility: lowliness of heart before God and others. "Walk humbly with your God." (Micah 6:8)</summary>
    public sealed class Humility : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => VirtueCatalog.Get(VirtueId.Humility).Name;
        /// <inheritdoc/>
        public override string Scripture => VirtueCatalog.Get(VirtueId.Humility).Scripture;
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is LoveFacet || facet is Faithfulness;
    }

    /// <summary>Generosity: open-handed giving to the needy. "Whoever is kind to the poor lends to the LORD." (Proverbs 19:17)</summary>
    public sealed class Generosity : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => VirtueCatalog.Get(VirtueId.Generosity).Name;
        /// <inheritdoc/>
        public override string Scripture => VirtueCatalog.Get(VirtueId.Generosity).Scripture;
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is LoveFacet || facet is Mercy;
    }

    /// <summary>Repentance: turning back from sin to God. "Return to me ... for he is gracious and compassionate." (Joel 2:13)</summary>
    public sealed class Repentance : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => VirtueCatalog.Get(VirtueId.Repentance).Name;
        /// <inheritdoc/>
        public override string Scripture => VirtueCatalog.Get(VirtueId.Repentance).Scripture;
        /// <inheritdoc/>
        public override double Restoration => 0.5;
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is Faithfulness || facet is Mercy;
    }

    /// <summary>Trust: faith in God's faithfulness. "The righteous shall live by his faith." (Habakkuk 2:4; Genesis 15:6)</summary>
    public sealed class Trust : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => VirtueCatalog.Get(VirtueId.Trust).Name;
        /// <inheritdoc/>
        public override string Scripture => VirtueCatalog.Get(VirtueId.Trust).Scripture;
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is Faithfulness;
    }

    /// <summary>Worship: right reverence and praise of God. "Worship the LORD in the splendor of his holiness." (Psalm 29:2)</summary>
    public sealed class Worship : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => VirtueCatalog.Get(VirtueId.Worship).Name;
        /// <inheritdoc/>
        public override string Scripture => VirtueCatalog.Get(VirtueId.Worship).Scripture;
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is Faithfulness || facet is LoveFacet;
    }

    /// <summary>Peacemaking: making peace between the estranged. "Blessed are the peacemakers." (Matthew 5:9)</summary>
    public sealed class Peacemaking : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => VirtueCatalog.Get(VirtueId.Peacemaking).Name;
        /// <inheritdoc/>
        public override string Scripture => VirtueCatalog.Get(VirtueId.Peacemaking).Scripture;
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is LoveFacet || facet is Faithfulness;
    }

    /// <summary>Courageous faithfulness: standing for God under threat. "Be strong and courageous." (Joshua 1:9; Daniel 3)</summary>
    public sealed class CourageousFaith : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => VirtueCatalog.Get(VirtueId.CourageousFaith).Name;
        /// <inheritdoc/>
        public override string Scripture => VirtueCatalog.Get(VirtueId.CourageousFaith).Scripture;
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is Faithfulness;
    }
}
