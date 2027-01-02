// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance
{

    /// <summary>How a campaign targets locations. The policy requires the presence setting.</summary>
    public enum GeoSetting
    {
        /// <summary>Not determined.</summary>
        Unknown = 0,

        /// <summary>People in, or regularly in, the targeted locations.</summary>
        Presence = 1,

        /// <summary>People in, regularly in, or who showed interest in the targeted locations.</summary>
        PresenceOrInterest = 2
    }
}
