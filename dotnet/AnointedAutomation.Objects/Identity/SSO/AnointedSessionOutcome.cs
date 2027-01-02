// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

#if NETFRAMEWORK
namespace AnointedAutomation.SSO.Owin
#else
namespace AnointedAutomation.SSO
#endif
{
    /// <summary>What Anointed Automation said about a session.</summary>
    public enum AnointedSessionOutcome
    {
        /// <summary>No answer (network error, timeout, non-200, bad JSON). Keep the session: the check fails open.</summary>
        Unknown = 0,

        /// <summary>The session may continue.</summary>
        Active = 1,

        /// <summary>Anointed Automation said the session has ended. End it.</summary>
        Ended = 2,
    }
}
