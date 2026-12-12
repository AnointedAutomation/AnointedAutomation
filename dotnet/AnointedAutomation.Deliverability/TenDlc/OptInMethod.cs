// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Deliverability.TenDlc
{
    /// <summary>
    /// How a recipient agreed to receive the campaign's text messages. <see cref="None"/> is the undetermined value
    /// (the enum convention for value 0) and means the registration names no method. <see cref="Verbal"/> and
    /// <see cref="Other"/> need written evidence in <see cref="CampaignRegistration.OptInEvidence"/>, because a carrier
    /// cannot audit a spoken or uncategorized consent on its own.
    /// </summary>
    public enum OptInMethod
    {
        /// <summary>Not determined: the registration names no opt-in method.</summary>
        None = 0,

        /// <summary>A web form with an unchecked SMS box.</summary>
        WebForm = 1,

        /// <summary>A text keyword the recipient sent to the campaign's number.</summary>
        Keyword = 2,

        /// <summary>A signed paper form.</summary>
        PaperForm = 3,

        /// <summary>Spoken consent, which needs written evidence.</summary>
        Verbal = 4,

        /// <summary>Any other method, which needs written evidence.</summary>
        Other = 5
    }
}
