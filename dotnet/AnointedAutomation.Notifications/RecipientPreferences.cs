// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace AnointedAutomation.Notifications
{
    /// <summary>
    /// A recipient's channel preferences and exclusions.
    /// </summary>
    public sealed class RecipientPreferences
    {

        /// <summary>
        /// Creates preferences. Null arguments throw.
        /// </summary>
        /// <param name="recipientId">The recipient id.</param>
        /// <param name="preferredChannels">The recipient's preferred channels, in order.</param>
        /// <param name="excludedChannels">Channels the recipient excluded.</param>
        /// <exception cref="ArgumentNullException"><paramref name="recipientId"/>, <paramref name="preferredChannels"/> or <paramref name="excludedChannels"/> is null.</exception>
        public RecipientPreferences(string recipientId, IReadOnlyList<string> preferredChannels, IReadOnlyCollection<string> excludedChannels)
        {
            RecipientId = recipientId ?? throw new ArgumentNullException(nameof(recipientId));
            if (preferredChannels == null)
            {
                throw new ArgumentNullException(nameof(preferredChannels));
            }

            if (excludedChannels == null)
            {
                throw new ArgumentNullException(nameof(excludedChannels));
            }

            PreferredChannels = new ReadOnlyCollection<string>(new List<string>(preferredChannels));
            ExcludedChannels = new ReadOnlyCollection<string>(new List<string>(excludedChannels));
        }

        /// <summary>
        /// Channels the recipient excluded; never chosen even if available or preferred.
        /// </summary>
        public IReadOnlyCollection<string> ExcludedChannels { get; }

        /// <summary>
        /// The recipient's preferred channels, in order.
        /// </summary>
        public IReadOnlyList<string> PreferredChannels { get; }
        /// <summary>
        /// The recipient id.
        /// </summary>
        public string RecipientId { get; }
    }
}
