// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AnointedAutomation.SEO.AspNetCore.Tests
{
    public sealed class IndexNowKeyMiddlewareTests
    {
        private const string Key = "0123456789abcdef0123456789abcdef";

        private static async Task<(DefaultHttpContext Context, string Body, bool NextCalled)> RunAsync(string path, string method = "GET")
        {
            DefaultHttpContext context = new DefaultHttpContext();
            context.Request.Method = method;
            context.Request.Path = path;
            MemoryStream responseBody = new MemoryStream();
            context.Response.Body = responseBody;
            bool nextCalled = false;

            IndexNowKeyMiddleware middleware = new IndexNowKeyMiddleware(
                current =>
                {
                    nextCalled = true;
                    current.Response.StatusCode = StatusCodes.Status200OK;
                    return Task.CompletedTask;
                },
                Key);

            await middleware.InvokeAsync(context);
            responseBody.Position = 0;
            using StreamReader reader = new StreamReader(responseBody, Encoding.UTF8);
            return (context, await reader.ReadToEndAsync(), nextCalled);
        }

        [Fact]
        public async Task GetServesTheKeyFileAtItsPath()
        {
            (DefaultHttpContext context, string body, bool nextCalled) = await RunAsync("/" + Key + ".txt");

            Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
            Assert.StartsWith("text/plain", context.Response.ContentType);
            Assert.Equal(Key + "\n", body);
            Assert.False(nextCalled);
        }

        [Fact]
        public async Task HeadServesTheHeadersWithoutABody()
        {
            (DefaultHttpContext context, string body, bool nextCalled) = await RunAsync("/" + Key + ".txt", "HEAD");

            Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
            Assert.Equal(Key.Length + 1, context.Response.ContentLength);
            Assert.Equal(string.Empty, body);
            Assert.False(nextCalled);
        }

        [Fact]
        public async Task AnotherPathRunsThePipeline()
        {
            (DefaultHttpContext context, string body, bool nextCalled) = await RunAsync("/pricing");

            Assert.True(nextCalled);
            Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
            Assert.Equal(string.Empty, body);
        }

        [Fact]
        public void AnInvalidKeyIsRejectedAtStartup()
        {
            Assert.Throws<ArgumentException>(() => new IndexNowKeyMiddleware(_ => Task.CompletedTask, "short"));
        }

        [Fact]
        public async Task UseIndexNowKeyRegistersTheMiddleware()
        {
            ApplicationBuilder builder = new ApplicationBuilder(new ServiceCollection().BuildServiceProvider());
            builder.UseIndexNowKey(Key);
            builder.Run(current =>
            {
                current.Response.StatusCode = StatusCodes.Status404NotFound;
                return Task.CompletedTask;
            });
            RequestDelegate pipeline = builder.Build();

            DefaultHttpContext context = new DefaultHttpContext();
            context.Request.Method = "GET";
            context.Request.Path = "/" + Key + ".txt";
            context.Response.Body = new MemoryStream();

            await pipeline(context);

            Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
            context.Response.Body.Position = 0;
            using StreamReader reader = new StreamReader(context.Response.Body, Encoding.UTF8);
            Assert.Equal(Key + "\n", await reader.ReadToEndAsync());
        }
    }
}
