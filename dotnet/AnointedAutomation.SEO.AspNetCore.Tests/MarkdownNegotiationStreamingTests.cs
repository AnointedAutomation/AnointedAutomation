// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipelines;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Xunit;

namespace AnointedAutomation.SEO.AspNetCore.Tests
{
    /// <summary>
    /// Runs the middleware over a response that starts on its first write, like Kestrel: headers are fixed the moment a
    /// byte goes out, so Vary: Accept must be added before then, not after the handler returns.
    /// </summary>
    public sealed class MarkdownNegotiationStreamingTests
    {
        private const string Page =
            "<html><head><title>Pricing</title></head><body>"
            + "<nav>Menu</nav><h1>Pricing</h1><p>Simple pricing.</p>"
            + "</body></html>";

        [Fact]
        public async Task An_encoded_html_body_passes_through_byte_for_byte()
        {
            byte[] body = new byte[] { 0x1F, 0x8B, 0x08, 0x00, 0x01, 0x02, 0x03 };

            StartOnWriteResponse response = await RunAsync("text/markdown", "text/html", body, contentEncoding: "gzip");

            Assert.StartsWith("text/html", response.ContentTypeAtStart);
            Assert.Contains("Accept", response.VaryAtStart);
            Assert.Equal(body, response.Wire.ToArray());
        }

        [Fact]
        public async Task A_body_exactly_at_the_cap_is_still_converted()
        {
            byte[] body = Encoding.UTF8.GetBytes(Page);
            MarkdownNegotiationOptions options = new MarkdownNegotiationOptions { MaxBufferBytes = body.Length };

            StartOnWriteResponse response = await RunAsync("text/markdown", "text/html", body, options, chunks: 3);

            Assert.StartsWith("text/markdown", response.ContentTypeAtStart);
            Assert.Contains("# Pricing", response.WireText);
        }

        [Fact]
        public async Task A_body_one_byte_over_the_cap_streams_through_as_the_original_html()
        {
            byte[] body = Encoding.UTF8.GetBytes(Page);
            MarkdownNegotiationOptions options = new MarkdownNegotiationOptions { MaxBufferBytes = body.Length - 1 };

            StartOnWriteResponse response = await RunAsync("text/markdown", "text/html", body, options, chunks: 3);

            Assert.StartsWith("text/html", response.ContentTypeAtStart);
            Assert.Contains("Accept", response.VaryAtStart);
            Assert.Equal(Page, response.WireText);
        }

        [Theory]
        [InlineData(0L)]
        [InlineData(-1L)]
        public void A_cap_that_is_not_positive_is_refused_at_startup(long cap)
        {
            MarkdownNegotiationOptions options = new MarkdownNegotiationOptions { MaxBufferBytes = cap };

            Assert.Throws<ArgumentOutOfRangeException>(() => new MarkdownNegotiationMiddleware(current => Task.CompletedTask, options));
        }

        [Fact]
        public async Task A_markdown_answer_under_the_cap_is_converted_and_carries_vary_accept()
        {
            StartOnWriteResponse response = await RunAsync("text/markdown", "text/html", Encoding.UTF8.GetBytes(Page));

            Assert.StartsWith("text/markdown", response.ContentTypeAtStart);
            Assert.Contains("Accept", response.VaryAtStart);
            Assert.Contains("# Pricing", response.WireText);
            Assert.DoesNotContain("<html>", response.WireText);
        }

        [Fact]
        public async Task A_non_html_body_passes_through_on_a_markdown_request()
        {
            StartOnWriteResponse response = await RunAsync("text/markdown", "application/json", Encoding.UTF8.GetBytes("{\"a\":1}"));

            Assert.StartsWith("application/json", response.ContentTypeAtStart);
            Assert.Equal(string.Empty, response.VaryAtStart);
            Assert.Equal("{\"a\":1}", response.WireText);
        }

        [Fact]
        public async Task A_streamed_non_html_response_gets_no_vary()
        {
            StartOnWriteResponse response = await RunAsync("text/html", "application/json", Encoding.UTF8.GetBytes("{\"a\":1}"));

            Assert.True(response.HasStarted);
            Assert.Equal(string.Empty, response.VaryAtStart);
            Assert.Equal("{\"a\":1}", response.WireText);
        }

        [Fact]
        public async Task Html_streamed_to_a_started_response_carries_vary_accept_on_the_wire()
        {
            StartOnWriteResponse response = await RunAsync("text/html", "text/html; charset=utf-8", Encoding.UTF8.GetBytes(Page));

            Assert.True(response.HasStarted);
            Assert.Contains("Accept", response.VaryAtStart);
            Assert.Equal(Page, response.WireText);
        }

        [Fact]
        public void The_default_cap_is_the_documented_value()
        {
            Assert.Equal(MarkdownNegotiationOptions.DefaultMaxBufferBytes, new MarkdownNegotiationOptions().MaxBufferBytes);
            Assert.Equal(4L * 1024L * 1024L, MarkdownNegotiationOptions.DefaultMaxBufferBytes);
        }

        private static async Task<StartOnWriteResponse> RunAsync(
            string accept,
            string contentType,
            byte[] body,
            MarkdownNegotiationOptions? options = null,
            string? contentEncoding = null,
            int chunks = 1)
        {
            StartOnWriteResponse response = new StartOnWriteResponse();
            FeatureCollection features = new FeatureCollection();
            features.Set<IHttpRequestFeature>(new HttpRequestFeature());
            features.Set<IHttpResponseFeature>(response);
            features.Set<IHttpResponseBodyFeature>(response);
            DefaultHttpContext context = new DefaultHttpContext(features);
            context.Request.Method = "GET";
            context.Request.Path = "/pricing";
            context.Request.Headers.Accept = accept;

            MarkdownNegotiationMiddleware middleware = new MarkdownNegotiationMiddleware(
                async current =>
                {
                    current.Response.StatusCode = StatusCodes.Status200OK;
                    current.Response.ContentType = contentType;
                    if (contentEncoding != null)
                    {
                        current.Response.Headers.ContentEncoding = contentEncoding;
                    }
                    int size = (body.Length + chunks - 1) / chunks;
                    for (int offset = 0; offset < body.Length; offset += size)
                    {
                        await current.Response.Body.WriteAsync(body, offset, Math.Min(size, body.Length - offset));
                    }
                },
                options == null ? new MarkdownNegotiationOptions() : options);

            await middleware.InvokeAsync(context);
            return response;
        }

        /// <summary>A response whose HasStarted flips, and whose OnStarting callbacks run, on the first write.</summary>
        private sealed class StartOnWriteResponse : IHttpResponseFeature, IHttpResponseBodyFeature
        {
            private readonly List<KeyValuePair<Func<object, Task>, object>> _starting = new List<KeyValuePair<Func<object, Task>, object>>();
            private readonly StartOnWriteStream _stream;
            private PipeWriter? _writer;

            public StartOnWriteResponse()
            {
                _stream = new StartOnWriteStream(this);
            }

            public Stream Body { get { return _stream; } set { throw new NotSupportedException(); } }

            public string ContentTypeAtStart { get; private set; } = string.Empty;

            public bool HasStarted { get; private set; }

            public IHeaderDictionary Headers { get; set; } = new HeaderDictionary();

            public string? ReasonPhrase { get; set; }

            public int StatusCode { get; set; } = 200;

            public Stream Stream { get { return _stream; } }

            public string VaryAtStart { get; private set; } = string.Empty;

            public MemoryStream Wire { get; } = new MemoryStream();

            public string WireText { get { return Encoding.UTF8.GetString(Wire.ToArray()); } }

            public PipeWriter Writer
            {
                get
                {
                    if (_writer == null)
                    {
                        _writer = PipeWriter.Create(_stream);
                    }
                    return _writer;
                }
            }

            public Task CompleteAsync()
            {
                return StartAsync();
            }

            public void DisableBuffering()
            {
            }

            public void OnCompleted(Func<object, Task> callback, object state)
            {
            }

            public void OnStarting(Func<object, Task> callback, object state)
            {
                _starting.Add(new KeyValuePair<Func<object, Task>, object>(callback, state));
            }

            public Task SendFileAsync(string path, long offset, long? count, CancellationToken cancellationToken = default)
            {
                throw new NotSupportedException();
            }

            public async Task StartAsync(CancellationToken cancellationToken = default)
            {
                if (HasStarted)
                {
                    return;
                }
                for (int i = _starting.Count - 1; i >= 0; i--)
                {
                    await _starting[i].Key(_starting[i].Value);
                }
                HasStarted = true;
                VaryAtStart = Headers.Vary.ToString();
                ContentTypeAtStart = Headers.ContentType.ToString();
            }
        }

        private sealed class StartOnWriteStream : Stream
        {
            private readonly StartOnWriteResponse _owner;

            public StartOnWriteStream(StartOnWriteResponse owner)
            {
                _owner = owner;
            }

            public override bool CanRead { get { return false; } }

            public override bool CanSeek { get { return false; } }

            public override bool CanWrite { get { return true; } }

            public override long Length { get { throw new NotSupportedException(); } }

            public override long Position { get { throw new NotSupportedException(); } set { throw new NotSupportedException(); } }

            public override void Flush()
            {
                _owner.StartAsync().GetAwaiter().GetResult();
            }

            public override Task FlushAsync(CancellationToken cancellationToken)
            {
                return _owner.StartAsync(cancellationToken);
            }

            public override int Read(byte[] buffer, int offset, int count)
            {
                throw new NotSupportedException();
            }

            public override long Seek(long offset, SeekOrigin origin)
            {
                throw new NotSupportedException();
            }

            public override void SetLength(long value)
            {
                throw new NotSupportedException();
            }

            public override void Write(byte[] buffer, int offset, int count)
            {
                _owner.StartAsync().GetAwaiter().GetResult();
                _owner.Wire.Write(buffer, offset, count);
            }

            public override async Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
            {
                await _owner.StartAsync(cancellationToken);
                await _owner.Wire.WriteAsync(buffer, offset, count, cancellationToken);
            }

            public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
            {
                await _owner.StartAsync(cancellationToken);
                _owner.Wire.Write(buffer.Span);
            }
        }
    }
}
