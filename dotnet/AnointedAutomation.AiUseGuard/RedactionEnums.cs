// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.AiUseGuard
{
    /// <summary>
    /// What a detector found in a prompt. <see cref="None"/> is the undetermined value (the enum convention for value
    /// 0); a match never carries it.
    /// </summary>
    public enum RedactionCategory
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>An email address.</summary>
        Email = 1,

        /// <summary>A phone number.</summary>
        Phone = 2,

        /// <summary>A US Social Security number.</summary>
        SocialSecurityNumber = 3,

        /// <summary>A person's name.</summary>
        PersonName = 4,

        /// <summary>A street address.</summary>
        StreetAddress = 5,

        /// <summary>A pastoral note, such as a visit or a prayer request.</summary>
        PastoralNote = 6,

        /// <summary>A counseling note, such as a session or a confession.</summary>
        CounselingNote = 7,

        /// <summary>A sensitive category the application defines with its own detector.</summary>
        Custom = 8
    }

    /// <summary>
    /// How the redactor replaces a detected value. <see cref="None"/> is the undetermined value (the enum convention
    /// for value 0); an option set never carries it.
    /// </summary>
    public enum RedactionMaskStyle
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>Replace the value with its category, for example <c>[EMAIL]</c>. The default.</summary>
        CategoryLabel = 1,

        /// <summary>
        /// Replace the value with a numbered token, for example <c>[[PII-1]]</c>, and keep the token-to-value map in the
        /// result, so a caller that must restore the value can do so and the raw value never enters the prompt. One value
        /// always gets one token, so a repeated value reuses the token it already has.
        /// </summary>
        Placeholder = 2
    }

    /// <summary>
    /// What a detector tells the guard to do with a match: mask it, or refuse the prompt. <see cref="None"/> is the
    /// undetermined value (the enum convention for value 0); a detector never carries it.
    /// </summary>
    public enum SensitiveContentAction
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>Mask the match and continue.</summary>
        Mask = 1,

        /// <summary>
        /// Refuse the prompt: <see cref="PromptRedactor.Redact"/> throws <see cref="PromptBlockedException"/> before it
        /// writes an audit entry or reaches a language model.
        /// </summary>
        Block = 2
    }
}
