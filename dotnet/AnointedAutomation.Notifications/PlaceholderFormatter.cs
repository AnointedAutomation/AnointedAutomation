// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;

namespace AnointedAutomation.Notifications
{
    /// <summary>
    /// Replaces <c>{{name}}</c> placeholders with <c>values[name]</c> for a channel.
    /// </summary>
    public sealed class PlaceholderFormatter : INotificationFormatter
    {
        private readonly string template;

        /// <summary>
        /// Creates a formatter for <paramref name="channel"/> using <paramref name="template"/>.
        /// </summary>
        /// <param name="channel">The channel this formatter produces text for.</param>
        /// <param name="template">The template containing <c>{{name}}</c> placeholders.</param>
        /// <exception cref="ArgumentNullException"><paramref name="channel"/> or <paramref name="template"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="template"/> contains an unclosed <c>{{</c>.</exception>
        public PlaceholderFormatter(string channel, string template)
        {
            Channel = channel ?? throw new ArgumentNullException(nameof(channel));

            if (template == null)
            {
                throw new ArgumentNullException(nameof(template));
            }

            if (HasUnclosedPlaceholder(template))
            {
                throw new ArgumentException("Template contains an unclosed '{{'.", nameof(template));
            }

            this.template = template;
        }

        /// <summary>
        /// The channel this formatter produces text for.
        /// </summary>
        public string Channel { get; }

        /// <summary>
        /// Formats <paramref name="message"/> for <see cref="Channel"/>.
        /// </summary>
        /// <param name="message">The message to format.</param>
        /// <returns>A succeeded result with the formatted text, or a failed result listing every missing placeholder name.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="message"/> is null.</exception>
        public FormatResult Format(NotificationMessage message)
        {
            if (message == null)
            {
                throw new ArgumentNullException(nameof(message));
            }

            List<string> missing = new List<string>();
            HashSet<string> missingSet = new HashSet<string>(StringComparer.Ordinal);
            StringBuilder output = new StringBuilder();

            int index = 0;
            while (index < this.template.Length)
            {
                int start = this.template.IndexOf("{{", index, StringComparison.Ordinal);
                if (start < 0)
                {
                    output.Append(this.template, index, this.template.Length - index);
                    break;
                }

                output.Append(this.template, index, start - index);

                int end = this.template.IndexOf("}}", start + 2, StringComparison.Ordinal);
                if (end < 0)
                {
                    output.Append(this.template, start, this.template.Length - start);
                    break;
                }

                string name = this.template.Substring(start + 2, end - start - 2);

                if (message.Values.TryGetValue(name, out string? value) && value != null)
                {
                    output.Append(value);
                }
                else
                {
                    if (missingSet.Add(name))
                    {
                        missing.Add(name);
                    }
                }

                index = end + 2;
            }

            if (missing.Count > 0)
            {
                return new FormatResult(false, null, missing);
            }

            return new FormatResult(true, output.ToString(), new List<string>());
        }

        /// <summary>Decides whether a template opens a placeholder that it never closes.</summary>
        /// <param name="template">The template text.</param>
        /// <returns>True when a placeholder is left unclosed.</returns>
        private static bool HasUnclosedPlaceholder(string template)
        {
            int index = 0;
            while (index < template.Length)
            {
                int start = template.IndexOf("{{", index, StringComparison.Ordinal);
                if (start < 0)
                {
                    return false;
                }

                int end = template.IndexOf("}}", start + 2, StringComparison.Ordinal);
                if (end < 0)
                {
                    return true;
                }

                index = end + 2;
            }

            return false;
        }
    }
}
