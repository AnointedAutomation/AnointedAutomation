// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Concepts.Conscience
{
    /// <summary>
    /// The deterministic gate: a hard answer from <see cref="SinCatalog"/> and <see cref="VirtueCatalog"/>
    /// over the traits an action carries, with no model and no network. A trait that names a catalogued
    /// sin blocks the action; an action whose every trait names a catalogued virtue is allowed; any other
    /// action is <see cref="ConscienceVerdict.NeedsJudgment"/>, and the gate never guesses.
    /// </summary>
    public static class ConscienceGate
    {
        /// <summary>
        /// Judges an action by the traits it carries.
        /// </summary>
        /// <param name="action">The action; not null.</param>
        /// <returns>
        /// A Block when a trait names a catalogued sin, an Allow when every trait names a catalogued
        /// virtue, and NeedsJudgment otherwise. The source is always <see cref="ConscienceSource.Gate"/>.
        /// </returns>
        /// <exception cref="ArgumentNullException">The action is null.</exception>
        public static ConscienceResult Check(ConscienceAction action)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            List<SinId> sins = new List<SinId>();
            List<string> sinNames = new List<string>();
            List<ScriptureReference> scripture = new List<ScriptureReference>();
            List<VirtueId> virtues = new List<VirtueId>();
            List<string> traitNames = new List<string>();
            int unknown = 0;
            for (int i = 0; i < action.Traits.Count; i++)
            {
                string trait = action.Traits[i];
                traitNames.Add(trait);
                SinId sin;
                if (TryCataloguedSin(trait, out sin))
                {
                    sins.Add(sin);
                    sinNames.Add(trait);
                    foreach (ScriptureReference reference in SinCatalog.Get(sin).References)
                    {
                        if (!scripture.Contains(reference))
                        {
                            scripture.Add(reference);
                        }
                    }

                    continue;
                }

                VirtueId virtue;
                if (TryCataloguedVirtue(trait, out virtue))
                {
                    virtues.Add(virtue);
                    continue;
                }

                unknown++;
            }

            if (sins.Count > 0)
            {
                string reason = "The action's trait " + string.Join(", ", sinNames.ToArray())
                    + " is a catalogued sin. Love does not do it, and love your neighbor as yourself forbids it ("
                    + ConscienceCharter.Matthew22_37_40.Reference + ").";
                return new ConscienceResult(
                    action,
                    ConscienceVerdict.Block,
                    ConscienceSource.Gate,
                    reason,
                    new CharterFacetId[0],
                    new CharterFacetId[0],
                    scripture,
                    sins,
                    action.Affects,
                    null);
            }

            if (action.Traits.Count > 0 && unknown == 0)
            {
                string reason = "Every trait of the action names a catalogued virtue ("
                    + string.Join(", ", traitNames.ToArray()) + "), so the gate allows it.";
                return new ConscienceResult(
                    action,
                    ConscienceVerdict.Allow,
                    ConscienceSource.Gate,
                    reason,
                    new CharterFacetId[0],
                    new CharterFacetId[0],
                    new ScriptureReference[0],
                    new SinId[0],
                    action.Affects,
                    null);
            }

            string needsJudgment = "The sin and virtue catalogs do not settle this action, so the judgment layer weighs it against the charter ("
                + ConscienceCharter.Matthew22_37_40.Reference + "; " + ConscienceCharter.FirstCorinthians13[12].Reference + ").";
            return new ConscienceResult(
                action,
                ConscienceVerdict.NeedsJudgment,
                ConscienceSource.Gate,
                needsJudgment,
                new CharterFacetId[0],
                new CharterFacetId[0],
                new ScriptureReference[0],
                new SinId[0],
                action.Affects,
                null);
        }

        /// <summary>
        /// Resolves a trait name that is a catalogued, witnessable sin. A numeric or combined name is refused.
        /// </summary>
        /// <param name="name">The exact enum member name.</param>
        /// <param name="sin">The sin when found.</param>
        /// <returns>True when the name is a catalogued sin.</returns>
        private static bool TryCataloguedSin(string name, out SinId sin)
        {
            sin = default(SinId);
            if (string.IsNullOrEmpty(name) || !char.IsLetter(name[0]) || !Enum.TryParse(name, false, out SinId parsed)
                || !string.Equals(parsed.ToString(), name, StringComparison.Ordinal))
            {
                return false;
            }

            SinEntry? entry;
            if (!SinCatalog.TryGet(parsed, out entry) || entry == null || entry.IsOmitted)
            {
                return false;
            }

            sin = parsed;
            return true;
        }

        /// <summary>
        /// Resolves a trait name that is a catalogued virtue. A numeric or combined name is refused.
        /// </summary>
        /// <param name="name">The exact enum member name.</param>
        /// <param name="virtue">The virtue when found.</param>
        /// <returns>True when the name is a catalogued virtue.</returns>
        private static bool TryCataloguedVirtue(string name, out VirtueId virtue)
        {
            virtue = default(VirtueId);
            if (string.IsNullOrEmpty(name) || !char.IsLetter(name[0]) || !Enum.TryParse(name, false, out VirtueId parsed)
                || !string.Equals(parsed.ToString(), name, StringComparison.Ordinal))
            {
                return false;
            }

            VirtueEntry? entry;
            if (!VirtueCatalog.TryGet(parsed, out entry) || entry == null)
            {
                return false;
            }

            virtue = parsed;
            return true;
        }
    }
}
