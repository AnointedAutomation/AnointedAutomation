// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.AiUseGuard
{
    /// <summary>
    /// How a value is replaced: a run of masks, a category label, or a numbered placeholder that can be restored
    /// later. <see cref="Unknown"/> is the undetermined value (the enum convention for value 0); a policy never
    /// carries it, so there is no silent default.
    /// </summary>
    public enum MaskingKind
    {
        /// <summary>Not determined. A policy rejects it.</summary>
        Unknown = 0,

        /// <summary>Replace each character of the value with a mask character, so the text keeps its length.</summary>
        Mask = 1,

        /// <summary>Replace the value with its category label, for example <c>[REDACTED:email]</c>.</summary>
        Label = 2,

        /// <summary>
        /// Replace the value with a numbered placeholder, for example <c>[EMAIL_1]</c>, and keep the placeholder to
        /// original map in the result, so a caller that must restore the value can do so.
        /// </summary>
        Placeholder = 3
    }
}
