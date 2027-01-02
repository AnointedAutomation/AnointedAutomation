// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.APIMiddleware.BotDefense
{
    /// <summary>Which rule family produced a ban. Only a <see cref="SecretsHoneypot"/> ban is ever answered with the zip bomb.</summary>
    public enum BanCategory
    {
        /// <summary>The category was not set (for example a stored ban that predates categories). Never answered with the zip bomb.</summary>
        Unknown = 0,

        /// <summary>A person or admin banned the IP.</summary>
        Manual = 1,

        /// <summary>The IP requested a honeypot path of the WordPress, Php, Recon or custom category and was banned automatically.</summary>
        Honeypot = 2,

        /// <summary>The IP requested a honeypot path of the Secrets category (.env, .git and similar) and was banned automatically. The only ban the zip bomb die applies to.</summary>
        SecretsHoneypot = 3
    }
}
