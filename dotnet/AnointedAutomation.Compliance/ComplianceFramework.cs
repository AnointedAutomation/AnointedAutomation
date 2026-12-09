// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// The compliance framework a run is checked against.
    /// </summary>
    public enum ComplianceFramework
    {
        /// <summary>
        /// The framework was not determined.
        /// </summary>
        Unknown = 0,

        /// <summary>
        /// SOC 2.
        /// </summary>
        Soc2 = 1,

        /// <summary>
        /// ISO/IEC 27001.
        /// </summary>
        Iso27001 = 2,

        /// <summary>
        /// HIPAA.
        /// </summary>
        Hipaa = 3,

        /// <summary>
        /// GDPR.
        /// </summary>
        Gdpr = 4,

        /// <summary>
        /// Apple App Store and Google Play store requirements.
        /// </summary>
        AppStores = 5
    }
}
