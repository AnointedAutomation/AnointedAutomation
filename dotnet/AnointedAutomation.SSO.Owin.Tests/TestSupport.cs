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

    /// <summary>An HTTP handler that answers from a callback and counts calls per path.</summary>
    internal sealed class FakeHttpHandler : HttpMessageHandler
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
