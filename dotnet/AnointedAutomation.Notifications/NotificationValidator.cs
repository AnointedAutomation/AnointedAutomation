// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Notifications
{

    /// <summary>
    /// Validates a notification message and returns findings for incomplete data; it never throws for bad data.
    /// </summary>
    public static class NotificationValidator
    {
        /// <summary>
        /// Validates <paramref name="message"/> and returns a finding for each blank required field.
        /// </summary>
        /// <param name="message">The message to validate.</param>
        /// <returns>A finding for each blank required field, or an empty list when the message is complete.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="message"/> is null.</exception>
        public static IReadOnlyList<NotificationFinding> Validate(NotificationMessage message)
        {
            if (message == null)
            {
                throw new ArgumentNullException(nameof(message));
            }

            List<NotificationFinding> findings = new List<NotificationFinding>();

            if (string.IsNullOrWhiteSpace(message.MessageId))
            {
                findings.Add(new NotificationFinding("MessageId"));
            }

            if (string.IsNullOrWhiteSpace(message.RecipientId))
            {
                findings.Add(new NotificationFinding("RecipientId"));
            }

            if (string.IsNullOrWhiteSpace(message.TemplateId))
            {
                findings.Add(new NotificationFinding("TemplateId"));
            }

            return findings;
        }
    }
}
