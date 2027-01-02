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

    internal sealed class RecordingResendGuard : IShopifyResendGuard
    {
        private readonly Func<ShopifyGraphQlRequest, ShopifyResendReason, bool> _answer;

        public RecordingResendGuard(Func<ShopifyGraphQlRequest, ShopifyResendReason, bool> answer)
        {
            _answer = answer;
        }

        public List<(ShopifyGraphQlRequest Request, ShopifyResendReason Reason)> Asked { get; } = new List<(ShopifyGraphQlRequest, ShopifyResendReason)>();

        public bool MayResend(ShopifyGraphQlRequest request, ShopifyResendReason reason)
        {
            Asked.Add((request, reason));
            return _answer(request, reason);
        }
    }
}
