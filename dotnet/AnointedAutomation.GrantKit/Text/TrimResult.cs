// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.GrantKit.Text
{
    /// <summary>The text a limit left, what it took away, and whether it took anything. Immutable.</summary>
    public sealed class TrimResult
    {
        /// <summary>Creates a trim result.</summary>
        /// <param name="text">The text that fits the limit.</param>
        /// <param name="removedText">The text the limit took away, or null when it took nothing.</param>
        /// <param name="trimmed">True when the limit took something away.</param>
        /// <exception cref="ArgumentNullException">The text is null.</exception>
        /// <exception cref="ArgumentException">The trimmed flag and the removed text disagree.</exception>
        public TrimResult(string text, string? removedText, bool trimmed)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }
            if (trimmed && removedText == null)
            {
                throw new ArgumentException(
                    "A trimmed result names the text it removed.",
                    nameof(removedText));
            }
            if (!trimmed && removedText != null)
            {
                throw new ArgumentException(
                    "A result that removed nothing carries no removed text.",
                    nameof(removedText));
            }
            Text = text;
            RemovedText = removedText;
            this.trimmed = trimmed;
        }

        /// <summary>The text that fits the limit.</summary>
        public string Text { get; }

        /// <summary>The text the limit took away, or null when it took nothing.</summary>
        public string? RemovedText { get; }

        /// <summary>True when the limit took something away.</summary>
        public bool trimmed { get; }
    }
}
