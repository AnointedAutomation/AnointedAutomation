// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Deliverability.TenDlc
{
    /// <summary>
    /// The campaign use case a US A2P 10DLC registration declares, using The Campaign Registry's standard names.
    /// <see cref="None"/> is the undetermined value (the enum convention for value 0) and means the registration names
    /// no use case, which the preflight reports as <c>campaign.use-case-missing</c>.
    /// </summary>
    public enum CampaignUseCase
    {
        /// <summary>Not determined: the registration names no use case.</summary>
        None = 0,

        /// <summary>One-time passcodes and two-factor authentication codes.</summary>
        TwoFactorAuthentication = 1,

        /// <summary>Account, billing and password notifications.</summary>
        AccountNotification = 2,

        /// <summary>Customer care conversations.</summary>
        CustomerCare = 3,

        /// <summary>Delivery and shipping notifications.</summary>
        DeliveryNotification = 4,

        /// <summary>Fraud and suspicious-activity alerts.</summary>
        FraudAlert = 5,

        /// <summary>Higher education notifications.</summary>
        HigherEducation = 6,

        /// <summary>A low-volume mix of several use cases.</summary>
        LowVolumeMixed = 7,

        /// <summary>Marketing and promotional messages.</summary>
        Marketing = 8,

        /// <summary>A declared mix of several use cases.</summary>
        Mixed = 9,

        /// <summary>Polling and voting messages.</summary>
        PollingVoting = 10,

        /// <summary>Public service announcements.</summary>
        PublicServiceAnnouncement = 11,

        /// <summary>Security alerts, such as a breach notice.</summary>
        SecurityAlert = 12,

        /// <summary>Charity and nonprofit messages.</summary>
        Charity = 13
    }
}
