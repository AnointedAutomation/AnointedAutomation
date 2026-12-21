// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Notifications
{
    /// <summary>
    /// Formats a notification message for a single channel.
    /// </summary>
    public interface INotificationFormatter
    {
        /// <summary>
        /// The channel this formatter produces text for.
        /// </summary>
        string Channel { get; }

        /// <summary>
        /// Formats <paramref name="message"/> for this channel.
        /// </summary>
        /// <param name="message">The message to format.</param>
        /// <returns>The formatting result for this channel.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="message"/> is null.</exception>
        FormatResult Format(NotificationMessage message);
    }
}
