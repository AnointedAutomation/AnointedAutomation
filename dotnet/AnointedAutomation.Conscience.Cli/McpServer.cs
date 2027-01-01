// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Concepts.Anthropic;
using ConscienceEngine = AnointedAutomation.Concepts.Conscience.Conscience;
using ConscienceAction = AnointedAutomation.Concepts.Conscience.ConscienceAction;
using ConscienceResult = AnointedAutomation.Concepts.Conscience.ConscienceResult;
using ConscienceJson = AnointedAutomation.Concepts.Conscience.ConscienceJson;
using AnointedAutomation.Concepts.Gemini;
using AnointedAutomation.Concepts.OpenAI;
using AnointedAutomation.Concepts.Reasoning.Language;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Conscience.Cli
{
    /// <summary>
    /// The MCP stdio server for the conscience_check tool. Implements JSON-RPC 2.0 over stdin/stdout
    /// with initialize, notifications/initialized, tools/list, and tools/call.
    /// </summary>
    public static class McpServer
    {
        private const string MethodField = "method";

        private const string RequestIdField = "requestId";

        private const string ToolName = "conscience_check";

        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false,
        };

        /// <summary>The transport and state failures around a request answered with -32603; any other exception propagates.</summary>
        private static readonly Type[] ProcessFailures = new[]
        {
            typeof(InvalidOperationException),
            typeof(ArgumentException),
            typeof(TimeoutException),
            typeof(HttpRequestException),
            typeof(TaskCanceledException)
        };

        /// <summary>The provider and interpretation failures answered with -32603; any other exception propagates.</summary>
        private static readonly Type[] ToolFailures = new[]
        {
            typeof(InterpretationRejectedException),
            typeof(AnthropicTransientException),
            typeof(AnthropicConfigurationException),
            typeof(OpenAITransientException),
            typeof(OpenAIConfigurationException),
            typeof(GeminiTransientException),
            typeof(GeminiConfigurationException)
        };

        /// <summary>
        /// Runs the MCP server loop reading from stdin and writing to stdout.
        /// </summary>
        /// <param name="stdin">The input stream.</param>
        /// <param name="stdout">The output stream (protocol only).</param>
        /// <param name="stderr">The error stream (logs only).</param>
        /// <param name="conscience">The conscience engine.</param>
        /// <returns>Exit code.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static async Task<int> RunAsync(TextReader stdin, TextWriter stdout, TextWriter stderr, ConscienceEngine conscience)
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
            if (conscience == null)
            {
                throw new ArgumentNullException(nameof(conscience));
            }

            string? line;
            while ((line = await stdin.ReadLineAsync().ConfigureAwait(false)) != null)
            {
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                await ProcessLineAsync(line, stdout, conscience).ConfigureAwait(false);
            }

            return ConscienceCli.AllowExitCode;
        }

        private static async Task DispatchAsync(
            string method,
            JsonElement? id,
            JsonElement? @params,
            TextWriter stdout,
            ConscienceEngine conscience)
        {
            switch (method)
            {
                case "initialize":
                    HandleInitialize(stdout, id, @params);
                    break;
                case "notifications/initialized":
                    // Notification, no response needed
                    break;
                case "tools/list":
                    HandleToolsList(stdout, id);
                    break;
                case "tools/call":
                    await HandleToolsCall(stdout, id, @params, conscience).ConfigureAwait(false);
                    break;
                default:
                    WriteErrorResponse(stdout, id, -32601, "Method not found: " + method);
                    break;
            }
        }

        private static void HandleInitialize(TextWriter stdout, JsonElement? id, JsonElement? @params)
        {
            string protocolVersion = "2024-11-05";
            if (@params.HasValue && @params.Value.TryGetProperty("protocolVersion", out JsonElement pv))
            {
                string? requested = pv.GetString();
                if (requested == null)
                {
                    throw new JsonException("The initialize protocolVersion is null.");
                }

                protocolVersion = requested;
            }

            Assembly assembly = Assembly.GetExecutingAssembly();
            Version? assemblyVersion = assembly.GetName().Version;
            if (assemblyVersion == null)
            {
                throw new InvalidOperationException("The conscience assembly has no version.");
            }

            string version = assemblyVersion.ToString();

            var response = new
            {
                jsonrpc = "2.0",
                id,
                result = new
                {
                    protocolVersion,
                    capabilities = new { tools = new { } },
                    serverInfo = new { name = "conscience", version }
                }
            };

            WriteResponse(stdout, response);
        }

        private static async Task HandleToolsCall(
            TextWriter stdout,
            JsonElement? id,
            JsonElement? @params,
            ConscienceEngine conscience)
        {
            if (!@params.HasValue)
            {
                WriteErrorResponse(stdout, id, -32602, "Invalid params: missing");
                return;
            }

            JsonElement paramsValue = @params.Value;
            if (!paramsValue.TryGetProperty("name", out JsonElement nameElement))
            {
                WriteErrorResponse(stdout, id, -32602, "Invalid params: missing name");
                return;
            }

            string? toolNameValue = nameElement.GetString();
            if (toolNameValue == null)
            {
                WriteErrorResponse(stdout, id, -32602, "Invalid params: name is null");
                return;
            }

            string toolName = toolNameValue;
            if (!string.Equals(toolName, ToolName, StringComparison.Ordinal))
            {
                WriteErrorResponse(stdout, id, -32602, "Unknown tool: " + toolName);
                return;
            }

            if (!paramsValue.TryGetProperty("arguments", out JsonElement argumentsElement))
            {
                WriteErrorResponse(stdout, id, -32602, "Invalid params: missing arguments");
                return;
            }

            string argumentsJson = argumentsElement.GetRawText();
            try
            {
                ConscienceAction action = ConscienceJson.ReadAction(argumentsJson);
                ConscienceResult result = await conscience.Check(action, CancellationToken.None).ConfigureAwait(false);
                string resultJson = ConscienceJson.WriteResult(result);

                var response = new
                {
                    jsonrpc = "2.0",
                    id,
                    result = new
                    {
                        content = new[]
                        {
                            new { type = "text", text = resultJson }
                        },
                        isError = false
                    }
                };

                WriteResponse(stdout, response);
            }
            catch (ArgumentException ex)
            {
                LogMessage.Warning("McpServer.tools/call: the action arguments are invalid.", ex, ("tool", ToolName), (RequestIdField, id.HasValue ? id.Value.GetRawText() : null));
                WriteErrorResponse(stdout, id, -32602, "Invalid action arguments.");
            }
            catch (JsonException ex)
            {
                LogMessage.Warning("McpServer.tools/call: the action JSON is invalid.", ex, ("tool", ToolName), (RequestIdField, id.HasValue ? id.Value.GetRawText() : null));
                WriteErrorResponse(stdout, id, -32602, "Invalid action JSON.");
            }
            catch (Exception ex) when (IsToolFailure(ex) || IsProcessFailure(ex))
            {
                LogMessage.Error("McpServer: a JSON-RPC request failed.", ex, ("tool", ToolName), (RequestIdField, id.HasValue ? id.Value.GetRawText() : null));
                SendErrorReply(stdout, id);
            }
        }

        private static void HandleToolsList(TextWriter stdout, JsonElement? id)
        {
            var response = new
            {
                jsonrpc = "2.0",
                id,
                result = new
                {
                    tools = new[]
                    {
                        new
                        {
                            name = ToolName,
                            description = "Check a proposed agent action against the conscience (love God, love neighbor). Returns Allow, Block or Escalate.",
                            inputSchema = ConscienceJson.ActionSchema
                        }
                    }
                }
            };

            WriteResponse(stdout, response);
        }

        private static bool IsProcessFailure(Exception ex)
        {
            return Array.Exists(ProcessFailures, type => type.IsInstanceOfType(ex));
        }

        private static bool IsToolFailure(Exception ex)
        {
            return Array.Exists(ToolFailures, type => type.IsInstanceOfType(ex));
        }

        private static async Task ProcessLineAsync(string line, TextWriter stdout, ConscienceEngine conscience)
        {
            // Null until the request is parsed far enough to read them; the catches log what is known.
            string? method = null;
            string? requestId = null;
            JsonElement? id = null;
            try
            {
                JsonElement request = JsonDocument.Parse(line).RootElement;
                if (!request.TryGetProperty("method", out JsonElement methodElement))
                {
                    WriteErrorResponse(stdout, null, -32600, "Invalid Request: missing method");
                    return;
                }

                string? methodName = methodElement.GetString();
                if (methodName == null)
                {
                    WriteErrorResponse(stdout, null, -32600, "Invalid Request: method is null");
                    return;
                }

                method = methodName;
                id = request.TryGetProperty("id", out JsonElement idElement) ? idElement : (JsonElement?)null;
                requestId = id.HasValue ? id.Value.GetRawText() : null;
                JsonElement? @params = request.TryGetProperty("params", out JsonElement paramsElement) ? paramsElement : (JsonElement?)null;

                await DispatchAsync(method, id, @params, stdout, conscience).ConfigureAwait(false);
            }
            catch (JsonException ex)
            {
                LogMessage.Warning("McpServer: a stdin line is not valid JSON-RPC JSON.", ex, (MethodField, "mcp"));
                WriteErrorResponse(stdout, null, -32700, "Parse error.");
            }
            catch (Exception ex) when (IsProcessFailure(ex))
            {
                LogMessage.Error("McpServer: a JSON-RPC request failed.", ex, (MethodField, method), (RequestIdField, requestId));
                SendErrorReply(stdout, id);
            }
        }

        /// <summary>Writes the JSON-RPC internal error answer. The caller logs the failure.</summary>
        private static void SendErrorReply(TextWriter stdout, JsonElement? id)
        {
            WriteErrorResponse(stdout, id, -32603, "Internal error.");
        }

        private static void WriteErrorResponse(TextWriter stdout, JsonElement? id, int code, string message)
        {
            var response = new
            {
                jsonrpc = "2.0",
                id,
                error = new { code, message }
            };
            WriteResponse(stdout, response);
        }

        private static void WriteResponse(TextWriter stdout, object response)
        {
            string json = JsonSerializer.Serialize(response, JsonOptions);
            stdout.WriteLine(json);
            stdout.Flush();
        }
    }
}
