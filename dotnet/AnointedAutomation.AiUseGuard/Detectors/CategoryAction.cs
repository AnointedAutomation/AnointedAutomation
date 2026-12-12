// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.AiUseGuard.Detectors
{
    /// <summary>
    /// What a sensitive-category pack does with a unit of text that meets its threshold: mask the sentence, mask the
    /// paragraph or refuse the prompt. <see cref="Unknown"/> is the undetermined value (the enum convention for value
    /// 0); a loaded pack never carries it.
    /// </summary>
    public enum CategoryAction
    {
        /// <summary>Not determined.</summary>
        Unknown = 0,

        /// <summary>Mask the sentence that meets the threshold and continue.</summary>
        MaskSentence = 1,

        /// <summary>Mask the paragraph that meets the threshold and continue.</summary>
        MaskParagraph = 2,

        /// <summary>
        /// Refuse the prompt: <see cref="IDetector.action"/> is <see cref="SensitiveContentAction.Block"/>, so the
        /// engine returns a blocked result with the category and no masked text instead of masking anything.
        /// </summary>
        Block = 3
    }
}
