// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.AiUseGuard.Detectors
{
    /// <summary>
    /// The settings of <see cref="SsnDetector"/>. Every setting is a required constructor argument, so the detector
    /// never runs with a guessed default.
    /// </summary>
    public sealed class SsnDetectorOptions
    {
        /// <summary>Creates the settings of a Social Security number detector.</summary>
        /// <param name="allowUndashed">
        /// True to also find the nine bare digits <c>AAAGGSSSS</c>. They collide with other nine-digit numbers, so they
        /// are reported at a low confidence and this form is off unless the caller asks for it.
        /// </param>
        /// <param name="useContextKeywords">
        /// True to raise the confidence of a number that follows a cue such as <c>SSN</c> or <c>social security</c>
        /// within 32 characters.
        /// </param>
        public SsnDetectorOptions(bool allowUndashed, bool useContextKeywords)
        {
            AllowUndashed = allowUndashed;
            UseContextKeywords = useContextKeywords;
        }

        /// <summary>True when the detector also finds the nine bare digits.</summary>
        public bool AllowUndashed { get; }

        /// <summary>True when a nearby cue raises the confidence of a number.</summary>
        public bool UseContextKeywords { get; }
    }
}
