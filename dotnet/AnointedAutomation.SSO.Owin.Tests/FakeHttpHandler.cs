// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using AnointedAutomation.SSO.Owin;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;


namespace AnointedAutomation.SSO.Owin.Tests
{
    /// <summary>An HTTP handler that answers from a callback and counts calls per path.</summary>
    internal sealed partial class FakeHttpHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, string?, Task<HttpResponseMessage>> _respond;

        /// <summary>Creates the handler.</summary>
        /// <param name="respond">Answers a request; the string is the request body (or null).</param>
        public FakeHttpHandler(Func<HttpRequestMessage, string?, Task<HttpResponseMessage>> respond)
        {
            _respond = respond;
        }

        /// <summary>The body of every request seen, in order.</summary>
        public List<string?> Bodies { get; } = new List<string?>();

        /// <summary>Every request seen, in order.</summary>
        public List<HttpRequestMessage> Requests { get; } = new List<HttpRequestMessage>();

        /// <summary>Records and answers the request.</summary>
        /// <param name="request">The request.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>The response.</returns>
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string? body = null;
            if (request.Content != null)
            {
                body = await request.Content.ReadAsStringAsync().ConfigureAwait(false);
            }
            Requests.Add(request);
            Bodies.Add(body);
            Task<HttpResponseMessage> response = _respond(request, body);
            TaskCompletionSource<bool> cancelled = new TaskCompletionSource<bool>();
            using (cancellationToken.Register(() => cancelled.TrySetResult(true)))
            {
                Task finished = await Task.WhenAny(response, cancelled.Task).ConfigureAwait(false);
                if (finished != response)
                {
                    throw new OperationCanceledException(cancellationToken);
                }
                return await response.ConfigureAwait(false);
            }
        }
    }
}
