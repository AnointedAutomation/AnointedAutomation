// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.AiUseGuard
{

    /// <summary>
    /// How the redactor replaces a detected value. <see cref="Unknown"/> is the undetermined value (the enum convention
    /// for value 0); an option set never carries it.
    /// </summary>
    public enum MaskingKind
    {
        /// <summary>Not determined.</summary>
        Unknown = 0,

        /// <summary>
        /// Replace each character of the value with a full block, U+2588, so the masked text keeps the length and the
        /// shape of the prompt and holds none of the value. Nothing can be restored from this kind.
        /// </summary>
        Mask = 1,

        /// <summary>Replace the value with its category label, for example <c>[REDACTED:email]</c>. The default.</summary>
        Label = 2,

        /// <summary>
        /// Replace the value with a numbered placeholder, for example <c>[EMAIL_1]</c>, and keep the placeholder-to-value
        /// map in the result, so a caller that must restore the value can do so and the raw value never enters the prompt.
        /// One value always gets one placeholder in its category, so a repeated value reuses the one it already has.
        /// </summary>
        Placeholder = 3
    }
}
