// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.APIMiddleware.Privacy;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AnointedAutomation.APIMiddlewares.Tests.Privacy
{
    public sealed class DataSubjectAccessHandlerTests
    {
        [Fact]
        public async Task AbortedRequestNeverCallsExporter()
        {
            DefaultHttpContext context = Authenticated();
            context.RequestAborted = new CancellationToken(true);
            await Assert.ThrowsAsync<OperationCanceledException>(() =>
                DataSubjectAccessHandler.HandleAsync<string>(context, (_, _, _) => throw new InvalidOperationException(), TimeSpan.FromSeconds(5)));
        }

        [Fact]
        public async Task DefaultIssuerNeverCallsExporter()
        {
            Claim claim = new Claim("sub", "alice");
            DefaultHttpContext context = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(new[] { claim }, "test"))
            };
            IResult result = await DataSubjectAccessHandler.HandleAsync<string>(
                context, (_, _, _) => throw new InvalidOperationException(), TimeSpan.FromSeconds(5));
            Assert.Equal(403, Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
        }

        [Fact]
        public async Task DeniedExportReturnsForbidden()
        {
            IResult result = await DataSubjectAccessHandler.HandleAsync<string>(
                Authenticated(), (_, _, _) => Task.FromResult<string?>(null), TimeSpan.FromSeconds(5));
            Assert.Equal(403, Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
        }

        [Fact]
        public async Task ExportTimeoutBoundsANonCooperativeProvider()
        {
            TaskCompletionSource<string?> pending = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
            CancellationToken observed = CancellationToken.None;
            try
            {
                Task<IResult> request = DataSubjectAccessHandler.HandleAsync<string>(Authenticated(), (_, _, token) =>
                {
                    observed = token;
                    return pending.Task;
                }, TimeSpan.FromMilliseconds(100));
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => request.WaitAsync(TimeSpan.FromSeconds(5)));
                Assert.True(observed.IsCancellationRequested);
            }
            finally
            {
                pending.TrySetResult(null);
            }
        }

        [Theory]
        [InlineData("anonymous", 401)]
        [InlineData("duplicate", 403)]
        [InlineData("missing", 403)]
        [InlineData("blank", 403)]
        [InlineData("multiple", 403)]
        public async Task InvalidIdentityNeverCallsExporter(string scenario, int status)
        {
            DefaultHttpContext context = new DefaultHttpContext();
            if (!string.Equals(scenario, "anonymous", StringComparison.Ordinal))
            {
                ClaimsIdentity identity = new ClaimsIdentity("test");
                context.User = new ClaimsPrincipal(identity);
                if (!string.Equals(scenario, "missing", StringComparison.Ordinal))
                {
                    identity.AddClaim(new Claim("sub", string.Equals(scenario, "blank", StringComparison.Ordinal) ? " " : "alice", ClaimValueTypes.String, "accounts"));
                }
                if (string.Equals(scenario, "duplicate", StringComparison.Ordinal))
                {
                    identity.AddClaim(new Claim("sub", "bob"));
                }
                if (string.Equals(scenario, "multiple", StringComparison.Ordinal))
                {
                    context.User.AddIdentity(new ClaimsIdentity("other"));
                }
            }
            IResult result = await DataSubjectAccessHandler.HandleAsync<string>(
                context, (_, _, _) => throw new InvalidOperationException(), TimeSpan.FromSeconds(5));
            Assert.Equal(status, Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
        }

        [Fact]
        public async Task OnlyAuthenticatedSubjectSelectsTheExport()
        {
            using ServiceProvider services = new ServiceCollection().AddLogging().BuildServiceProvider();
            using MemoryStream body = new MemoryStream();
            using CancellationTokenSource source = new CancellationTokenSource();
            DefaultHttpContext context = Authenticated();
            context.RequestServices = services;
            context.Response.Body = body;
            context.RequestAborted = source.Token;
            context.Request.QueryString = new QueryString("?sub=bob");
            context.Request.RouteValues["id"] = "bob";
            IResult result = await DataSubjectAccessHandler.HandleAsync<string>(context, (issuer, subject, token) =>
            {
                Assert.Equal("accounts", issuer);
                Assert.Equal("alice", subject);
                Assert.True(token.CanBeCanceled);
                return Task.FromResult<string?>("alice");
            }, TimeSpan.FromSeconds(5));
            await result.ExecuteAsync(context);
            Assert.Equal(200, context.Response.StatusCode);
            Assert.Equal("private, no-store", context.Response.Headers.CacheControl.ToString());
            Assert.Equal("\"alice\"", System.Text.Encoding.UTF8.GetString(body.ToArray()));
        }

        private static DefaultHttpContext Authenticated()
        {
            Claim claim = new Claim("sub", "alice", ClaimValueTypes.String, "accounts");
            return new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(new[] { claim }, "test")) };
        }
    }
}
