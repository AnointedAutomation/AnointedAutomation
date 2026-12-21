// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.DataQuality
{
    /// <summary>
    /// Removes leading and trailing whitespace from a value. Idempotent: trimming twice gives the same result as once.
    /// </summary>
    public sealed class TrimNormalizer : INormalizer
    {
        /// <summary>Gets the short name of this normalizer: <c>trim</c>.</summary>
        public string Name
        {
            get { return "trim"; }
        }

        /// <summary>
        /// Removes leading and trailing whitespace.
        /// </summary>
        /// <param name="value">The value to trim, or null.</param>
        /// <returns>The trimmed value, or null when <paramref name="value"/> is null.</returns>
        public string? Normalize(string? value)
        {
            if (value == null)
            {
                return null;
            }

            return value.Trim();
        }
    }
}
