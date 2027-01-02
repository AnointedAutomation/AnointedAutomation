// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL
{
    /// <summary>The role a credential is probed for.</summary>
    public enum CredentialRole
    {
        /// <summary>The role was not determined.</summary>
        Unknown = 0,
        /// <summary>Read operations only.</summary>
        Read = 1,
        /// <summary>Write operations only.</summary>
        Write = 2
    }
}
