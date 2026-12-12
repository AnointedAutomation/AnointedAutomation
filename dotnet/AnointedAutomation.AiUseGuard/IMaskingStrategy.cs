// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.AiUseGuard
{
    /// <summary>
    /// The replacement one masking kind writes for a detection: a run of masks, a category label, or a numbered
    /// placeholder. The engine in a later issue asks the policy for the kind of a category and calls the strategy
    /// that writes it, so a caller can supply its own text without changing the detector.
    /// </summary>
    public interface IMaskingStrategy
    {
        /// <summary>The kind this strategy writes.</summary>
        MaskingKind Kind { get; }

        /// <summary>Writes the replacement for one detection.</summary>
        /// <param name="detection">The detection to replace. Not null.</param>
        /// <param name="originalValue">The detected text, exactly as it appears in the prompt. Never log it or store it.</param>
        /// <param name="ordinal">
        /// The 1-based number of the value in its category for one call, which the placeholder strategy uses. A
        /// strategy other than <see cref="MaskingKind.Placeholder"/> ignores it.
        /// </param>
        /// <returns>The text that replaces the detection.</returns>
        string Mask(Detection detection, string originalValue, int ordinal);
    }
}
