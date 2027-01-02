// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

using System.Net;
using System.Net.Http;

#if NETFRAMEWORK
namespace AnointedAutomation.SSO.Owin.Tests
#else
namespace AnointedAutomation.SSO.Tests
#endif
{

    /// <summary>A clock the tests move by hand.</summary>
    internal sealed class MutableTimeProvider : TimeProvider
    {
        /// <summary>Creates the clock at a fixed instant.</summary>
        /// <param name="now">The starting time.</param>
        public MutableTimeProvider(DateTimeOffset now)
        {
            Now = now;
        }

        /// <summary>The current time.</summary>
        public DateTimeOffset Now { get; set; }

        /// <summary>Moves the clock forward.</summary>
        /// <param name="by">How far.</param>
        public void Advance(TimeSpan by)
        {
            Now = Now + by;
        }

        /// <summary>Returns <see cref="Now"/>.</summary>
        /// <returns>The current time.</returns>
        public override DateTimeOffset GetUtcNow()
        {
            return Now;
        }
    }
}

