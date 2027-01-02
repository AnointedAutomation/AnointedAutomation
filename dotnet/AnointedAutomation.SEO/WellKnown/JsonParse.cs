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
    /// The outcome of reading a document: the document, or the reason it could not be read, so the caller reports a
    /// finding instead of throwing.
    /// </summary>
    internal sealed class JsonParse
    {
        /// <summary>The document, or null when the text is not JSON.</summary>
        internal JsonDocument? document;

        /// <summary>The parser's message when the text is not JSON, or null.</summary>
        internal string? message;
    }
}
