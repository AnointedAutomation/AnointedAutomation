// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using AnointedAutomation.SEO.Meta;
using AnointedAutomation.SEO.Sitemaps;
using AnointedAutomation.Logging;

namespace AnointedAutomation.SEO.Audit
{
    /// <summary>A public route found in the repository's source or static files.</summary>
    public sealed class PublicEndpoint
    {
        /// <summary>Creates an endpoint.</summary>
        /// <param name="path">The URL path, with <c>:name</c> and <c>*name</c> for dynamic segments.</param>
        /// <param name="kind">The kind: <c>page</c> or <c>api</c>.</param>
        /// <param name="file">The repository-relative file that defines the endpoint.</param>
        /// <param name="framework">The convention that matched, for example <c>next-app</c> or <c>html</c>.</param>
        public PublicEndpoint(string path, string kind, string file, string framework)
        {
            Path = path;
            Kind = kind;
            File = file;
            Framework = framework;
        }

        /// <summary>The repository-relative file that defines the endpoint.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string File { get; }

        /// <summary>The convention that matched.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string Framework { get; }

        /// <summary>The kind: <c>page</c> or <c>api</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Kind { get; }

        /// <summary>The URL path.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Path { get; }
    }
}
