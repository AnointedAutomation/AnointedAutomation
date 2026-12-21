// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Notifications
{
    /// <summary>
    /// The result of formatting a notification message for a channel.
    /// </summary>
    public sealed class FormatResult
    {
        /// <summary>
        /// Creates a result.
        /// </summary>
        /// <param name="succeeded">Whether formatting succeeded with no missing values.</param>
        /// <param name="text">The formatted text when <paramref name="succeeded"/> is true; null when it failed.</param>
        /// <param name="missingValues">The placeholder names missing from the message values.</param>
        /// <exception cref="ArgumentNullException"><paramref name="missingValues"/> is null.</exception>
        public FormatResult(bool succeeded, string? text, IReadOnlyList<string> missingValues)
        {
            Succeeded = succeeded;
            Text = text;
            MissingValues = missingValues ?? throw new ArgumentNullException(nameof(missingValues));
        }

        /// <summary>
        /// The placeholder names missing from the message values, empty when <see cref="Succeeded"/> is true.
        /// </summary>
        public IReadOnlyList<string> MissingValues { get; }

        /// <summary>
        /// Whether formatting succeeded with no missing values.
        /// </summary>
        public bool Succeeded { get; }

        /// <summary>
        /// The formatted text when <see cref="Succeeded"/> is true; null when it failed.
        /// </summary>
        public string? Text { get; }
    }
}
