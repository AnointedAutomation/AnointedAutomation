// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using AnointedAutomation.Logging;

namespace AnointedAutomation.SEO.WellKnown
{

    /// <summary>
    /// One API of the catalog: the anchor and the optional RFC 9727 section 4 members.
    /// </summary>
    internal sealed class ApiEntry
    {
        /// <summary>Creates the entry.</summary>
        /// <param name="anchor">The API root.</param>
        /// <param name="serviceDesc">The API description link, or null.</param>
        /// <param name="serviceDoc">The documentation link, or null.</param>
        /// <param name="status">The status page link, or null.</param>
        internal ApiEntry(string anchor, string? serviceDesc, string? serviceDoc, string? status)
        {
            this.anchor = anchor;
            this.serviceDesc = serviceDesc;
            this.serviceDoc = serviceDoc;
            this.status = status;
        }

        /// <summary>The API root.</summary>
        internal string anchor { get; }

        /// <summary>The API description link, or null.</summary>
        internal string? serviceDesc { get; }

        /// <summary>The documentation link, or null.</summary>
        internal string? serviceDoc { get; }

        /// <summary>The status page link, or null.</summary>
        internal string? status { get; }
    }
}
