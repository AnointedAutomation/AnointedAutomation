// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using AnointedAutomation.APIMiddleware.Security;
using Microsoft.AspNetCore.Http;

namespace AnointedAutomation.APIMiddleware.BotDefense
{
    /// <summary>Which honeypot rule group a path belongs to.</summary>
    public enum HoneypotCategory
    {
        /// <summary>Not a honeypot.</summary>
        None = 0,

        /// <summary>Secret files and VCS folders (.env*, .git, .aws, .svn, .vscode, .DS_Store). The only category the zip bomb is served for.</summary>
        Secrets = 1,

        /// <summary>WordPress paths.</summary>
        WordPress = 2,

        /// <summary>PHP tools and web shells.</summary>
        Php = 3,

        /// <summary>Reconnaissance endpoints (actuator, registry catalog, server-status and similar).</summary>
        Recon = 4,

        /// <summary>The caller's own extra Paths and FileNames.</summary>
        Custom = 5
    }
}
