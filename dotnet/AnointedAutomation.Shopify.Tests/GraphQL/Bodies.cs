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

    internal static class Bodies
    {
        public const string AccessDenied = "{\"errors\":[{\"message\":\"Access denied\",\"extensions\":{\"code\":\"ACCESS_DENIED\"}}]}";
        public const string Drained = "{\"errors\":[{\"message\":\"Internal error\"}],\"extensions\":{\"cost\":{\"requestedQueryCost\":100,\"throttleStatus\":{\"maximumAvailable\":1000,\"currentlyAvailable\":0,\"restoreRate\":50}}}}";
        public const string KeyedMutation = "mutation RefundCreate($input: RefundInput!, $idempotencyKey: String!) { refundCreate(input: $input) @idempotent(key: $idempotencyKey) { refund { id } userErrors { message } } }";
        public const string Mutation = "mutation TagsAdd($id: ID!) { tagsAdd(id: $id, tags: [\"a\"]) { userErrors { message } } }";
        public const string Ok = "{\"data\":{\"shop\":{\"name\":\"x\"}},\"extensions\":{\"cost\":{\"requestedQueryCost\":10,\"throttleStatus\":{\"maximumAvailable\":1000,\"currentlyAvailable\":990,\"restoreRate\":50}}}}";
        public const string OkDrained = "{\"data\":{\"shop\":{\"name\":\"x\"}},\"extensions\":{\"cost\":{\"requestedQueryCost\":100,\"throttleStatus\":{\"maximumAvailable\":1000,\"currentlyAvailable\":0,\"restoreRate\":50}}}}";
        public const string Query = "query ShopName { shop { name } }";
        public const string Throttled = "{\"errors\":[{\"message\":\"Throttled\",\"extensions\":{\"code\":\"THROTTLED\"}}],\"extensions\":{\"cost\":{\"requestedQueryCost\":100,\"throttleStatus\":{\"maximumAvailable\":1000,\"currentlyAvailable\":0,\"restoreRate\":50}}}}";
    }
}
