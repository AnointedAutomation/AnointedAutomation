// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.SEO.Crawling;
using AnointedAutomation.SEO.Meta;
using AnointedAutomation.SEO.Sitemaps;

using static AnointedAutomation.SEO.Audit.AuditUrls;

namespace AnointedAutomation.SEO.Audit
{
    /// <summary>One resource the audit fetched, and what came back.</summary>
    public sealed class AuditResource
    {
        /// <summary>Creates a resource record.</summary>
        /// <param name="path">The path or URL that was requested.</param>
        /// <param name="statusCode">The HTTP status code, or 0 when the request failed.</param>
        /// <param name="contentType">The response content type, when there was one.</param>
        /// <param name="failure">Why the request failed or was refused, when it was.</param>
        public AuditResource(string path, int statusCode, string? contentType = null, string? failure = null)
        {
            Path = path;
            this.statusCode = statusCode;
            ContentType = contentType;
            Failure = failure;
        }

        /// <summary>The response content type, when there was one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string? ContentType { get; }

        /// <summary>Why the request failed or was refused (the transport or guard error), or null when it was answered.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string? Failure { get; }

        /// <summary>True when the response status is 200.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public bool Found { get { return statusCode == 200; } }

        /// <summary>The path or URL that was requested.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Path { get; }

        /// <summary>The HTTP status code, or 0 when the request failed.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int statusCode { get; }
    }
}
