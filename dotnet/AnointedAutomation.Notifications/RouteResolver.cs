// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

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

            HashSet<string> available = new HashSet<string>(StringComparer.Ordinal);
            foreach (string channel in availableChannelsInFallbackOrder)
            {
                if (channel != null)
                {
                    available.Add(channel);
                }
            }

            HashSet<string> excluded = new HashSet<string>(StringComparer.Ordinal);
            foreach (string channel in preferences.ExcludedChannels)
            {
                if (channel != null)
                {
                    excluded.Add(channel);
                }
            }

            List<string> considered = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);

            string? channelResult = null;
            RouteOutcome outcome = RouteOutcome.NoEligibleChannel;

            foreach (string channel in preferences.PreferredChannels)
            {
                if (IsEligible(channel, excluded, available, seen))
                {
                    considered.Add(channel);
                    seen.Add(channel);
                    if (channelResult == null)
                    {
                        channelResult = channel;
                        outcome = RouteOutcome.Preferred;
                    }
                }
            }

            foreach (string channel in availableChannelsInFallbackOrder)
            {
                if (IsEligible(channel, excluded, available, seen))
                {
                    considered.Add(channel);
                    seen.Add(channel);
                    if (channelResult == null)
                    {
                        channelResult = channel;
                        outcome = RouteOutcome.Fallback;
                    }
                }
            }

            return new RouteResolution(channelResult, outcome, considered);
        }

        private static bool IsEligible(string? channel, HashSet<string> excluded, HashSet<string> available, HashSet<string> seen)
        {
            return channel != null
                && !excluded.Contains(channel)
                && available.Contains(channel)
                && !seen.Contains(channel);
        }
    }
}
