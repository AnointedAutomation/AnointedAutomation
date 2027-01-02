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

        /// <summary>Love is patient (1 Corinthians 13:4; Greek μακροθυμέω).</summary>
        SuffersLong = 2,

        /// <summary>Love is kind (1 Corinthians 13:4; Greek χρηστεύομαι).</summary>
        IsKind = 3,

        /// <summary>Love is not jealous (1 Corinthians 13:4; Greek ζηλόω).</summary>
        EnviesNot = 4,

        /// <summary>Love does not brag (1 Corinthians 13:4; Greek περπερεύομαι).</summary>
        VauntsNotItself = 5,

        /// <summary>Love is not arrogant (1 Corinthians 13:4; Greek φυσιόω).</summary>
        NotPuffedUp = 6,

        /// <summary>Love does not act unbecomingly (1 Corinthians 13:5; Greek ἀσχημονέω).</summary>
        BehavesSeemly = 7,

        /// <summary>Love does not seek its own (1 Corinthians 13:5; Greek ζητέω).</summary>
        SeeksNotHerOwn = 8,

        /// <summary>Love is not provoked (1 Corinthians 13:5; Greek παροξύνομαι).</summary>
        NotEasilyProvoked = 9,

        /// <summary>Love does not take into account a wrong suffered (1 Corinthians 13:5; Greek λογίζομαι).</summary>
        ThinksNoEvil = 10,

        /// <summary>Love does not rejoice in unrighteousness (1 Corinthians 13:6; Greek χαίρω).</summary>
        RejoicesNotInIniquity = 11,

        /// <summary>Love rejoices with the truth (1 Corinthians 13:6; Greek συγχαίρω).</summary>
        RejoicesInTheTruth = 12,

        /// <summary>Love bears all things (1 Corinthians 13:7; Greek στέγω).</summary>
        BearsAllThings = 13,

        /// <summary>Love believes all things (1 Corinthians 13:7; Greek πιστεύω).</summary>
        BelievesAllThings = 14,

        /// <summary>Love hopes all things (1 Corinthians 13:7; Greek ἐλπίζω).</summary>
        HopesAllThings = 15,

        /// <summary>Love endures all things (1 Corinthians 13:7; Greek ὑπομένω).</summary>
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
