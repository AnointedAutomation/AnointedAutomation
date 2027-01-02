// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//
// Vendor-neutral GraphQL response envelope reader. Consolidates the duplicated top-level errors[]
// checks and data.{mutation}.userErrors[] parsers that were hand-rolled across consuming apps
// (the shape matches Shopify Admin GraphQL, but nothing here is Shopify-specific).
// Edited 2026-10-28: errors carry codes, paths, userError fields, HTTP status and a body snippet for log readers.

using System;
using System.Collections.Generic;
using System.Text.Json;
using AnointedAutomation.Logging;
using AnointedAutomation.Serialization.Json;

namespace AnointedAutomation.Objects.API
{
    /// <summary>
    /// A single GraphQL error entry from a top-level errors[] array.
    /// </summary>
    public sealed class GraphQlError
    {
        /// <summary>
        /// Creates a GraphQL error entry.
        /// </summary>
        /// <param name="message">Human-readable error message</param>
        /// <param name="path">Raw JSON of the error's path array, or null when absent</param>
        /// <param name="extensions">Raw JSON of the error's extensions object, or null when absent</param>
        public GraphQlError(string message, string? path, string? extensions)
        {
            Message = message;
            Path = path;
            Extensions = extensions;
        }

        /// <summary>
        /// Raw JSON text of the error's extensions object, or null when the error carried no extensions.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string? Extensions { get; }

        /// <summary>
        /// Human-readable error message.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Message { get; }

        /// <summary>
        /// Raw JSON text of the error's path array, or null when the error carried no path.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string? Path { get; }
    }
}
