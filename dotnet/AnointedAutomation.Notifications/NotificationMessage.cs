// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace AnointedAutomation.Notifications
{
    /// <summary>
    /// A channel-independent notification message: an id, a recipient, a template id, caller-supplied values and metadata.
    /// </summary>
    public sealed class NotificationMessage
    {
        /// <summary>
        /// Creates a message. Null dictionaries throw; blank strings are allowed so validation can report them.
        /// </summary>
        /// <param name="messageId">The caller-assigned message id.</param>
        /// <param name="recipientId">The recipient the message is addressed to.</param>
        /// <param name="templateId">The template id used to format the message per channel.</param>
        /// <param name="values">Caller-supplied template values, keyed by placeholder name.</param>
        /// <param name="metadata">Caller-supplied metadata, keyed by name.</param>
        /// <exception cref="ArgumentNullException"><paramref name="messageId"/>, <paramref name="recipientId"/>, <paramref name="templateId"/>, <paramref name="values"/> or <paramref name="metadata"/> is null.</exception>
        public NotificationMessage(string messageId, string recipientId, string templateId, IReadOnlyDictionary<string, string> values, IReadOnlyDictionary<string, string> metadata)
        {
            MessageId = messageId ?? throw new ArgumentNullException(nameof(messageId));
            RecipientId = recipientId ?? throw new ArgumentNullException(nameof(recipientId));
            TemplateId = templateId ?? throw new ArgumentNullException(nameof(templateId));
            if (values == null)
            {
                throw new ArgumentNullException(nameof(values));
            }

            if (metadata == null)
            {
                throw new ArgumentNullException(nameof(metadata));
            }

            Values = new ReadOnlyDictionary<string, string>(new Dictionary<string, string>(values, StringComparer.Ordinal));
            Metadata = new ReadOnlyDictionary<string, string>(new Dictionary<string, string>(metadata, StringComparer.Ordinal));
        }

        /// <summary>
        /// The caller-assigned message id.
        /// </summary>
        public string MessageId { get; }

        /// <summary>
        /// Caller-supplied metadata, keyed by name.
        /// </summary>
        public IReadOnlyDictionary<string, string> Metadata { get; }

        /// <summary>
        /// The recipient the message is addressed to.
        /// </summary>
        public string RecipientId { get; }

        /// <summary>
        /// The template id used to format the message per channel.
        /// </summary>
        public string TemplateId { get; }

        /// <summary>
        /// Caller-supplied template values, keyed by placeholder name.
        /// </summary>
        public IReadOnlyDictionary<string, string> Values { get; }
    }
}
