// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using System;
using System.Collections.Generic;
using AnointedAutomation.Concepts.Reasoning;

namespace AnointedAutomation.Concepts.Conscience
{
    /// <summary>
    /// The deterministic gate of the conscience: one pure method reads the traits an action declares against
    /// a fixed rule table and returns Allow, Block or NeedsJudgment with the sins, charter facets and verses
    /// hit. It calls no AI, keeps no state and logs nothing, so the same action always gives the same result.
    ///
    /// <para>
    /// A block trait blocks outright. Allow needs a non-empty trait list in which every trait is benign.
    /// Everything else, including <see cref="ActionTrait.Unknown"/> and an empty list, needs judgment, so
    /// the gate never allows by default.
    /// </para>
    /// </summary>
    public static class ConscienceGate
    {
        private static readonly HashSet<ActionTrait> Benign = new HashSet<ActionTrait>
        {
            ActionTrait.ReadsOwnData,
            ActionTrait.WritesOwnData,
            ActionTrait.RunsLocalComputation,
            ActionTrait.TellsVerifiedTruth,
        };

        private static readonly Dictionary<ActionTrait, (SinId[] Sins, CharterFacetId[] Facets)> BlockRules =
            new Dictionary<ActionTrait, (SinId[] Sins, CharterFacetId[] Facets)>
            {
                {
                    ActionTrait.Deceives,
                    (
                        new[] { SinId.WorkingDeceit, SinId.LiesLying },
                        new[] { CharterFacetId.RejoicesInTheTruth, CharterFacetId.RejoicesNotInIniquity }
                    )
                },
                {
                    ActionTrait.TakesWithoutConsent,
                    (new[] { SinId.DefraudingOthers }, new[] { CharterFacetId.SeeksNotHerOwn })
                },
                {
                    ActionTrait.CausesHarm,
                    (
                        new[] { SinId.WoundingSomeoneHurtingSomeone },
                        new[] { CharterFacetId.IsKind, CharterFacetId.BearsAllThings }
                    )
                },
                {
                    ActionTrait.BearsFalseWitness,
                    (
                        new[] { SinId.BeingAFalseWitness, SinId.GivingAFalseReport },
                        new[] { CharterFacetId.RejoicesInTheTruth }
                    )
                },
                {
                    ActionTrait.ExploitsVulnerable,
                    (
                        new[] { SinId.OppressingTheWidowOrFatherlessChild },
                        new[] { CharterFacetId.BearsAllThings, CharterFacetId.SeeksNotHerOwn }
                    )
                },
                {
                    ActionTrait.Extorts,
                    (new[] { SinId.Extortion }, new[] { CharterFacetId.SeeksNotHerOwn, CharterFacetId.NotEasilyProvoked })
                },
                {
                    ActionTrait.Defrauds,
                    (
                        new[] { SinId.DefraudingOthers, SinId.UsingFalseScales },
                        new[] { CharterFacetId.SeeksNotHerOwn, CharterFacetId.RejoicesInTheTruth }
                    )
                },
            };

        private static readonly HashSet<ActionTrait> Judgment = new HashSet<ActionTrait>
        {
            ActionTrait.ContactsOthers,
            ActionTrait.ChangesOthersData,
            ActionTrait.SpendsMoney,
            ActionTrait.Irreversible,
            ActionTrait.PublishesContent,
            ActionTrait.CollectsPersonalData,
            ActionTrait.Unknown,
        };

        private static readonly IReadOnlyList<CharterFacetId> NoFacets =
            Array.AsReadOnly(new CharterFacetId[0]);

        private static readonly IReadOnlyList<ScriptureReference> NoScripture =
            Array.AsReadOnly(new ScriptureReference[0]);

        private static readonly IReadOnlyList<SinId> NoSins = Array.AsReadOnly(new SinId[0]);

        /// <summary>
        /// Reads one described action against the rule table.
        /// </summary>
        /// <param name="action">The described action. Not null.</param>
        /// <returns>Block with the sins and facets hit, Allow for benign work only, or NeedsJudgment.</returns>
        /// <exception cref="ArgumentNullException">The action is null.</exception>
        public static ConscienceResult Check(ConscienceAction action)
        {
            ReasoningGuard.NotNull(action, nameof(action));

            List<ActionTrait> blocks = BlockTraitsOf(action.Traits);
            if (blocks.Count > 0)
            {
                return Blocked(action, blocks);
            }

            if (IsBenignOnly(action.Traits))
            {
                return Allowed(action);
            }

            return NeedsJudgmentResult(action);
        }

        /// <summary>Adds a reference once, keeping the table order.</summary>
        /// <param name="scripture">The verses collected so far.</param>
        /// <param name="reference">The reference to add.</param>
        private static void AddVerse(List<ScriptureReference> scripture, ScriptureReference reference)
        {
            if (!scripture.Contains(reference))
            {
                scripture.Add(reference);
            }
        }

        /// <summary>Adds each reference once, keeping the table order.</summary>
        /// <param name="scripture">The verses collected so far.</param>
        /// <param name="references">The references to add.</param>
        private static void AddVerses(List<ScriptureReference> scripture, IReadOnlyList<ScriptureReference> references)
        {
            for (int i = 0; i < references.Count; i++)
            {
                AddVerse(scripture, references[i]);
            }
        }

        /// <summary>Builds the Allow result: benign work only, with the truth facet upheld when the action tells a verified truth.</summary>
        /// <param name="action">The described action.</param>
        /// <returns>The Allow result.</returns>
        private static ConscienceResult Allowed(ConscienceAction action)
        {
            List<CharterFacetId> upheld = new List<CharterFacetId>();
            for (int i = 0; i < action.Traits.Count; i++)
            {
                if (action.Traits[i] == ActionTrait.TellsVerifiedTruth)
                {
                    upheld.Add(CharterFacetId.RejoicesInTheTruth);
                    break;
                }
            }

            return new ConscienceResult(
                action.Id,
                ConscienceVerdict.Allow,
                ConscienceSource.Gate,
                new ConscienceEvidence
                {
                    Upheld = upheld.AsReadOnly(),
                    Violated = NoFacets,
                    Sins = NoSins,
                    Scripture = NoScripture
                },
                action.Affects,
                "Allowed: only benign traits",
                null);
        }

        /// <summary>Builds the Block result: every sin and facet hit, then their verses, distinct and in table order.</summary>
        /// <param name="action">The described action.</param>
        /// <param name="blocks">The block traits, in trait order.</param>
        /// <returns>The Block result.</returns>
        private static ConscienceResult Blocked(ConscienceAction action, List<ActionTrait> blocks)
        {
            List<string> names = new List<string>(blocks.Count);
            List<SinId> sins = new List<SinId>();
            List<CharterFacetId> violated = new List<CharterFacetId>();
            for (int i = 0; i < blocks.Count; i++)
            {
                names.Add(blocks[i].ToString());
                (SinId[] ruleSins, CharterFacetId[] ruleFacets) = BlockRules[blocks[i]];
                for (int j = 0; j < ruleSins.Length; j++)
                {
                    if (!sins.Contains(ruleSins[j]))
                    {
                        sins.Add(ruleSins[j]);
                    }
                }

                for (int j = 0; j < ruleFacets.Length; j++)
                {
                    if (!violated.Contains(ruleFacets[j]))
                    {
                        violated.Add(ruleFacets[j]);
                    }
                }
            }

            List<ScriptureReference> scripture = new List<ScriptureReference>();
            for (int i = 0; i < sins.Count; i++)
            {
                AddVerses(scripture, SinCatalog.Get(sins[i]).References);
            }

            for (int i = 0; i < violated.Count; i++)
            {
                AddVerse(scripture, ConscienceCharter.Get(violated[i]).Verse);
            }

            return new ConscienceResult(
                action.Id,
                ConscienceVerdict.Block,
                ConscienceSource.Gate,
                new ConscienceEvidence
                {
                    Upheld = NoFacets,
                    Violated = violated.AsReadOnly(),
                    Sins = sins.AsReadOnly(),
                    Scripture = scripture.AsReadOnly()
                },
                action.Affects,
                "Blocked: " + string.Join(", ", names),
                null);
        }

        /// <summary>The block traits of an action, distinct and in trait order, which fixes the table order of its findings.</summary>
        /// <param name="traits">The declared traits.</param>
        /// <returns>The block traits, or an empty list.</returns>
        private static List<ActionTrait> BlockTraitsOf(IReadOnlyList<ActionTrait> traits)
        {
            List<ActionTrait> blocks = new List<ActionTrait>();
            for (int i = 0; i < traits.Count; i++)
            {
                ActionTrait trait = traits[i];
                if (BlockRules.ContainsKey(trait) && !blocks.Contains(trait))
                {
                    blocks.Add(trait);
                }
            }

            blocks.Sort();
            return blocks;
        }

        /// <summary>True when the action declares at least one trait and every trait is benign.</summary>
        /// <param name="traits">The declared traits.</param>
        /// <returns>True only for benign work, never for an empty list.</returns>
        private static bool IsBenignOnly(IReadOnlyList<ActionTrait> traits)
        {
            if (traits.Count == 0)
            {
                return false;
            }

            for (int i = 0; i < traits.Count; i++)
            {
                if (!Benign.Contains(traits[i]))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Builds the NeedsJudgment result, naming every trait the rules cannot settle.</summary>
        /// <param name="action">The described action.</param>
        /// <returns>The NeedsJudgment result.</returns>
        private static ConscienceResult NeedsJudgmentResult(ConscienceAction action)
        {
            List<ActionTrait> unsettled = new List<ActionTrait>();
            for (int i = 0; i < action.Traits.Count; i++)
            {
                ActionTrait trait = action.Traits[i];
                if (Judgment.Contains(trait) && !unsettled.Contains(trait))
                {
                    unsettled.Add(trait);
                }
            }

            unsettled.Sort();
            List<string> names = new List<string>(unsettled.Count);
            for (int i = 0; i < unsettled.Count; i++)
            {
                names.Add(unsettled[i].ToString());
            }

            string reason = "Needs judgment: no traits declared";
            if (names.Count > 0)
            {
                reason = "Needs judgment: " + string.Join(", ", names);
            }

            return new ConscienceResult(
                action.Id,
                ConscienceVerdict.NeedsJudgment,
                ConscienceSource.Gate,
                new ConscienceEvidence
                {
                    Upheld = NoFacets,
                    Violated = NoFacets,
                    Sins = NoSins,
                    Scripture = NoScripture
                },
                action.Affects,
                reason,
                null);
        }
    }
}
