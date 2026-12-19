// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Firecrawl
{
    /// <summary>Known upstream failure classes.</summary>
    public enum FirecrawlFailure
    {
        /// <summary>Not determined; the enum convention for value 0.</summary>
        Unknown = 0,

        /// <summary>Credits exhausted.</summary>
        PaymentRequired = 1,

        /// <summary>Too many requests.</summary>
        RateLimited = 2,

        /// <summary>Network or upstream service failure.</summary>
        Transient = 3,

        /// <summary>Rejected request or invalid response.</summary>
        Permanent = 4
    }
}
