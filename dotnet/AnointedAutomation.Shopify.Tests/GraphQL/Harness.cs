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

    internal sealed class Harness
    {
        public ShopifyCostBucket Bucket { get; } = new ShopifyCostBucket();
        public FixedClock Clock { get; } = new FixedClock();
        public List<TimeSpan> Delays { get; } = new List<TimeSpan>();
        public FakeHandler Handler { get; } = new FakeHandler();
        public LogStoreCapture Logger { get; } = LogStoreCapture.Start();
        public IShopifyGraphQlLogSink? LogSink { get; set; }
        public ShopifyRetryPolicy Policy { get; set; } = new ShopifyRetryPolicy(3, 2, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(30));
        public IShopifyResendGuard? ResendGuard { get; set; }
        public RecordingScheduler Scheduler { get; } = new RecordingScheduler();
        public FakeStore Store { get; } = new FakeStore();
        /// <summary>Captures every LogMessage raised in this test's async flow (the harness is built inside the test).</summary>
        public static bool AtLeastError(LogMessage log) => log.messageType == MessageType.Error || log.messageType == MessageType.Critical;

        public static bool AtLeastWarning(LogMessage log) => log.messageType == MessageType.Warning || AtLeastError(log);

        public ShopifyGraphQlClient Client() => new ShopifyGraphQlClient(new HttpClient(Handler), Store, new ShopifyGraphQlClientOptions
        {
            RetryPolicy = Policy,
            CostBucket = Bucket,
            Scheduler = Scheduler,
            Delay = (d, t) => { t.ThrowIfCancellationRequested(); Delays.Add(d); return Task.CompletedTask; },
            Clock = Clock,
            MaxPreThrottleWait = TimeSpan.FromSeconds(30),
            ResendGuard = ResendGuard,
            LogSink = LogSink,
        });
    }
}
