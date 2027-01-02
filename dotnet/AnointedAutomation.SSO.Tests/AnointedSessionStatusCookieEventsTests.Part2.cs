// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Logging;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Security.Claims;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

#if NETFRAMEWORK
namespace AnointedAutomation.SSO.Owin.Tests
#else
namespace AnointedAutomation.SSO.Tests
#endif
{

    public partial class AnointedSessionStatusCookieEventsTests
    {
        /// <summary>A session status stub that returns one fixed answer.</summary>
        private sealed class StubStatus : IAnointedSessionStatus
        {
            private readonly AnointedSessionCheck _answer;

            /// <summary>Creates the stub.</summary>
            /// <param name="answer">The answer to give.</param>
            public StubStatus(AnointedSessionCheck answer)
            {
                _answer = answer;
            }

            /// <summary>Every (userId, grant) asked.</summary>
            public List<string> Calls { get; } = new List<string>();

            /// <summary>Records the call and answers.</summary>
            /// <param name="userId">The user id.</param>
            /// <param name="grant">The grant flag.</param>
            /// <param name="cancellationToken">Unused.</param>
            /// <returns>The fixed answer.</returns>
            public Task<AnointedSessionCheck> CheckAsync(string userId, bool grant, CancellationToken cancellationToken)
            {
                Calls.Add(userId + "|" + grant.ToString(CultureInfo.InvariantCulture));
                return Task.FromResult(_answer);
            }
        }
    }
}

