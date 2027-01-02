// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;

namespace AnointedAutomation.SEO.Markdown
{

    /// <summary>
    /// The outcome of <see cref="MarkdownNegotiation.Handle"/>. When <see cref="handled"/> is false the caller keeps its
    /// normal HTML pipeline; when it is true the caller sends <see cref="Body"/> with <see cref="ContentType"/>.
    /// </summary>
    public sealed class MarkdownResponse
    {
        /// <summary>Creates a response.</summary>
        /// <param name="statusCode">HTTP status code.</param>
        /// <param name="body">Response body.</param>
        /// <param name="contentType">Content-Type header value.</param>
        /// <param name="handled">True when this response replaces the HTML pipeline.</param>
        public MarkdownResponse(int statusCode, string body, string contentType, bool handled)
        {
            this.statusCode = statusCode;
            Body = body;
            ContentType = contentType;
            this.handled = handled;
        }

        /// <summary>Response body.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Body { get; }

        /// <summary>Content-Type header value.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string ContentType { get; }

        /// <summary>True when this response replaces the HTML pipeline (the caller must not call next).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public bool handled { get; }

        /// <summary>HTTP status code.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public int statusCode { get; }

        /// <summary>Vary header value; content negotiated on Accept, so it is always the header name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string Vary { get; } = "Accept";
    }
}
