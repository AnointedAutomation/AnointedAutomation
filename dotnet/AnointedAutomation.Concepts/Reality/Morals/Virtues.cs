// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

namespace AnointedAutomation.Concepts
{
    // Moral concepts that embody facets of God's character. Per the owner decision recorded in
    // docs/decisions/2026-12-09-virtue-catalog.md, each stays a thin catalog-backed facade: VirtueCatalog owns its
    // name and Scripture (and the Greek, Hebrew and category data), and the class keeps only which facets it upholds.
    // Grouped here for navigation; callers can move to VirtueId through VirtueCatalog.Concept without losing behavior.

    /// <summary>Compassion: mercy and love to the afflicted. "Be merciful, even as your Father is merciful." (Luke 6:36)</summary>
    public sealed class Compassion : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => VirtueCatalog.Get(VirtueId.Compassion).Name;
        /// <inheritdoc/>
        public override string Scripture => VirtueCatalog.Get(VirtueId.Compassion).Scripture;
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is LoveFacet || facet is Mercy;
    }

    /// <summary>Protection: love that always protects. "Love ... always protects." (1 Corinthians 13:7)</summary>
    public sealed class Protection : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => VirtueCatalog.Get(VirtueId.Protection).Name;
        /// <inheritdoc/>
        public override string Scripture => VirtueCatalog.Get(VirtueId.Protection).Scripture;
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is LoveFacet;
    }

    /// <summary>Kindness: a fruit of the Spirit (Galatians 5:22-23); "Love is kind." (1 Corinthians 13:4)</summary>
    public sealed class Kindness : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => VirtueCatalog.Get(VirtueId.Kindness).Name;
        /// <inheritdoc/>
        public override string Scripture => VirtueCatalog.Get(VirtueId.Kindness).Scripture;
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is LoveFacet;
    }

    /// <summary>Rejoicing in the truth: "Love ... rejoices with the truth." (1 Corinthians 13:6)</summary>
    public sealed class RejoicingInTruth : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => VirtueCatalog.Get(VirtueId.RejoicingInTruth).Name;
        /// <inheritdoc/>
        public override string Scripture => VirtueCatalog.Get(VirtueId.RejoicingInTruth).Scripture;
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is LoveFacet;
    }

    /// <summary>Patience: a fruit of the Spirit (Galatians 5:22-23); "Love is patient." (1 Corinthians 13:4)</summary>
    public sealed class Patience : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => VirtueCatalog.Get(VirtueId.Patience).Name;
        /// <inheritdoc/>
        public override string Scripture => VirtueCatalog.Get(VirtueId.Patience).Scripture;
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is LoveFacet;
    }

    /// <summary>Self-sacrifice: laying down one's life. "Greater love has no one than this." (John 15:13)</summary>
    public sealed class SelfSacrifice : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => VirtueCatalog.Get(VirtueId.SelfSacrifice).Name;
        /// <inheritdoc/>
        public override string Scripture => VirtueCatalog.Get(VirtueId.SelfSacrifice).Scripture;
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is LoveFacet;
    }

    /// <summary>Forgiveness: "Forgive as the Lord forgave you." (Colossians 3:13)</summary>
    public sealed class Forgiveness : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => VirtueCatalog.Get(VirtueId.Forgiveness).Name;
        /// <inheritdoc/>
        public override string Scripture => VirtueCatalog.Get(VirtueId.Forgiveness).Scripture;
        /// <inheritdoc/>
        public override double Restoration => 0.5;
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is LoveFacet || facet is Mercy;
    }

    /// <summary>Healing the sick. "Jesus ... healing every disease and sickness." (Matthew 9:35)</summary>
    public sealed class Healing : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => VirtueCatalog.Get(VirtueId.Healing).Name;
        /// <inheritdoc/>
        public override string Scripture => VirtueCatalog.Get(VirtueId.Healing).Scripture;
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is LoveFacet || facet is Mercy;
    }

    /// <summary>Hospitality: welcoming the stranger. "Love the foreigner." (Deuteronomy 10:19)</summary>
    public sealed class Hospitality : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => VirtueCatalog.Get(VirtueId.Hospitality).Name;
        /// <inheritdoc/>
        public override string Scripture => VirtueCatalog.Get(VirtueId.Hospitality).Scripture;
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is LoveFacet || facet is Mercy;
    }

    /// <summary>Honoring the vulnerable: the widow, the orphan, the child. (Exodus 22:22)</summary>
    public sealed class HonoringTheVulnerable : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => VirtueCatalog.Get(VirtueId.HonoringTheVulnerable).Name;
        /// <inheritdoc/>
        public override string Scripture => VirtueCatalog.Get(VirtueId.HonoringTheVulnerable).Scripture;
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is LoveFacet || facet is Justice;
    }

    /// <summary>Teaching the truth. "The truth will set you free." (John 8:32)</summary>
    public sealed class TeachingTruth : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => VirtueCatalog.Get(VirtueId.TeachingTruth).Name;
        /// <inheritdoc/>
        public override string Scripture => VirtueCatalog.Get(VirtueId.TeachingTruth).Scripture;
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is LoveFacet;
    }

    /// <summary>Restoring life: raising the dead, reversing death itself. "Lazarus, come out!" (John 11:43)</summary>
    public sealed class RestoringLife : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => VirtueCatalog.Get(VirtueId.RestoringLife).Name;
        /// <inheritdoc/>
        public override string Scripture => VirtueCatalog.Get(VirtueId.RestoringLife).Scripture;
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is LoveFacet || facet is Faithfulness;
    }

    /// <summary>Atonement: paying the debt that justice requires. "A sacrifice of atonement." (Romans 3:25)</summary>
    public sealed class Atonement : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => VirtueCatalog.Get(VirtueId.Atonement).Name;
        /// <inheritdoc/>
        public override string Scripture => VirtueCatalog.Get(VirtueId.Atonement).Scripture;
        /// <inheritdoc/>
        public override double Restoration => 1.0;
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is Justice;
    }

    /// <summary>Just recompense: rendering to each what is due. "Render to all what is due." (Romans 13:7)</summary>
    public sealed class JustRecompense : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => VirtueCatalog.Get(VirtueId.JustRecompense).Name;
        /// <inheritdoc/>
        public override string Scripture => VirtueCatalog.Get(VirtueId.JustRecompense).Scripture;
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is Justice;
    }

    /// <summary>Deliverance: rescuing the oppressed. "I have come down to rescue them." (Exodus 3:8)</summary>
    public sealed class Deliverance : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => VirtueCatalog.Get(VirtueId.Deliverance).Name;
        /// <inheritdoc/>
        public override string Scripture => VirtueCatalog.Get(VirtueId.Deliverance).Scripture;
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is Justice || facet is Mercy;
    }

    /// <summary>Defending the weak. "Defend the weak and the fatherless." (Psalm 82:3)</summary>
    public sealed class DefendingTheWeak : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => VirtueCatalog.Get(VirtueId.DefendingTheWeak).Name;
        /// <inheritdoc/>
        public override string Scripture => VirtueCatalog.Get(VirtueId.DefendingTheWeak).Scripture;
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is Justice;
    }

    /// <summary>Righteousness: "The LORD is righteous, he loves justice." (Psalm 11:7)</summary>
    public sealed class Righteousness : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => VirtueCatalog.Get(VirtueId.Righteousness).Name;
        /// <inheritdoc/>
        public override string Scripture => VirtueCatalog.Get(VirtueId.Righteousness).Scripture;
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is Justice;
    }

    /// <summary>Pardon: sparing the guilty. "While we were still sinners, Christ died for us." (Romans 5:8)</summary>
    public sealed class Pardon : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => VirtueCatalog.Get(VirtueId.Pardon).Name;
        /// <inheritdoc/>
        public override string Scripture => VirtueCatalog.Get(VirtueId.Pardon).Scripture;
        /// <inheritdoc/>
        public override double Restoration => 0.5;
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is Mercy;
    }

    /// <summary>Covenant faithfulness: keeping one's promise. "Great is your faithfulness." (Lamentations 3:23)</summary>
    public sealed class CovenantFaithfulness : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => VirtueCatalog.Get(VirtueId.CovenantFaithfulness).Name;
        /// <inheritdoc/>
        public override string Scripture => VirtueCatalog.Get(VirtueId.CovenantFaithfulness).Scripture;
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is Faithfulness;
    }

    /// <summary>Upholding the order of creation. "In him all things hold together." (Colossians 1:17)</summary>
    public sealed class CreationOrder : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => VirtueCatalog.Get(VirtueId.CreationOrder).Name;
        /// <inheritdoc/>
        public override string Scripture => VirtueCatalog.Get(VirtueId.CreationOrder).Scripture;
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is Faithfulness;
    }

    /// <summary>Obedience to God: alignment with His word. "If you fully obey the LORD." (Deuteronomy 28:1)</summary>
    public sealed class ObedienceToGod : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => VirtueCatalog.Get(VirtueId.ObedienceToGod).Name;
        /// <inheritdoc/>
        public override string Scripture => VirtueCatalog.Get(VirtueId.ObedienceToGod).Scripture;
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is Faithfulness;
    }

    /// <summary>The promise fulfilled: God keeping His word across history. "It must be fulfilled." (Luke 24:44)</summary>
    public sealed class PromiseFulfilled : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => VirtueCatalog.Get(VirtueId.PromiseFulfilled).Name;
        /// <inheritdoc/>
        public override string Scripture => VirtueCatalog.Get(VirtueId.PromiseFulfilled).Scripture;
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is Faithfulness;
    }

    /// <summary>Trustworthiness: a faithful keeper of confidence and covenant. (Proverbs 11:13)</summary>
    public sealed class Trustworthiness : MoralConcept
    {
        /// <inheritdoc/>
        public override string Name => VirtueCatalog.Get(VirtueId.Trustworthiness).Name;
        /// <inheritdoc/>
        public override string Scripture => VirtueCatalog.Get(VirtueId.Trustworthiness).Scripture;
        /// <inheritdoc/>
        public override bool Upholds(DivineAttribute facet) => facet is Faithfulness;
    }
}
