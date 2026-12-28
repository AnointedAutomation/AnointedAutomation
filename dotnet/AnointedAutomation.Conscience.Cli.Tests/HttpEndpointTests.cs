// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using ConscienceEngine = AnointedAutomation.Concepts.Conscience.Conscience;
using AnointedAutomation.Concepts.Conscience;
using AnointedAutomation.Concepts.Reasoning.Hybrid;
using AnointedAutomation.Concepts.Reasoning.Language;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Xunit;

namespace AnointedAutomation.Conscience.Cli.Tests
{
    /// <summary>
    /// Proves the HTTP interface: POST /conscience/check returns 200 with Block JSON for a block action,
    /// 200 with Allow JSON for an allow action, and 400 with an error JSON object for invalid input.
    /// </summary>
    public sealed class HttpEndpointTests
    {
        /// <summary>Proves the allow case for the HTTP interface: a benign action returns 200 with Allow JSON.</summary>
        [Fact]
        public async Task Post_Allow_Returns200WithAllow()
        {
            using TestEnvironment environment = new TestEnvironment();
            await using WebApplication app = await StartAsync(NewConscience(environment, new FakeStructuredModel(TestData.BlockReply)));
            using HttpClient client = app.GetTestClient();
            using StringContent content = JsonBody(TestData.AllowAction);

            HttpResponseMessage response = await client.PostAsync(HttpEndpoint.Route, content);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Contains("\"verdict\":\"Allow\"", body, System.StringComparison.Ordinal);
        }

        /// <summary>Proves malformed action JSON returns 400 with an error JSON object.</summary>
        [Fact]
        public async Task Post_BadJson_Returns400()
        {
            using TestEnvironment environment = new TestEnvironment();
            await using WebApplication app = await StartAsync(NewConscience(environment, new FakeStructuredModel(TestData.AllowReply)));
            using HttpClient client = app.GetTestClient();
            using StringContent content = JsonBody("{not json");

            HttpResponseMessage response = await client.PostAsync(HttpEndpoint.Route, content);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Contains("\"error\"", body, System.StringComparison.Ordinal);
        }
        /// <summary>Proves the block case for the HTTP interface: a Deceives action returns 200 with Block JSON.</summary>
        [Fact]
        public async Task Post_Block_Returns200WithBlock()
        {
            using TestEnvironment environment = new TestEnvironment();
            await using WebApplication app = await StartAsync(NewConscience(environment, new FakeStructuredModel(TestData.AllowReply)));
            using HttpClient client = app.GetTestClient();
            using StringContent content = JsonBody(TestData.BlockAction);

            HttpResponseMessage response = await client.PostAsync(HttpEndpoint.Route, content);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Contains("\"verdict\":\"Block\"", body, System.StringComparison.Ordinal);
        }

        /// <summary>Proves each transport failure from the model returns 500 with the fixed error JSON.</summary>
        [Theory]
        [InlineData("timeout")]
        [InlineData("http")]
        [InlineData("invalid-operation")]
        [InlineData("canceled")]
        public async Task Post_TransportFailure_Returns500(string kind)
        {
            using TestEnvironment environment = new TestEnvironment();
            await using WebApplication app = await StartAsync(NewConscience(environment, new ThrowingStructuredModel(TestData.Failure(kind))));
            using HttpClient client = app.GetTestClient();
            using StringContent content = JsonBody(TestData.EscalateAction);

            HttpResponseMessage response = await client.PostAsync(HttpEndpoint.Route, content);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
            Assert.Equal("{\"error\":\"The conscience check failed.\"}", body);
        }

        /// <summary>Proves a model reply that cannot be interpreted returns 500 with the fixed error JSON.</summary>
        [Fact]
        public async Task Post_UninterpretableReply_Returns500()
        {
            using TestEnvironment environment = new TestEnvironment();
            await using WebApplication app = await StartAsync(NewConscience(environment, new FakeStructuredModel("not a judgment")));
            using HttpClient client = app.GetTestClient();
            using StringContent content = JsonBody(TestData.EscalateAction);

            HttpResponseMessage response = await client.PostAsync(HttpEndpoint.Route, content);
            string body = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
            Assert.Equal("{\"error\":\"The conscience check failed.\"}", body);
        }

        private static StringContent JsonBody(string json)
        {
            return new StringContent(json, Encoding.UTF8, "application/json");
        }

        private static ConscienceEngine NewConscience(TestEnvironment environment, IStructuredLanguageModel model)
        {
            JsonLinesJudgmentStore store = new JsonLinesJudgmentStore(environment.StorePath);
            ConscienceJudge judge = new ConscienceJudge(model, store, new OwnerScope(environment.Config().Owner), TimeSpan.FromSeconds(60));
            return new ConscienceEngine(judge);
        }

        private static async Task<WebApplication> StartAsync(ConscienceEngine conscience)
        {
            WebApplicationBuilder builder = WebApplication.CreateBuilder();
            builder.WebHost.UseTestServer();
            WebApplication app = builder.Build();
            HttpEndpoint.Map(app, conscience);
            await app.StartAsync();
            return app;
        }

    }
}
