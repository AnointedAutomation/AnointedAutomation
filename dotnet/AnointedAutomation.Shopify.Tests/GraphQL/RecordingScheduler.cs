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

    internal sealed class RecordingScheduler : IShopifyRequestScheduler
    {
        public List<string> Operations { get; } = new List<string>();
        public Task<T> ScheduleAsync<T>(string operation, Func<CancellationToken, Task<T>> send, CancellationToken cancellationToken)
        {
            Operations.Add(operation);
            return send(cancellationToken);
        }
    }
}
