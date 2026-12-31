// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnointedAutomation.Notifications
{
    /// <summary>
    /// Resolves one delivery channel for a recipient from preferences, exclusions and an ordered fallback list.
    /// </summary>
    public static class RouteResolver
    {
        /// <summary>
        /// Resolves the first eligible channel: preferred channels in recipient order, then the fallback order,
        /// skipping excluded and unavailable channels and removing duplicates while keeping the first.
        /// </summary>
        /// <param name="preferences">The recipient's preferences and exclusions.</param>
        /// <param name="availableChannelsInFallbackOrder">The caller's fallback channels, in order.</param>
        /// <returns>A resolution with one channel or <c>NoEligibleChannel</c> with a null channel.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="preferences"/> or <paramref name="availableChannelsInFallbackOrder"/> is null.</exception>
        public static RouteResolution Resolve(RecipientPreferences preferences, IReadOnlyList<string> availableChannelsInFallbackOrder)
        {
            if (preferences == null)
            {
                throw new ArgumentNullException(nameof(preferences));
            }

            if (availableChannelsInFallbackOrder == null)
            {
                throw new ArgumentNullException(nameof(availableChannelsInFallbackOrder));
            }

            HashSet<string> remaining = new HashSet<string>(
                availableChannelsInFallbackOrder.Where(channel => channel != null), StringComparer.Ordinal);
            remaining.ExceptWith(preferences.ExcludedChannels);

            List<string> considered = new List<string>();
            AppendEligible(preferences.PreferredChannels, remaining, considered);
            bool hasPreferred = considered.Count > 0;
            AppendEligible(availableChannelsInFallbackOrder, remaining, considered);

            if (considered.Count == 0)
            {
                return new RouteResolution(null, RouteOutcome.NoEligibleChannel, considered);
            }

            RouteOutcome outcome = hasPreferred ? RouteOutcome.Preferred : RouteOutcome.Fallback;
            return new RouteResolution(considered[0], outcome, considered);
        }

        /// <summary>Consume each eligible channel at its first appearance in either sequence.</summary>
        /// <param name="channels">The channels to consider, in preference order.</param>
        /// <param name="remaining">The channels still available; those taken are removed.</param>
        /// <param name="considered">Receives the channels taken.</param>
        private static void AppendEligible(IEnumerable<string> channels, HashSet<string> remaining, List<string> considered)
        {
            considered.AddRange(channels.Where(remaining.Remove));
        }
    }
}
