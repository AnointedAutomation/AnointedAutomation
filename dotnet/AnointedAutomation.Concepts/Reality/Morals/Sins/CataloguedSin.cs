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
        private static readonly Dictionary<SinCategory, Func<MoralConcept>> CategoryViceFactories =
            new Dictionary<SinCategory, Func<MoralConcept>>
            {
                { SinCategory.AgainstGod, () => new Disobedience() },
                { SinCategory.FalseWorshipAndOccult, () => new Idolatry() },
                { SinCategory.ScriptureAndDoctrine, () => new Disobedience() },
                { SinCategory.Speech, () => new Slander() },
                { SinCategory.AgainstOthers, () => new Heartlessness() },
                { SinCategory.AngerAndViolence, () => new Hatred() },
                { SinCategory.Sexual, () => new Impurity() },
                { SinCategory.GreedAndMoney, () => new Covetousness() },
                { SinCategory.DishonestyAndTheft, () => new Deceit() },
                { SinCategory.Pride, () => new Pride() },
                { SinCategory.HeartAndMind, () => new WickedScheming() },
                { SinCategory.BodyAndExcess, () => new Debauchery() },
                { SinCategory.FamilyAndMarriage, () => new DishonoringParents() },
                { SinCategory.AuthorityAndWork, () => new Rebellion() },
                { SinCategory.Omission, () => new Indifference() },
                { SinCategory.Worldliness, () => new SelfSeeking() },
                { SinCategory.Leadership, () => new Hypocrisy() },
                { SinCategory.AgainstBelievers, () => new Malice() }
            };

        private static readonly Dictionary<Sin, Func<MoralConcept>> SinViceFactories =
            new Dictionary<Sin, Func<MoralConcept>>
            {
                { Sin.Blasphemy, () => new Blasphemy() },
                { Sin.Idolatry, () => new Idolatry() },
                { Sin.Sorcery, () => new Sorcery() },
                { Sin.SexualImmorality, () => new SexualImmorality() },
                { Sin.Pride, () => new Pride() },
                { Sin.Greed, () => new Greed() },
                { Sin.Lust, () => new Lust() },
                { Sin.Wrath, () => new FitsOfRage() },
                { Sin.Envy, () => new Envy() },
                { Sin.Gluttony, () => new Gluttony() },
                { Sin.Sloth, () => new Sloth() },
                { Sin.Deceit, () => new Deceit() },
                { Sin.Theft, () => new Theft() },
                { Sin.Murder, () => new Murder() }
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
        public SinEntry Entry { get; }

        /// <summary>The grounding vice's gravity.</summary>
        public override Gravity Gravity => GroundingVice.Gravity;

        /// <summary>The engine's existing vice this sin is grounded in.</summary>
        public MoralConcept GroundingVice { get; }

        /// <summary>The stable id's name.</summary>
        public override string Name => Entry.Id.ToString();

        /// <summary>The entry's first Scripture reference; all of them are on <see cref="SinEntry.References"/>.</summary>
        public override string Scripture => Entry.References[0].ToString();

        /// <summary>
        /// The engine's vice for a coarse moderation sin.
        /// </summary>
        /// <param name="sin">The coarse sin.</param>
        /// <returns>The vice.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown for an undefined value.</exception>
        public static MoralConcept ViceFor(Sin sin)
        {
            if (!SinViceFactories.TryGetValue(sin, out Func<MoralConcept>? factory))
            {
                throw new ArgumentOutOfRangeException(nameof(sin), sin, "No vice is defined for this Sin.");
            }

            return factory();
        }

        /// <summary>
        /// The engine's vice for a sin category.
        /// </summary>
        /// <param name="category">The category.</param>
        /// <returns>The vice.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown for an undefined value.</exception>
        public static MoralConcept ViceFor(SinCategory category)
        {
            if (!CategoryViceFactories.TryGetValue(category, out Func<MoralConcept>? factory))
            {
                throw new ArgumentOutOfRangeException(nameof(category), category, "No vice is defined for this category.");
            }

            return factory();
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
