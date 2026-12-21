// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Notifications
{
    /// <summary>
    /// The result of resolving a delivery channel for a recipient.
    /// </summary>
    public sealed class RouteResolution
    {
        /// <summary>
        /// Creates a resolution.
        /// </summary>
        /// <param name="channel">The resolved channel, or null when no channel is eligible.</param>
        /// <param name="outcome">Whether the channel came from the preferred list, the fallback list, or no channel is eligible.</param>
        /// <param name="considered">The eligible channels considered, in resolution order, without duplicates.</param>
        /// <exception cref="ArgumentNullException"><paramref name="considered"/> is null.</exception>
        public RouteResolution(string? channel, RouteOutcome outcome, IReadOnlyList<string> considered)
        {
            Channel = channel;
            Outcome = outcome;
            Considered = considered ?? throw new ArgumentNullException(nameof(considered));
        }

        /// <summary>
        /// The resolved channel, or null when no channel is eligible.
        /// </summary>
        public string? Channel { get; }

        /// <summary>
        /// The eligible channels considered, in resolution order, without duplicates.
        /// </summary>
        public IReadOnlyList<string> Considered { get; }

        /// <summary>
        /// Whether the channel came from the preferred list, the fallback list, or no channel is eligible.
        /// </summary>
        public RouteOutcome Outcome { get; }
    }
}
