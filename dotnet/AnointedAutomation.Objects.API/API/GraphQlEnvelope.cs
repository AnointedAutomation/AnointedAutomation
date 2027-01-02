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
    /// Parses GraphQL response bodies into a <see cref="GraphQlResult"/>. Never throws: malformed or
    /// empty bodies become <see cref="GraphQlResult.TransportErrors"/> entries.
    /// </summary>
    public static class GraphQlEnvelope
    {
        /// <summary>
        /// Parses a GraphQL response body. Never throws.
        /// </summary>
        /// <param name="body">Raw HTTP response body; may be null, empty, or malformed</param>
        /// <returns>The parsed result</returns>
        public static GraphQlResult Read(string? body)
        {
            return Read(body, null);
        }

        /// <summary>
        /// Parses a GraphQL response body. Never throws. A parse-failure entry names the HTTP status (when given),
        /// the byte where JSON parsing stopped and a short single-line snippet of the body (an HTML 502 or a
        /// Cloudflare page is recognizable from it).
        /// </summary>
        /// <param name="body">Raw HTTP response body; may be null, empty, or malformed</param>
        /// <param name="httpStatus">The HTTP status code of the response, or null when unknown</param>
        /// <returns>The parsed result</returns>
        public static GraphQlResult Read(string? body, int? httpStatus)
        {
            string status = httpStatus.HasValue ? " (HTTP " + httpStatus.Value + ")" : string.Empty;
            if (string.IsNullOrWhiteSpace(body))
            {
                return new GraphQlResult(
                    default,
                    false,
                    new string[] { "GraphQL response body was empty" + status },
                    Array.Empty<GraphQlError>());
            }

            JsonDocument document;
            try
            {
                document = JsonDocument.Parse(body);
            }
            catch (JsonException ex)
            {
                LogMessage.Warning("GraphQlEnvelope: the GraphQL response body was not valid JSON" + status + " at line " + ex.LineNumber + " byte " + ex.BytePositionInLine + ".", ex);
                return new GraphQlResult(
                    default,
                    false,
                    new string[] { "GraphQL response body was not valid JSON" + status + " at line " + ex.LineNumber + " byte " + ex.BytePositionInLine + ": " + ResponseJson.Snippet(body) },
                    Array.Empty<GraphQlError>());
            }

            using (document)
            {
                JsonElement root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object)
                {
                    return new GraphQlResult(
                        default,
                        false,
                        new string[] { "GraphQL response body was not a JSON object" + status + ": " + ResponseJson.Snippet(body) },
                        Array.Empty<GraphQlError>());
                }

                JsonElement data = default;
                bool hasData = false;
                if (root.TryGetProperty("data", out JsonElement dataElement)
                    && dataElement.ValueKind != JsonValueKind.Null
                    && dataElement.ValueKind != JsonValueKind.Undefined)
                {
                    data = dataElement.Clone();
                    hasData = true;
                }

                List<string> transportErrors = new List<string>();
                List<GraphQlError> errors = new List<GraphQlError>();
                ReadErrors(root, transportErrors, errors);

                return new GraphQlResult(data, hasData, transportErrors, errors);
            }
        }

        private static GraphQlError ReadError(JsonElement error)
        {
            string message = error.TryGetProperty("message", out JsonElement messageElement)
                && messageElement.ValueKind == JsonValueKind.String
                    ? messageElement.ToString()
                    : "GraphQL error without a message";
            string? path = error.TryGetProperty("path", out JsonElement pathElement)
                && pathElement.ValueKind != JsonValueKind.Null
                    ? pathElement.GetRawText()
                    : null;
            string? extensions = error.TryGetProperty("extensions", out JsonElement extensionsElement)
                && extensionsElement.ValueKind != JsonValueKind.Null
                    ? extensionsElement.GetRawText()
                    : null;

            return new GraphQlError(message, path, extensions);
        }

        private static void ReadErrors(JsonElement root, List<string> transportErrors, List<GraphQlError> errors)
        {
            if (root.TryGetProperty("errors", out JsonElement errorsElement)
                && errorsElement.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement error in errorsElement.EnumerateArray())
                {
                    if (error.ValueKind != JsonValueKind.Object)
                    {
                        continue;
                    }

                    GraphQlError parsed = ReadError(error);
                    transportErrors.Add(parsed.Message);
                    errors.Add(parsed);
                }
            }
        }
    }
}
