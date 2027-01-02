// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Concepts
{
    /// <summary>
    /// A catalogued sin as a first-class <see cref="MoralConcept"/>, so it can be part of an
    /// <see cref="Act"/> that <see cref="Reality.Witness(Act)"/> reads against God's character. It
    /// answers to the entry's own Scripture and takes its gravity and the facets it offends from the
    /// engine's existing vice it is grounded in: the vice for its coarse <see cref="Sin"/> when it has
    /// one (Murder, Theft, Deceit, ...), otherwise the vice for its <see cref="SinCategory"/>.
    /// Context-sensitive readings (for example Deceit to protect innocent life) carry through.
    /// </summary>
    public sealed class CataloguedSin : MoralConcept
    {
        private static readonly Dictionary<SinCategory, Func<MoralConcept>> CategoryFactories = new()
        {
            { SinCategory.AgainstGod, static () => new Disobedience() },
            { SinCategory.FalseWorshipAndOccult, static () => new FalseWorship() },
            { SinCategory.ScriptureAndDoctrine, static () => new Disobedience() },
            { SinCategory.Speech, static () => new Slander() },
            { SinCategory.AgainstOthers, static () => new Heartlessness() },
            { SinCategory.AngerAndViolence, static () => new HatredOfBrother() },
            { SinCategory.Sexual, static () => new Impurity() },
            { SinCategory.GreedAndMoney, static () => new Covetousness() },
            { SinCategory.DishonestyAndTheft, static () => new Lying() },
            { SinCategory.Pride, static () => new SelfExaltation() },
            { SinCategory.HeartAndMind, static () => new WickedScheming() },
            { SinCategory.BodyAndExcess, static () => new Debauchery() },
            { SinCategory.FamilyAndMarriage, static () => new DishonoringParents() },
            { SinCategory.AuthorityAndWork, static () => new Defiance() },
            { SinCategory.Omission, static () => new Indifference() },
            { SinCategory.Worldliness, static () => new SelfSeeking() },
            { SinCategory.Leadership, static () => new Hypocrisy() },
            { SinCategory.AgainstBelievers, static () => new Malice() },
        };

        private static readonly Dictionary<Sin, Func<MoralConcept>> SinFactories = new()
        {
            { Sin.Blasphemy, static () => new Blasphemy() },
            { Sin.Idolatry, static () => new FalseWorship() },
            { Sin.Sorcery, static () => new Sorcery() },
            { Sin.SexualImmorality, static () => new SexualImmorality() },
            { Sin.Pride, static () => new SelfExaltation() },
            { Sin.Greed, static () => new LoveOfMoney() },
            { Sin.Lust, static () => new LustfulDesire() },
            { Sin.Wrath, static () => new FitsOfRage() },
            { Sin.Envy, static () => new EnvyOfNeighbor() },
            { Sin.Gluttony, static () => new Overindulgence() },
            { Sin.Sloth, static () => new Laziness() },
            { Sin.Deceit, static () => new Lying() },
            { Sin.Theft, static () => new Theft() },
            { Sin.Murder, static () => new Murder() },
        };

        /// <summary>
        /// Creates the concept for a catalogued, non-omitted entry.
        /// </summary>
        /// <param name="entry">The entry.</param>
        /// <exception cref="ArgumentNullException">Thrown when the entry is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the entry is the omitted placeholder.</exception>
        public CataloguedSin(SinEntry entry)
        {
            if (entry == null)
            {
                throw new ArgumentNullException(nameof(entry));
            }

            if (entry.IsOmitted)
            {
                throw new ArgumentException("An omitted entry is not a sin to witness.", nameof(entry));
            }

            Entry = entry;
            GroundingVice = entry.CoarseSin.HasValue ? ViceFor(entry.CoarseSin.Value) : ViceFor(entry.RequiredCategory);
        }

        /// <summary>The catalog entry.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-2000)]
        public SinEntry Entry { get; }

        /// <summary>The grounding vice's gravity.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1996)]
        public override Gravity Gravity => GroundingVice.Gravity;

        /// <summary>The engine's existing vice this sin is grounded in.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1999)]
        public MoralConcept GroundingVice { get; }

        /// <summary>The stable id's name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1998)]
        public override string Name => Entry.Id.ToString();

        /// <summary>The entry's first Scripture reference; all of them are on <see cref="SinEntry.References"/>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1997)]
        public override string Scripture => Entry.References[0].ToString();

        /// <summary>
        /// The engine's vice for a coarse moderation sin.
        /// </summary>
        /// <param name="sin">The coarse sin.</param>
        /// <returns>The vice.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown for an undefined value.</exception>
        public static MoralConcept ViceFor(Sin sin)
        {
            if (SinFactories.TryGetValue(sin, out Func<MoralConcept>? create))
            {
                return create();
            }

            throw new ArgumentOutOfRangeException(nameof(sin), sin, "No vice is defined for this Sin.");
        }

        /// <summary>
        /// The engine's vice for a sin category.
        /// </summary>
        /// <param name="category">The category.</param>
        /// <returns>The vice.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown for an undefined value.</exception>
        public static MoralConcept ViceFor(SinCategory category)
        {
            if (CategoryFactories.TryGetValue(category, out Func<MoralConcept>? create))
            {
                return create();
            }

            throw new ArgumentOutOfRangeException(nameof(category), category, "No vice is defined for this category.");
        }

        /// <summary>
        /// Whether this sin offends a facet of God's character.
        /// </summary>
        /// <param name="facet">The facet.</param>
        /// <returns>The grounding vice's answer.</returns>
        public override bool Violates(DivineAttribute facet) => GroundingVice.Violates(facet);

        /// <summary>
        /// Whether this sin offends a facet in the act's context.
        /// </summary>
        /// <param name="facet">The facet.</param>
        /// <param name="act">The act and its context.</param>
        /// <returns>The grounding vice's answer.</returns>
        public override bool Violates(DivineAttribute facet, Act act) => GroundingVice.Violates(facet, act);
    }
}
