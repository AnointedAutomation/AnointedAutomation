// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Text;

namespace AnointedAutomation.DataQuality
{
    /// <summary>
    /// Trims a value and replaces every run of whitespace inside it with a single space. Idempotent: applying it
    /// twice gives the same result as once.
    /// </summary>
    public sealed class WhitespaceCollapseNormalizer : INormalizer
    {
        /// <summary>Gets the short name of this normalizer: <c>whitespace-collapse</c>.</summary>
        public string Name
        {
            get { return "whitespace-collapse"; }
        }

        /// <summary>
        /// Trims the value and collapses each internal whitespace run to one space.
        /// </summary>
        /// <param name="value">The value to collapse, or null.</param>
        /// <returns>The collapsed value, or null when <paramref name="value"/> is null.</returns>
        public string? Normalize(string? value)
        {
            if (value == null)
            {
                return null;
            }

            string trimmed = value.Trim();
            StringBuilder builder = new StringBuilder(trimmed.Length);
            bool inWhitespace = false;
            for (int index = 0; index < trimmed.Length; index++)
            {
                char character = trimmed[index];
                if (char.IsWhiteSpace(character))
                {
                    if (!inWhitespace)
                    {
                        builder.Append(' ');
                        inWhitespace = true;
                    }

                    continue;
                }

                builder.Append(character);
                inWhitespace = false;
            }

            return builder.ToString();
        }
    }
}
