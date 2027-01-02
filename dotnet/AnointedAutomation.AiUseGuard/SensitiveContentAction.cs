// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.AiUseGuard
{

    /// <summary>
    /// What a detector tells the guard to do with a detection: mask it, or refuse the prompt. <see cref="None"/> is the
    /// undetermined value (the enum convention for value 0); a detector never carries it.
    /// </summary>
    public enum SensitiveContentAction
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>Mask the detection and continue.</summary>
        Mask = 1,

        /// <summary>
        /// Refuse the prompt: <see cref="PromptRedactor.Redact"/> throws <see cref="Guarding.PromptBlockedException"/> before it
        /// writes an audit entry or reaches a language model.
        /// </summary>
        Block = 2
    }
}
