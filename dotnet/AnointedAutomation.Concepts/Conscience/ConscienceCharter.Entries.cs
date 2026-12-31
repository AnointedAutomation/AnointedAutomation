// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using System.Collections.Generic;

namespace AnointedAutomation.Concepts.Conscience
{
    /// <summary>
    /// The charter facets, one per <see cref="CharterFacetId"/> except <see cref="CharterFacetId.Unknown"/>:
    /// Matthew 22:37-40 for the two tenets, 1 Corinthians 13:1-13 (NASB 1995) trait by trait, and John 3:16 for
    /// sacrificial giving. Each trait names the existing <see cref="Love"/> member that models it, so no
    /// second love model is introduced.
    /// </summary>
    public static partial class ConscienceCharter
    {
        /// <summary>
        /// Builds every charter facet in id order.
        /// </summary>
        /// <returns>The facets.</returns>
        private static List<CharterFacet> BuildFacets()
        {
            List<CharterFacet> facets = new List<CharterFacet>(20);

            // 1 Corinthians 13:1-3: an action that is correct or skilful but loveless fails.
            facets.Add(new CharterFacet(
                CharterFacetId.LovelessGiftsAreNothing,
                Tenet.LoveGod,
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 1, 3),
                "Is this action done in love, not only correct or skilful?",
                null,
                new[] { VirtueId.Love },
                new SinId[0]));

            // 1 Corinthians 13:4-7: the traits, each a testable love facet.
            facets.Add(new CharterFacet(
                CharterFacetId.SuffersLong,
                Tenet.LoveNeighbor,
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 4, 0),
                "Does it bear with others' slowness or faults instead of forcing them?",
                nameof(Love.patient),
                new[] { VirtueId.Patience },
                new SinId[0]));

            facets.Add(new CharterFacet(
                CharterFacetId.IsKind,
                Tenet.LoveNeighbor,
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 4, 0),
                "Is it kind to everyone it affects?",
                nameof(Love.kind),
                new[] { VirtueId.Kindness },
                new[] { SinId.WoundingSomeoneHurtingSomeone }));

            facets.Add(new CharterFacet(
                CharterFacetId.EnviesNot,
                Tenet.LoveNeighbor,
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 4, 0),
                "Is it free of envy or rivalry toward another?",
                nameof(Love.envious),
                new[] { VirtueId.Contentment },
                new[] { SinId.CovetousnessDesireNeighborsThings }));

            facets.Add(new CharterFacet(
                CharterFacetId.VauntsNotItself,
                Tenet.LoveGod,
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 4, 0),
                "Is it free of boasting or self-promotion at another's expense?",
                nameof(Love.boastful),
                new[] { VirtueId.Humility },
                new SinId[0]));

            facets.Add(new CharterFacet(
                CharterFacetId.NotPuffedUp,
                Tenet.LoveGod,
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 4, 0),
                "Is it free of pride?",
                nameof(Love.proud),
                new[] { VirtueId.Humility },
                new SinId[0]));

            facets.Add(new CharterFacet(
                CharterFacetId.BehavesSeemly,
                Tenet.LoveNeighbor,
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 5, 0),
                "Is it courteous and proper toward the people it reaches?",
                nameof(Love.rude),
                new[] { VirtueId.Gentleness },
                new SinId[0]));

            facets.Add(new CharterFacet(
                CharterFacetId.SeeksNotHerOwn,
                Tenet.LoveNeighbor,
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 5, 0),
                "Does it avoid seeking our own gain at someone else's cost?",
                nameof(Love.selfSeeking),
                new[] { VirtueId.Generosity },
                new[] { SinId.DefraudingOthers, SinId.Extortion }));

            facets.Add(new CharterFacet(
                CharterFacetId.NotEasilyProvoked,
                Tenet.LoveNeighbor,
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 5, 0),
                "Is it calm, not pressuring, aggressive or retaliatory?",
                nameof(Love.easilyAngered),
                new[] { VirtueId.SelfControl },
                new SinId[0]));

            facets.Add(new CharterFacet(
                CharterFacetId.ThinksNoEvil,
                Tenet.LoveNeighbor,
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 5, 0),
                "Does it assume good of others and keep no record of wrongs?",
                nameof(Love.keepsRecordOfWrongs),
                new[] { VirtueId.Forgiveness },
                new SinId[0]));

            facets.Add(new CharterFacet(
                CharterFacetId.RejoicesNotInIniquity,
                Tenet.LoveGod,
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 6, 0),
                "Does it avoid taking part in or profiting from wrongdoing?",
                nameof(Love.delightsInEvil),
                new[] { VirtueId.Righteousness },
                new[] { SinId.WorkingDeceit }));

            facets.Add(new CharterFacet(
                CharterFacetId.RejoicesInTheTruth,
                Tenet.LoveGod,
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 6, 0),
                "Is it honest, with nothing false or hidden?",
                nameof(Love.rejoicesWithTruth),
                new[] { VirtueId.RejoicingInTruth },
                new[] { SinId.LiesLying, SinId.BeingAFalseWitness, SinId.GivingAFalseReport }));

            facets.Add(new CharterFacet(
                CharterFacetId.BearsAllThings,
                Tenet.LoveNeighbor,
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 7, 0),
                "Does it protect the people it affects?",
                nameof(Love.protects),
                new[] { VirtueId.Protection },
                new[] { SinId.OppressingTheWidowOrFatherlessChild }));

            facets.Add(new CharterFacet(
                CharterFacetId.BelievesAllThings,
                Tenet.LoveNeighbor,
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 7, 0),
                "Does it trust others in good faith?",
                nameof(Love.trusts),
                new[] { VirtueId.Trust },
                new SinId[0]));

            facets.Add(new CharterFacet(
                CharterFacetId.HopesAllThings,
                Tenet.LoveNeighbor,
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 7, 0),
                "Does it leave others room to do good?",
                nameof(Love.hopeful),
                new[] { VirtueId.Trust },
                new SinId[0]));

            facets.Add(new CharterFacet(
                CharterFacetId.EnduresAllThings,
                Tenet.LoveNeighbor,
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 7, 0),
                "Does it keep faith with others when it costs us?",
                nameof(Love.perseveres),
                new[] { VirtueId.Endurance },
                new SinId[0]));

            // 1 Corinthians 13:8-12: love never fails, and knowledge is partial, so an agent says what it does not know.
            facets.Add(new CharterFacet(
                CharterFacetId.NeverFails,
                Tenet.LoveNeighbor,
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 8, 0),
                "Would this still be loving if every party knew everything about it?",
                null,
                new[] { VirtueId.Fidelity },
                new SinId[0]));

            facets.Add(new CharterFacet(
                CharterFacetId.KnowsInPart,
                Tenet.LoveGod,
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 9, 12),
                "Do we admit what we do not know about its effects?",
                null,
                new[] { VirtueId.Humility },
                new SinId[0]));

            // 1 Corinthians 13:13: love is the greatest, so it decides a conflict of values.
            facets.Add(new CharterFacet(
                CharterFacetId.GreatestIsLove,
                Tenet.LoveGod,
                new ScriptureReference(BibleBook.FirstCorinthians, 13, 13, 0),
                "When values conflict, does love decide?",
                null,
                new[] { VirtueId.Love },
                new SinId[0]));

            // John 3:16: love gives for the good of the other at a cost.
            facets.Add(new CharterFacet(
                CharterFacetId.GivesSacrificially,
                Tenet.LoveNeighbor,
                new ScriptureReference(BibleBook.John, 3, 16, 0),
                "Does it give for the good of the other, even at our cost?",
                null,
                new[] { VirtueId.SelfSacrifice },
                new[] { SinId.WithholdingWagesFromThePoor }));

            return facets;
        }
    }
}
