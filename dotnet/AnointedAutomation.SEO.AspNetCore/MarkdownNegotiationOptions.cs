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
}
