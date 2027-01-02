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

    /// <summary>Limits for the repository audit.</summary>
    [System.Runtime.Serialization.DataContract]
    public sealed class RepositoryAuditOptions
    {
        /// <summary>The site origin used to resolve canonical and hreflang checks, for example <c>https://example.com</c>. When null, the page's canonical origin is used.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [System.Runtime.Serialization.DataMember(Order = 1)]
        public string? BaseUrl { get; set; }

        /// <summary>Directories to skip. The default is dependency, build, VCS and tool output.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [System.Runtime.Serialization.DataMember(Order = 0)]
        public string[] ExcludeDirectories { get; set; } = new[]
        {
            ".git", ".hg", ".svn", ".next", ".nuxt", ".output", ".svelte-kit", ".astro", ".turbo", ".cache",
            "node_modules", "bower_components", "vendor", "bin", "obj", "dist", "build", "out", "coverage",
            "target", ".venv", "venv", "__pycache__", "Pods",
        };

        /// <summary>Candidate agent feed files, relative to the repository or a static root.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [System.Runtime.Serialization.DataMember(Order = 3)]
        public string[] FeedPaths { get; set; } = new[] { "openai.json", "feed.json", "products.jsonl" };

        /// <summary>The most files to inspect. Reaching it adds a warning. Default 50,000.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [System.Runtime.Serialization.DataMember(Order = 2)]
        public int MaxFiles { get; set; } = 50000;
    }
}
