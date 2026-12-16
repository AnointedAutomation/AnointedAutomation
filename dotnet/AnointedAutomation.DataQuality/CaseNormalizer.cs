// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.DataQuality
{
    /// <summary>
    /// Changes the letter case of a value with the invariant culture. Idempotent: applying it twice gives the same
    /// result as once.
    /// </summary>
    public sealed class CaseNormalizer : INormalizer
    {
        /// <summary>The configured case mode.</summary>
        private readonly CaseMode caseMode;

        /// <summary>
        /// Creates a normalizer that changes letter case with the invariant culture.
        /// </summary>
        /// <param name="mode">The case to change values to: <see cref="CaseMode.Upper"/> or <see cref="CaseMode.Lower"/>.</param>
        /// <exception cref="ArgumentException"><paramref name="mode"/> is not <see cref="CaseMode.Upper"/> or <see cref="CaseMode.Lower"/>.</exception>
        public CaseNormalizer(CaseMode mode)
        {
            if (mode != CaseMode.Upper && mode != CaseMode.Lower)
            {
                throw new ArgumentException("The case mode must be Upper or Lower.", nameof(mode));
            }

            caseMode = mode;
        }

        /// <summary>Gets the short name of this normalizer: <c>upper</c> or <c>lower</c>.</summary>
        public string Name
        {
            get { return caseMode == CaseMode.Upper ? "upper" : "lower"; }
        }

        /// <summary>
        /// Changes the letter case with the invariant culture.
        /// </summary>
        /// <param name="value">The value to change, or null.</param>
        /// <returns>The changed value, or null when <paramref name="value"/> is null.</returns>
        public string? Normalize(string? value)
        {
            if (value == null)
            {
                return null;
            }

            return caseMode == CaseMode.Upper ? value.ToUpperInvariant() : value.ToLowerInvariant();
        }
    }
}
