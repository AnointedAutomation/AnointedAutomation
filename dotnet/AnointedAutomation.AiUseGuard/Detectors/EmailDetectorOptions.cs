// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.AiUseGuard.Detectors
{
    /// <summary>
    /// The settings of <see cref="EmailDetector"/>. Every setting is a required constructor argument, so the detector
    /// never runs with a guessed default.
    /// </summary>
    public sealed class EmailDetectorOptions
    {
        /// <summary>Creates the settings of an email detector.</summary>
        /// <param name="detectObfuscated">
        /// True to also find the written form <c>name [at] host dot com</c>, including the parenthesised tokens and the
        /// bare <c>at</c> and <c>dot</c> words. False finds only the standard address.
        /// </param>
        public EmailDetectorOptions(bool detectObfuscated)
        {
            DetectObfuscated = detectObfuscated;
        }

        /// <summary>True when the detector also finds the obfuscated written form.</summary>
        public bool DetectObfuscated { get; }
    }
}
