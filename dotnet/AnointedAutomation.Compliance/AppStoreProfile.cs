// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// The app store whose published policies a readiness run checks.
    /// </summary>
    public enum AppStoreProfile
    {
        /// <summary>
        /// The store was not determined.
        /// </summary>
        Unknown = 0,

        /// <summary>
        /// The Apple App Store: App Store Review Guidelines and Apple privacy requirements.
        /// </summary>
        Apple = 1,

        /// <summary>
        /// Google Play: the Google Play Developer Program Policies.
        /// </summary>
        Google = 2
    }
}
