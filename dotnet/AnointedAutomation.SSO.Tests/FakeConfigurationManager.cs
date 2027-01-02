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

    /// <summary>A configuration manager that serves fixed keys and records refresh requests.</summary>
    internal sealed class FakeConfigurationManager : IConfigurationManager<OpenIdConnectConfiguration>
    {
        private OpenIdConnectConfiguration _current;

        /// <summary>Creates the manager.</summary>
        /// <param name="current">The configuration served first.</param>
        /// <param name="afterRefresh">The configuration served after a refresh request, or null to keep the first.</param>
        public FakeConfigurationManager(OpenIdConnectConfiguration current, OpenIdConnectConfiguration? afterRefresh)
        {
            _current = current;
            AfterRefresh = afterRefresh;
        }

        /// <summary>The configuration served after a refresh request.</summary>
        public OpenIdConnectConfiguration? AfterRefresh { get; set; }

        /// <summary>When true, every read throws (keys unavailable).</summary>
        public bool Fail { get; set; }

        /// <summary>How many times a refresh was requested.</summary>
        public int RefreshCount { get; private set; }

        /// <summary>Serves the current configuration.</summary>
        /// <param name="cancel">Unused.</param>
        /// <returns>The configuration.</returns>
        public Task<OpenIdConnectConfiguration> GetConfigurationAsync(CancellationToken cancel)
        {
            if (Fail)
            {
                throw new InvalidOperationException("keys unavailable");
            }
            return Task.FromResult(_current);
        }

        /// <summary>Switches to <see cref="AfterRefresh"/> when set.</summary>
        public void RequestRefresh()
        {
            RefreshCount++;
            if (AfterRefresh != null)
            {
                _current = AfterRefresh;
            }
        }
    }
}

