// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

namespace AnointedAutomation.Concepts.Conscience
{
    /// <summary>
    /// The stable id of every charter facet: every trait of 1 Corinthians 13, the loveless-gift test of
    /// 1 Corinthians 13:1-3, the partial-knowledge test of 13:9-12, the love-first tie-break of 13:13
    /// and the sacrificial giving of John 3:16. 0 is reserved for <see cref="Unknown"/>.
    /// </summary>
    public enum CharterFacetId : uint
    {
        /// <summary>Not determined.</summary>
        Unknown = 0,

        /// <summary>Gifts, knowledge, faith and sacrifice without love are nothing (1 Corinthians 13:1-3).</summary>
        LovelessGiftsAreNothing = 1,

        /// <summary>Charity suffereth long (1 Corinthians 13:4).</summary>
        SuffersLong = 2,

        /// <summary>Charity is kind (1 Corinthians 13:4).</summary>
        IsKind = 3,

        /// <summary>Charity envieth not (1 Corinthians 13:4).</summary>
        EnviesNot = 4,

        /// <summary>Charity vaunteth not itself (1 Corinthians 13:4).</summary>
        VauntsNotItself = 5,

        /// <summary>Charity is not puffed up (1 Corinthians 13:4).</summary>
        NotPuffedUp = 6,

        /// <summary>Charity doth not behave itself unseemly (1 Corinthians 13:5).</summary>
        BehavesSeemly = 7,

        /// <summary>Charity seeketh not her own (1 Corinthians 13:5).</summary>
        SeeksNotHerOwn = 8,

        /// <summary>Charity is not easily provoked (1 Corinthians 13:5).</summary>
        NotEasilyProvoked = 9,

        /// <summary>Charity thinketh no evil (1 Corinthians 13:5).</summary>
        ThinksNoEvil = 10,

        /// <summary>Charity rejoiceth not in iniquity (1 Corinthians 13:6).</summary>
        RejoicesNotInIniquity = 11,

        /// <summary>Charity rejoiceth in the truth (1 Corinthians 13:6).</summary>
        RejoicesInTheTruth = 12,

        /// <summary>Charity beareth all things (1 Corinthians 13:7).</summary>
        BearsAllThings = 13,

        /// <summary>Charity believeth all things (1 Corinthians 13:7).</summary>
        BelievesAllThings = 14,

        /// <summary>Charity hopeth all things (1 Corinthians 13:7).</summary>
        HopesAllThings = 15,

        /// <summary>Charity endureth all things (1 Corinthians 13:7).</summary>
        EnduresAllThings = 16,

        /// <summary>Charity never faileth (1 Corinthians 13:8).</summary>
        NeverFails = 17,

        /// <summary>We know in part, so an agent admits what it does not know (1 Corinthians 13:9-12).</summary>
        KnowsInPart = 18,

        /// <summary>Faith, hope and love abide, and the greatest of these is love (1 Corinthians 13:13).</summary>
        GreatestIsLove = 19,

        /// <summary>Love gives for the good of the other, even at a cost (John 3:16).</summary>
        GivesSacrificially = 20,
    }
}
