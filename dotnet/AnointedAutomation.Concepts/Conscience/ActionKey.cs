// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace AnointedAutomation.Concepts.Conscience
{
    /// <summary>
    /// The stable key of an action's content, without its <see cref="ConscienceAction.Id"/>, so the same
    /// action judged twice never costs a second model call. The canonical string is five lines (actor,
    /// description, intent, sorted traits, sorted affects) hashed with SHA-256 to lowercase hex.
    /// </summary>
    public static class ActionKey
    {
        /// <summary>
        /// Computes the key.
        /// </summary>
        /// <param name="action">The action; not null.</param>
        /// <returns>The lowercase SHA-256 hex of the canonical string.</returns>
        /// <exception cref="ArgumentNullException">The action is null.</exception>
        public static string For(ConscienceAction action)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            List<string> traits = new List<string>();
            for (int i = 0; i < action.Traits.Count; i++)
            {
                traits.Add(action.Traits[i].ToString());
            }

            traits.Sort(StringComparer.Ordinal);
            List<string> affects = new List<string>();
            for (int i = 0; i < action.Affects.Count; i++)
            {
                Neighbor neighbor = action.Affects[i];
                affects.Add(neighbor.Agent.Id + "|" + neighbor.Effect + "|" + (neighbor.isDirect ? "true" : "false"));
            }

            affects.Sort(StringComparer.Ordinal);
            StringBuilder canonical = new StringBuilder();
            canonical.Append("actor:").Append(action.Actor.Id).Append('\n');
            canonical.Append("description:").Append(action.Description).Append('\n');
            canonical.Append("intent:").Append(action.Intent).Append('\n');
            canonical.Append("traits:").Append(string.Join(",", traits.ToArray())).Append('\n');
            canonical.Append("affects:").Append(string.Join(";", affects.ToArray()));
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(canonical.ToString()));
            return Convert.ToHexStringLower(hash);
        }
    }
}
