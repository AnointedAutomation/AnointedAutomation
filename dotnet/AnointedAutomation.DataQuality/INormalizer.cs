// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.DataQuality
{
    /// <summary>
    /// Transforms one field value of a text record. Normalizers run in plan order and never mutate their input.
    /// </summary>
    public interface INormalizer
    {
        /// <summary>Gets the short name of this normalizer.</summary>
        string Name { get; }

        /// <summary>
        /// Normalizes one value. A null value stays null.
        /// </summary>
        /// <param name="value">The value to normalize, or null.</param>
        /// <returns>The normalized value, or null when <paramref name="value"/> is null.</returns>
        string? Normalize(string? value);
    }
}
