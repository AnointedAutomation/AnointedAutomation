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

    internal sealed partial class FakeHttpHandler
    {
        /// <summary>How many requests hit a path ending with <paramref name="suffix"/>.</summary>
        /// <param name="suffix">The path suffix.</param>
        /// <returns>The count.</returns>
        public int Count(string suffix)
        {
            int count = 0;
            foreach (HttpRequestMessage request in Requests)
            {
                if (request.RequestUri != null && request.RequestUri.AbsolutePath.EndsWith(suffix, StringComparison.Ordinal))
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>A JSON response.</summary>
        /// <param name="status">The status code.</param>
        /// <param name="json">The body.</param>
        /// <returns>The response.</returns>
        public static Task<HttpResponseMessage> Json(HttpStatusCode status, string json)
        {
            HttpResponseMessage response = new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
            return Task.FromResult(response);
        }
    }
}

