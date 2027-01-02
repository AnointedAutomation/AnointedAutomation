// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Shopify.GraphQL;
using AnointedAutomation.Shopify.Tests.GraphQL;
using AnointedAutomation.Shopify.Webhooks;
using AnointedAutomation.Logging;
using Xunit;

namespace AnointedAutomation.Shopify.Tests.Webhooks
{
    public class ShopifyWebhookHmacTests
    {
        private const string Secret = "test_secret";
        private static readonly byte[] Body = Encoding.UTF8.GetBytes("{\"id\":1,\"note\":\"café\"}");

        [Fact]
        public void Invalid_Signatures_Fail()
        {
            string header = Sign(Body);
            Assert.False(ShopifyWebhookHmac.Verify(Encoding.UTF8.GetBytes("{\"id\":2}"), header, Secret));
            Assert.False(ShopifyWebhookHmac.Verify(Body, header, "other_secret"));
            Assert.False(ShopifyWebhookHmac.Verify(Body, "not base64 !!", Secret));
            Assert.False(ShopifyWebhookHmac.Verify(Body, Convert.ToBase64String(new byte[] { 1, 2, 3 }), Secret));
            char[] flipped = header.ToCharArray();
            flipped[0] = flipped[0] == 'A' ? 'B' : 'A';
            Assert.False(ShopifyWebhookHmac.Verify(Body, new string(flipped), Secret));
        }

        [Fact]
        public void Missing_Header_Fails_MissingSecretOrBody_Throws()
        {
            // The null is deliberate: the test proves the non-nullable parameter rejects it. A dynamic local
            // carries it to the call without a null literal.
            dynamic? nullArg = null;
            Assert.False(ShopifyWebhookHmac.Verify(Body, null, Secret));
            Assert.False(ShopifyWebhookHmac.Verify(Body, "  ", Secret));
            Assert.Throws<ArgumentException>(() => ShopifyWebhookHmac.Verify(Body, Sign(Body), ""));
            // The nulls are deliberate: the test proves the non-nullable parameters reject them. The call goes through
            // DynamicInvoke so no null literal reaches a non-nullable parameter.
            AssertRejectsNull((Func<byte[], string, string, bool>)ShopifyWebhookHmac.Verify, new object?[] { null, "x", Secret });
            AssertRejectsNull((Func<string, string, string, bool>)ShopifyWebhookHmac.Verify, new object?[] { null, "x", Secret });
            Assert.Throws<ArgumentException>(() => { ShopifyWebhookHmac.Compute(Body, nullArg); });
        }

        [Fact]
        public void Valid_Signature_Verifies()
        {
            string header = Sign(Body);
            Assert.Equal(header, ShopifyWebhookHmac.Compute(Body, Secret));
            Assert.True(ShopifyWebhookHmac.Verify(Body, header, Secret));
            Assert.True(ShopifyWebhookHmac.Verify(Body, " " + header + " ", Secret));
            Assert.True(ShopifyWebhookHmac.Verify(Encoding.UTF8.GetString(Body), header, Secret));
        }

        private static void AssertRejectsNull(Delegate method, object?[] arguments)
        {
            TargetInvocationException thrown = Assert.Throws<TargetInvocationException>(() => method.DynamicInvoke(arguments));
            Assert.IsType<ArgumentNullException>(thrown.InnerException);
        }

        private static string Sign(byte[] body) => Convert.ToBase64String(HMACSHA256.HashData(Encoding.UTF8.GetBytes(Secret), body));
    }
}
