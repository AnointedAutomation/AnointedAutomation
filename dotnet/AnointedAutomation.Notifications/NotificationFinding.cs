// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Notifications
{
    /// <summary>
    /// A single validation finding for a notification message.
    /// </summary>
    public sealed class NotificationFinding
    {
        /// <summary>
        /// Creates a finding for a field.
        /// </summary>
        /// <param name="field">The message field the finding is about.</param>
        /// <exception cref="ArgumentNullException"><paramref name="field"/> is null.</exception>
        public NotificationFinding(string field)
        {
            Field = field ?? throw new ArgumentNullException(nameof(field));
        }

        /// <summary>
        /// The finding code, always <c>required</c>.
        /// </summary>
        public string Code { get; } = "required";

        /// <summary>
        /// The message field the finding is about.
        /// </summary>
        public string Field { get; }
    }
}
