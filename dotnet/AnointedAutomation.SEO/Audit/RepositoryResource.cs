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

    /// <summary>One agent-facing file the audit looked for in the repository.</summary>
    public sealed class RepositoryResource
    {
        /// <summary>Creates a resource record.</summary>
        /// <param name="path">The URL path, for example <c>/robots.txt</c>.</param>
        /// <param name="file">The repository-relative file, or an empty string when it is absent.</param>
        public RepositoryResource(string path, string file)
        {
            Path = path;
            File = file;
        }

        /// <summary>The repository-relative file, or an empty string when it is absent.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string File { get; }

        /// <summary>True when the file exists.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public bool Found
        {
            get { return File.Length > 0; }
        }

        /// <summary>The URL path.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Path { get; }
    }
}
