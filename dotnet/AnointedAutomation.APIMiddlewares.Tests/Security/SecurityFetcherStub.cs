// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.APIMiddleware;
using AnointedAutomation.APIMiddleware.Security;
using AnointedAutomation.Logging;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AnointedAutomation.APIMiddlewares.Tests.Security
{
    internal sealed class SecurityFetcherStub : ICountryDataFetcher, IProviderRangeFetcher
    {
        public int Calls;
        public Dictionary<string, string> Bodies = new Dictionary<string, string>();
        public Exception? Throw;

        public Task<string> FetchAsync(string url, CancellationToken cancellationToken)
        {
            Calls++;
            if (Throw != null)
            {
                throw Throw;
            }
            return Task.FromResult(Bodies[url]);
        }
    }
}
