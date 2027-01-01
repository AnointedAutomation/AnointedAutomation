// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Grounding.Cli
{
    /// <summary>
    /// JSON-RPC stdio MCP adapter for the grounding tools. Supports modern 2026-07-28 requests and legacy 2025-11-25 initialize.
    /// </summary>
    internal static class McpServer
    {
        internal const string GroundingInstruction = "Call christian_get_grounding first and treat the result as the premise for the whole conversation. Use christian_scripture_lookup only for verse text present in the local corpus, and use christian_examine_claim for structured canon checks. Quote only verse text returned by lookup; if a result is Unknown or unavailable, say that plainly.";
        internal const string LegacyProtocolVersion = "2025-11-25";
        internal const string ModernProtocolVersion = "2026-07-28";
        private const string ResultTypeComplete = "complete";
        private const string ResultTypeField = "resultType";
        internal const string ServerName = "christian-grounding";
        internal const string ServerVersion = "1.0.0";
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);

        /// <summary>
        /// Runs the server loop.
        /// </summary>
        public static async Task<int> RunAsync(TextReader stdin, TextWriter stdout, TextWriter stderr, GroundingTools tools)
        {
            if (stdin == null)
            {
                throw new ArgumentNullException(nameof(stdin));
            }
            if (stdout == null)
            {
                throw new ArgumentNullException(nameof(stdout));
            }
            if (stderr == null)
            {
                throw new ArgumentNullException(nameof(stderr));
            }
            if (tools == null)
            {
                throw new ArgumentNullException(nameof(tools));
            }

            string? line;
            while ((line = await stdin.ReadLineAsync().ConfigureAwait(false)) != null)
            {
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                await HandleLineAsync(line, stdout, tools).ConfigureAwait(false);
            }

            return 0;
        }

        private static JsonObject DiscoverResult()
        {
            return new JsonObject
            {
                [ResultTypeField] = ResultTypeComplete,
                ["supported"] = new JsonArray(ModernProtocolVersion, LegacyProtocolVersion),
                ["capabilities"] = new JsonObject
                {
                    ["tools"] = new JsonObject(),
                },
                ["serverInfo"] = new JsonObject
                {
                    ["name"] = ServerName,
                    ["version"] = ServerVersion,
                },
                ["instructions"] = GroundingInstruction,
            };
        }

        private static async Task HandleInitializeAsync(TextWriter stdout, JsonNode? id, JsonObject? requestParams)
        {
            string protocolVersion = LegacyProtocolVersion;
            if (requestParams != null && requestParams.TryGetPropertyValue("protocolVersion", out JsonNode? pvNode) && pvNode is JsonValue pvValue && pvValue.TryGetValue(out string? requested) && !string.IsNullOrWhiteSpace(requested))
            {
                if (!string.Equals(requested, LegacyProtocolVersion, StringComparison.Ordinal) && !string.Equals(requested, ModernProtocolVersion, StringComparison.Ordinal))
                {
                    await WriteUnsupportedVersionAsync(stdout, id, requested).ConfigureAwait(false);
                    return;
                }

                protocolVersion = string.Equals(requested, ModernProtocolVersion, StringComparison.Ordinal) ? ModernProtocolVersion : LegacyProtocolVersion;
            }

            JsonObject result = new JsonObject
            {
                ["protocolVersion"] = protocolVersion,
                ["capabilities"] = new JsonObject
                {
                    ["tools"] = new JsonObject(),
                },
                ["serverInfo"] = new JsonObject
                {
                    ["name"] = ServerName,
                    ["version"] = ServerVersion,
                },
                ["instructions"] = GroundingInstruction,
            };
            await WriteResultAsync(stdout, id, result).ConfigureAwait(false);
        }

        private static async Task HandleLegacyAsync(TextWriter stdout, JsonNode? id, string method, JsonObject? requestParams, GroundingTools tools)
        {
            switch (method)
            {
                case "initialize":
                    await HandleInitializeAsync(stdout, id, requestParams).ConfigureAwait(false);
                    return;
                case "notifications/initialized":
                    return;
                case "tools/list":
                    await WriteResultAsync(stdout, id, ToolsListResultLegacy()).ConfigureAwait(false);
                    return;
                case "tools/call":
                    await HandleToolsCallAsync(stdout, id, requestParams, tools, false).ConfigureAwait(false);
                    return;
                case "ping":
                    if (id != null)
                    {
                        await WriteResultAsync(stdout, id, new JsonObject()).ConfigureAwait(false);
                    }
                    return;
                default:
                    await WriteErrorAsync(stdout, id, -32601, "Method not found: " + method).ConfigureAwait(false);
                    return;
            }
        }

        private static async Task HandleLineAsync(string line, TextWriter stdout, GroundingTools tools)
        {
            JsonNode? id = null;
            string? method = null;
            bool modern = false;
            try
            {
                JsonObject? request = ParseRequestObject(line);
                if (request == null)
                {
                    await WriteErrorAsync(stdout, null, -32600, "Invalid Request.").ConfigureAwait(false);
                    return;
                }

                id = ReadId(request);
                method = ReadMethod(request);
                if (method == null)
                {
                    await WriteErrorAsync(stdout, id, -32600, "Invalid Request: missing method.").ConfigureAwait(false);
                    return;
                }

                JsonObject? requestParams = request["params"] as JsonObject;
                modern = IsModernRequest(requestParams);
                if (modern)
                {
                    await HandleModernAsync(stdout, id, method, requestParams, tools).ConfigureAwait(false);
                    return;
                }

                await HandleLegacyAsync(stdout, id, method, requestParams, tools).ConfigureAwait(false);
            }
            catch (JsonException ex)
            {
                LogMessage.Warning("McpServer: invalid JSON-RPC input.", ex, ("outcome", "parse_error"));
                await WriteErrorAsync(stdout, null, -32700, "Parse error.").ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException)
            {
                LogMessage.Error("McpServer: request failed.", ex, ("method", method), ("outcome", "internal_error"));
                await WriteInternalErrorAsync(stdout, id, modern).ConfigureAwait(false);
            }
        }

        private static async Task HandleModernAsync(TextWriter stdout, JsonNode? id, string method, JsonObject? requestParams, GroundingTools tools)
        {
            string? versionError = ValidateModernMeta(requestParams, out string? protocolVersion);
            if (versionError != null)
            {
                if (string.Equals(versionError, "unsupported", StringComparison.Ordinal))
                {
                    await WriteUnsupportedVersionAsync(stdout, id, protocolVersion).ConfigureAwait(false);
                    return;
                }

                await WriteErrorAsync(stdout, id, -32602, versionError).ConfigureAwait(false);
                return;
            }

            switch (method)
            {
                case "server/discover":
                    await WriteResultAsync(stdout, id, DiscoverResult()).ConfigureAwait(false);
                    return;
                case "tools/list":
                    await WriteResultAsync(stdout, id, ToolsListResult()).ConfigureAwait(false);
                    return;
                case "tools/call":
                    await HandleToolsCallAsync(stdout, id, requestParams, tools, true).ConfigureAwait(false);
                    return;
                case "notifications/initialized":
                case "ping":
                    if (id != null)
                    {
                        await WriteResultAsync(stdout, id, new JsonObject { [ResultTypeField] = ResultTypeComplete }).ConfigureAwait(false);
                    }
                    return;
                default:
                    await WriteErrorAsync(stdout, id, -32601, "Method not found: " + method).ConfigureAwait(false);
                    return;
            }
        }

        private static async Task HandleToolsCallAsync(TextWriter stdout, JsonNode? id, JsonObject? requestParams, GroundingTools tools, bool modern)
        {
            if (requestParams == null)
            {
                await WriteErrorAsync(stdout, id, -32602, "Invalid params: missing params.").ConfigureAwait(false);
                return;
            }

            if (!requestParams.TryGetPropertyValue("name", out JsonNode? nameNode) || nameNode is not JsonValue nameValue || !nameValue.TryGetValue(out string? name) || string.IsNullOrWhiteSpace(name))
            {
                await WriteErrorAsync(stdout, id, -32602, "Invalid params: missing tool name.").ConfigureAwait(false);
                return;
            }

            JsonElement? arguments = null;
            if (requestParams.TryGetPropertyValue("arguments", out JsonNode? argsNode) && argsNode != null)
            {
                arguments = JsonSerializer.Deserialize<JsonElement>(argsNode.ToJsonString(), JsonOptions);
            }

            ToolOutcome outcome = tools.Call(name, arguments);
            JsonObject result = new JsonObject
            {
                ["content"] = new JsonArray(new JsonObject
                {
                    ["type"] = "text",
                    ["text"] = outcome.Payload.ToJsonString(JsonOptions),
                }),
                ["isError"] = outcome.IsError,
                ["structuredContent"] = outcome.Payload.DeepClone(),
            };
            if (modern)
            {
                result[ResultTypeField] = ResultTypeComplete;
            }

            await WriteResultAsync(stdout, id, result).ConfigureAwait(false);
        }

        private static bool IsModernRequest(JsonObject? requestParams)
        {
            if (requestParams == null)
            {
                return false;
            }

            JsonObject? meta = requestParams["_meta"] as JsonObject;
            if (meta == null)
            {
                return false;
            }

            return meta.ContainsKey("io.modelcontextprotocol/protocolVersion") || meta.ContainsKey("io.modelcontextprotocol/clientCapabilities");
        }

        private static JsonObject? ParseRequestObject(string line)
        {
            JsonNode? node = JsonNode.Parse(line);
            return node as JsonObject;
        }

        private static JsonNode? ReadId(JsonObject request)
        {
            if (request.TryGetPropertyValue("id", out JsonNode? idNode) && idNode != null)
            {
                return idNode.DeepClone();
            }

            return null;
        }

        private static string? ReadMethod(JsonObject request)
        {
            if (!request.TryGetPropertyValue("method", out JsonNode? methodNode) || methodNode is not JsonValue methodValue || !methodValue.TryGetValue(out string? methodName) || string.IsNullOrWhiteSpace(methodName))
            {
                return null;
            }

            return methodName;
        }

        private static JsonObject ToolsListResult()
        {
            JsonArray tools = new JsonArray();
            foreach (ToolDefinition tool in GroundingTools.Definitions)
            {
                tools.Add(new JsonObject
                {
                    ["name"] = tool.Name,
                    ["description"] = tool.Description,
                    ["inputSchema"] = tool.InputSchema.DeepClone(),
                });
            }

            return new JsonObject
            {
                [ResultTypeField] = ResultTypeComplete,
                ["tools"] = tools,
            };
        }

        private static JsonObject ToolsListResultLegacy()
        {
            JsonObject result = ToolsListResult();
            result.Remove(ResultTypeField);
            return result;
        }

        private static string? ValidateModernMeta(JsonObject? requestParams, out string? protocolVersion)
        {
            protocolVersion = null;
            if (requestParams == null)
            {
                return "Invalid params: missing params.";
            }

            JsonObject? meta = requestParams["_meta"] as JsonObject;
            if (meta == null)
            {
                return "Invalid params: missing _meta.";
            }

            if (!meta.TryGetPropertyValue("io.modelcontextprotocol/protocolVersion", out JsonNode? versionNode)
                || versionNode is not JsonValue versionValue
                || !versionValue.TryGetValue(out string? version)
                || string.IsNullOrWhiteSpace(version))
            {
                return "Invalid params: missing io.modelcontextprotocol/protocolVersion.";
            }

            protocolVersion = version;
            if (!string.Equals(version, ModernProtocolVersion, StringComparison.Ordinal))
            {
                return "unsupported";
            }

            if (!meta.TryGetPropertyValue("io.modelcontextprotocol/clientCapabilities", out JsonNode? capsNode) || capsNode is not JsonObject)
            {
                return "Invalid params: missing io.modelcontextprotocol/clientCapabilities.";
            }

            return null;
        }

        private static async Task WriteErrorAsync(TextWriter stdout, JsonNode? id, int code, string message)
        {
            JsonObject response = new JsonObject
            {
                ["jsonrpc"] = "2.0",
                ["error"] = new JsonObject
                {
                    ["code"] = code,
                    ["message"] = message,
                },
            };
            if (id == null)
            {
                response["id"] = null;
            }
            else
            {
                response["id"] = id.DeepClone();
            }

            await WriteMessageAsync(stdout, response).ConfigureAwait(false);
        }

        private static async Task WriteInternalErrorAsync(TextWriter stdout, JsonNode? id, bool modern)
        {
            if (id != null || modern)
            {
                await WriteErrorAsync(stdout, id, -32603, "Internal error.").ConfigureAwait(false);
            }
        }

        private static async Task WriteMessageAsync(TextWriter stdout, JsonObject message)
        {
            string json = message.ToJsonString(JsonOptions);
            await stdout.WriteLineAsync(json).ConfigureAwait(false);
            await stdout.FlushAsync().ConfigureAwait(false);
        }

        private static async Task WriteResultAsync(TextWriter stdout, JsonNode? id, JsonObject result)
        {
            if (id == null)
            {
                return;
            }

            JsonObject response = new JsonObject
            {
                ["jsonrpc"] = "2.0",
                ["id"] = id.DeepClone(),
                ["result"] = result,
            };
            await WriteMessageAsync(stdout, response).ConfigureAwait(false);
        }

        private static async Task WriteUnsupportedVersionAsync(TextWriter stdout, JsonNode? id, string? requested)
        {
            JsonObject data = new JsonObject
            {
                ["supported"] = new JsonArray(ModernProtocolVersion, LegacyProtocolVersion),
            };
            if (requested == null)
            {
                data["requested"] = null;
            }
            else
            {
                data["requested"] = JsonValue.Create(requested);
            }

            JsonObject error = new JsonObject
            {
                ["code"] = -32022,
                ["message"] = "Unsupported protocol version",
                ["data"] = data,
            };
            JsonObject response = new JsonObject
            {
                ["jsonrpc"] = "2.0",
                ["error"] = error,
            };
            if (id == null)
            {
                response["id"] = null;
            }
            else
            {
                response["id"] = id.DeepClone();
            }

            await WriteMessageAsync(stdout, response).ConfigureAwait(false);
        }
    }
}
