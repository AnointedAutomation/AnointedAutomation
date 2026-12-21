// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.SEO.Markdown;
using Microsoft.AspNetCore.Http;

namespace AnointedAutomation.SEO.AspNetCore
{
    /// <summary>Options for <see cref="MarkdownNegotiationMiddleware"/>.</summary>
    public sealed class MarkdownNegotiationOptions
    {
        /// <summary>The documented default for <see cref="MaxBufferBytes"/>: 4 MB.</summary>
        public const long DefaultMaxBufferBytes = 4L * 1024L * 1024L;

        /// <summary>
        /// When true (the default), a request for <c>/pricing.md</c> is rewritten to <c>/pricing</c> and answered with
        /// that page's Markdown, so agents can ask for a Markdown URL as well as through the Accept header.
        /// </summary>
        public bool AllowMarkdownPath { get; set; } = true;

        /// <summary>
        /// The largest response body buffered for conversion. A body that grows past it is streamed through unchanged as
        /// the original HTML, so one large page cannot hold unbounded memory. Must be positive; the middleware throws at
        /// startup otherwise. Defaults to <see cref="DefaultMaxBufferBytes"/>.
        /// </summary>
        public long MaxBufferBytes { get; set; } = DefaultMaxBufferBytes;
    }

    /// <summary>
    /// Serves a clean Markdown version of an HTML page when the request asks for it: <c>Accept: text/markdown</c>
    /// preferred over text/html by q-value, or the optional <c>.md</c> URL. The downstream HTML response is buffered,
    /// converted with <see cref="HtmlMarkdownConverter"/> and sent as <c>text/markdown; charset=utf-8</c>; every HTML
    /// and Markdown answer carries <c>Vary: Accept</c> (added as the response starts, so it is on the wire even when the
    /// downstream handler streams the page) so caches keep the two representations apart. Non-HTML responses, encoded
    /// (for example gzip) bodies and bodies over <see cref="MarkdownNegotiationOptions.MaxBufferBytes"/> pass through
    /// untouched. Register it with
    /// <see cref="SeoApplicationBuilderExtensions.UseMarkdownNegotiation"/>.
    /// </summary>
    public sealed class MarkdownNegotiationMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly MarkdownNegotiationOptions _options;

        /// <summary>Creates the middleware.</summary>
        /// <param name="next">The next middleware in the pipeline.</param>
        /// <param name="options">The negotiation options.</param>
        /// <exception cref="ArgumentNullException"><paramref name="next"/> or <paramref name="options"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><see cref="MarkdownNegotiationOptions.MaxBufferBytes"/> is not positive.</exception>
        public MarkdownNegotiationMiddleware(RequestDelegate next, MarkdownNegotiationOptions options)
        {
            if (next == null)
            {
                throw new ArgumentNullException(nameof(next));
            }
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }
            if (options.MaxBufferBytes <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(options), "MaxBufferBytes must be positive.");
            }
            _next = next;
            _options = options;
        }

        /// <summary>Handles one request.</summary>
        /// <param name="context">The request context.</param>
        /// <returns>A task that completes when the request is handled.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="context"/> is null.</exception>
        public async Task InvokeAsync(HttpContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            if (!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method))
            {
                await _next(context).ConfigureAwait(false);
                return;
            }

            // Every GET or HEAD answer can be negotiated, so an HTML or Markdown one must carry Vary: Accept. Adding it
            // as the response starts covers a handler that streams the page (the response has started by the time it
            // returns), which a check after _next would miss.
            context.Response.OnStarting(AddVaryWhenNegotiable, context.Response);

            string path = GetRequestPath(context);
            bool markdownPath = IsMarkdownPath(path, _options.AllowMarkdownPath);
            bool acceptsMarkdown = markdownPath
                || MarkdownNegotiation.AcceptsMarkdown(context.Request.Headers.Accept.ToString());

            if (!acceptsMarkdown)
            {
                await PassThroughWithoutNegotiationAsync(context, _next).ConfigureAwait(false);
                return;
            }

            PathString originalPath = context.Request.Path;
            if (markdownPath)
            {
                context.Request.Path = new PathString(path.Substring(0, path.Length - 3));
            }

            await NegotiateResponseAsync(_next, context, markdownPath, originalPath, _options).ConfigureAwait(false);
        }

        private static Task AddVaryWhenNegotiable(object state)
        {
            HttpResponse response = (HttpResponse)state;
            if (IsNegotiable(response.ContentType))
            {
                AppendVaryAccept(response);
            }
            return Task.CompletedTask;
        }

        private static void AppendVaryAccept(HttpResponse response)
        {
            string existing = response.Headers.Vary.ToString();
            if (existing.Length == 0)
            {
                response.Headers.Vary = "Accept";
                return;
            }
            string[] values = existing.Split(',');
            for (int i = 0; i < values.Length; i++)
            {
                string value = values[i].Trim();
                if (value.Equals("Accept", StringComparison.OrdinalIgnoreCase) || string.Equals(value, "*", StringComparison.Ordinal))
                {
                    return;
                }
            }
            response.Headers.Append("Vary", "Accept");
        }

        private static string GetRequestPath(HttpContext context)
        {
            string? path = context.Request.Path.Value;
            if (path == null || path.Length == 0)
            {
                return "/";
            }
            return path;
        }

        private static bool IsConvertibleResponse(HttpResponse response)
        {
            return !response.HasStarted
                && response.StatusCode == StatusCodes.Status200OK
                && IsHtml(response.ContentType)
                && response.Headers.ContentEncoding.Count == 0;
        }

        private static bool IsHtml(string? contentType)
        {
            return contentType != null && contentType.StartsWith("text/html", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsMarkdownPath(string path, bool allowMarkdownPath)
        {
            return allowMarkdownPath
                && path.Length > 3
                && path.EndsWith(".md", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsNegotiable(string? contentType)
        {
            return IsHtml(contentType)
                || (contentType != null && contentType.StartsWith("text/markdown", StringComparison.OrdinalIgnoreCase));
        }

        private static async Task NegotiateResponseAsync(RequestDelegate next, HttpContext context, bool markdownPath, PathString originalPath, MarkdownNegotiationOptions options)
        {
            Stream originalBody = context.Response.Body;
            using (CappedBufferStream buffer = new CappedBufferStream(originalBody, options.MaxBufferBytes))
            {
                context.Response.Body = buffer;
                try
                {
                    await next(context).ConfigureAwait(false);
                }
                finally
                {
                    context.Response.Body = originalBody;
                    if (markdownPath)
                    {
                        context.Request.Path = originalPath;
                    }
                }

                if (buffer.overflowed)
                {
                    // Over the cap: the body already streamed through unchanged.
                    return;
                }
                if (!IsConvertibleResponse(context.Response))
                {
                    await PassThroughBufferedAsync(context, originalBody, buffer).ConfigureAwait(false);
                    return;
                }

                await WriteMarkdownAsync(context, originalBody, buffer).ConfigureAwait(false);
            }
        }

        private static async Task PassThroughBufferedAsync(HttpContext context, Stream originalBody, CappedBufferStream buffer)
        {
            if (!context.Response.HasStarted && IsNegotiable(context.Response.ContentType))
            {
                AppendVaryAccept(context.Response);
            }
            await buffer.CopyBufferedToAsync(originalBody, context.RequestAborted).ConfigureAwait(false);
        }

        private static async Task PassThroughWithoutNegotiationAsync(HttpContext context, RequestDelegate next)
        {
            await next(context).ConfigureAwait(false);
            if (!context.Response.HasStarted && IsNegotiable(context.Response.ContentType))
            {
                AppendVaryAccept(context.Response);
            }
        }

        private static async Task WriteMarkdownAsync(HttpContext context, Stream originalBody, CappedBufferStream buffer)
        {
            string html = buffer.ReadBufferedText();
            byte[] markdown = Encoding.UTF8.GetBytes(HtmlMarkdownConverter.ToMarkdown(html));
            context.Response.ContentType = MarkdownNegotiation.MarkdownContentType;
            context.Response.ContentLength = markdown.Length;
            AppendVaryAccept(context.Response);
            if (HttpMethods.IsGet(context.Request.Method))
            {
                await originalBody.WriteAsync(markdown, 0, markdown.Length, context.RequestAborted).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// A write-only response body that buffers up to a cap. When a write would pass the cap, everything buffered so far
        /// and every later write go straight to the real body, so the response streams through unchanged and memory stays
        /// bounded.
        /// </summary>
        internal sealed class CappedBufferStream : Stream
        {
            private readonly long _cap;
            private readonly MemoryStream _buffer = new MemoryStream();
            private readonly Stream _inner;

            /// <summary>Creates the stream.</summary>
            /// <param name="inner">The real response body.</param>
            /// <param name="cap">The most bytes held in memory.</param>
            internal CappedBufferStream(Stream inner, long cap)
            {
                _inner = inner;
                _cap = cap;
            }

            /// <inheritdoc/>
            public override bool CanRead { get { return false; } }

            /// <inheritdoc/>
            public override bool CanSeek { get { return false; } }

            /// <inheritdoc/>
            public override bool CanWrite { get { return true; } }

            /// <inheritdoc/>
            public override long Length { get { throw new NotSupportedException(); } }

            /// <inheritdoc/>
            public override long Position
            {
                get { throw new NotSupportedException(); }
                set { throw new NotSupportedException(); }
            }

            /// <summary>True once the body went past the cap and switched to streaming through.</summary>
            internal bool overflowed { get; private set; }

            /// <inheritdoc/>
            public override void Flush()
            {
                if (overflowed)
                {
                    _inner.Flush();
                }
            }

            /// <inheritdoc/>
            public override Task FlushAsync(CancellationToken cancellationToken)
            {
                return overflowed ? _inner.FlushAsync(cancellationToken) : Task.CompletedTask;
            }

            /// <inheritdoc/>
            public override int Read(byte[] buffer, int offset, int count)
            {
                throw new NotSupportedException();
            }

            /// <inheritdoc/>
            public override long Seek(long offset, SeekOrigin origin)
            {
                throw new NotSupportedException();
            }

            /// <inheritdoc/>
            public override void SetLength(long value)
            {
                throw new NotSupportedException();
            }

            /// <inheritdoc/>
            public override void Write(byte[] buffer, int offset, int count)
            {
                Write(new ReadOnlySpan<byte>(buffer, offset, count));
            }

            /// <inheritdoc/>
            public override void Write(ReadOnlySpan<byte> buffer)
            {
                if (!overflowed && _buffer.Length + buffer.Length > _cap)
                {
                    overflowed = true;
                    _inner.Write(_buffer.GetBuffer(), 0, (int)_buffer.Length);
                    _buffer.SetLength(0);
                }
                if (overflowed)
                {
                    _inner.Write(buffer);
                }
                else
                {
                    _buffer.Write(buffer);
                }
            }

            /// <inheritdoc/>
            public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
            {
                return WriteAsync(new ReadOnlyMemory<byte>(buffer, offset, count), cancellationToken).AsTask();
            }

            /// <inheritdoc/>
            public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
            {
                if (!overflowed && _buffer.Length + buffer.Length > _cap)
                {
                    overflowed = true;
                    await _inner.WriteAsync(_buffer.GetBuffer().AsMemory(0, (int)_buffer.Length), cancellationToken).ConfigureAwait(false);
                    _buffer.SetLength(0);
                }
                if (overflowed)
                {
                    await _inner.WriteAsync(buffer, cancellationToken).ConfigureAwait(false);
                }
                else
                {
                    _buffer.Write(buffer.Span);
                }
            }

            /// <inheritdoc/>
            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    _buffer.Dispose();
                }
                base.Dispose(disposing);
            }

            /// <summary>Copies the buffered bytes to a stream.</summary>
            /// <param name="destination">Where the bytes go.</param>
            /// <param name="cancellationToken">Cancellation.</param>
            /// <returns>A task that completes when the bytes are written.</returns>
            internal async Task CopyBufferedToAsync(Stream destination, CancellationToken cancellationToken)
            {
                if (_buffer.Length == 0)
                {
                    return;
                }
                await destination.WriteAsync(_buffer.GetBuffer().AsMemory(0, (int)_buffer.Length), cancellationToken).ConfigureAwait(false);
            }

            /// <summary>Decodes the buffered bytes as UTF-8, honouring a byte order mark.</summary>
            /// <returns>The buffered text.</returns>
            internal string ReadBufferedText()
            {
                _buffer.Position = 0;
                using (StreamReader reader = new StreamReader(_buffer, Encoding.UTF8, true, 1024, leaveOpen: true))
                {
                    return reader.ReadToEnd();
                }
            }
        }
    }
}
