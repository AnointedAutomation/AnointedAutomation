// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Concepts.Reasoning.Language;
using AnointedAutomation.Logging;
using System.Linq;
using Xunit;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Testing.Providers
{
    internal static class ProviderFixture
    {
        public const string ModelId = "test-model";

        public const string ValidReply =
            "{\"classification\":[{\"kind\":\"Sin\",\"id\":\"Abortion\"}],\"truth\":\"true\",\"confidence\":0.9,"
            + "\"explanation\":\"Taking an unborn life sheds innocent blood, which God's love forbids.\","
            + "\"scripture\":[\"Jeremiah 1:5\"],\"sinIds\":[\"Abortion\"],\"assertions\":[]}";

        internal static void AssertRetriesExhausted(Exception failed, RecordedHandler handler, LogStoreCapture logger)
        {
            Assert.NotNull(failed.InnerException);
            Assert.Equal(3, handler.Requests.Count);
            Assert.Equal(2, logger.Entries.Count(e => e.messageType == MessageType.Warning));
            Assert.Contains(logger.Entries, e => e.messageType == MessageType.Error && string.Equals(e.ExceptionType, failed.GetType().FullName, StringComparison.Ordinal));
        }

        internal static async Task AssertRetrySucceeded(ILanguageModel model, RecordedHandler handler, LogStoreCapture logger)
        {
            string reply = await model.Complete("the prompt", CancellationToken.None);

            Assert.Equal(ProviderFixture.ValidReply, reply);
            Assert.Equal(2, handler.Requests.Count);
            Assert.Contains(logger.Entries, e => e.messageType == MessageType.Warning && e.ExceptionType != null && e.Message != null && e.Message.Contains("429", StringComparison.Ordinal));
        }
    }

    /// <summary>
    /// Replays recorded responses in order and records every request. Never touches the network; an unexpected
    /// extra call fails the test.
    /// </summary>
    internal sealed class RecordedHandler : HttpMessageHandler
    {
        private readonly Queue<Func<CancellationToken, Task<HttpResponseMessage>>> responses = new Queue<Func<CancellationToken, Task<HttpResponseMessage>>>();

        public RecordedHandler(params Func<HttpResponseMessage>[] responses)
        {
            foreach (Func<HttpResponseMessage> response in responses)
            {
                this.responses.Enqueue(_ => Task.FromResult(response()));
            }
        }

        public List<string> Bodies { get; } = new List<string>();

        public List<HttpRequestMessage> Requests { get; } = new List<HttpRequestMessage>();

        /// <summary>
        /// A handler whose steps may throw or wait (for network failures and timeouts).
        /// </summary>
        public static RecordedHandler Steps(params Func<CancellationToken, Task<HttpResponseMessage>>[] steps)
        {
            RecordedHandler handler = new RecordedHandler();
            foreach (Func<CancellationToken, Task<HttpResponseMessage>> step in steps)
            {
                handler.responses.Enqueue(step);
            }

            return handler;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            HttpContent content = request.Content ?? throw new InvalidOperationException("The adapter sent a request without a body.");
            Bodies.Add(await content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false));
            if (responses.Count == 0)
            {
                throw new InvalidOperationException("No recorded response left: the adapter made an unexpected call.");
            }

            return await responses.Dequeue()(cancellationToken).ConfigureAwait(false);
        }
    }
}
