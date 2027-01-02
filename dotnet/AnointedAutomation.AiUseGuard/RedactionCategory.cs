// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.AiUseGuard
{
    /// <summary>
    /// What a detector found in a prompt. <see cref="None"/> is the undetermined value (the enum convention for value
    /// 0); a detection never carries it.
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
}
