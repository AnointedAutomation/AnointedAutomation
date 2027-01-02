// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Shopify.GraphQL;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Shopify.Tests.GraphQL
{
    internal sealed class FakeHandler : HttpMessageHandler
    {
        private readonly Queue<Func<HttpRequestMessage, HttpResponseMessage>> _answers = new Queue<Func<HttpRequestMessage, HttpResponseMessage>>();
        public List<(HttpRequestMessage Request, string? Body)> Requests { get; } = new List<(HttpRequestMessage, string?)>();

        public FakeHandler Answer(Func<HttpRequestMessage, HttpResponseMessage> answer)
        {
            _answers.Enqueue(answer);
            return this;
        }

        public string BodyOf(int index) =>
            Requests[index].Body ?? throw new InvalidOperationException("Request " + index + " carried no body.");

        public FakeHandler Json(HttpStatusCode status, string body)
        {
            _answers.Enqueue(_ => new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") });
            return this;
        }

        public FakeHandler Throw(Exception ex)
        {
            _answers.Enqueue(_ => throw ex);
            return this;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string? body = request.Content == null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add((request, body));
            if (_answers.Count == 0)
            {
                throw new InvalidOperationException("No more fake answers.");
            }
            return _answers.Dequeue()(request);
        }
    }
}
