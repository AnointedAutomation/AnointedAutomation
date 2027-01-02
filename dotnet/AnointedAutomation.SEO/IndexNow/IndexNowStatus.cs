// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace AnointedAutomation.SEO.IndexNow
{
    /// <summary>
    /// Typed answer of one IndexNow submission. <see cref="None"/> is the undetermined value (the enum convention for
    /// value 0); every other member is one of the protocol answers.
    /// </summary>
    public enum IndexNowStatus
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>200: the URLs were submitted.</summary>
        Ok = 1,

        /// <summary>202: accepted, the key is being validated.</summary>
        Accepted = 2,

        /// <summary>400: the request is malformed.</summary>
        BadRequest = 3,

        /// <summary>403: the key is not valid for the host.</summary>
        Forbidden = 4,

        /// <summary>422: the URLs do not belong to the host, or the key does not match.</summary>
        Unprocessable = 5,

        /// <summary>429: too many requests.</summary>
        TooManyRequests = 6,

        /// <summary>Any other non-success answer, including a 5xx.</summary>
        Failed = 7,

        /// <summary>The request never reached the endpoint.</summary>
        NetworkError = 8
    }
}
