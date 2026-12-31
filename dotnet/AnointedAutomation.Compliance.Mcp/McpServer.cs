// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Compliance.Mcp
{
    /// <summary>
    /// Local MCP stdio adapter over the shared compliance audit runner. Supports modern 2026-07-28 and legacy 2025-11-25.
    /// </summary>
    internal sealed class McpServer
    {
        private const string JsonAdditionalProperties = "additionalProperties";
        private const string JsonObjectType = "object";
        private const string JsonProperties = "properties";
        private const string JsonStringType = "string";
        private const string KeyArtifact = "artifact";
        private const string KeyOutputPath = "outputPath";
        private const string KeyProfile = "profile";
        private const string KeyProtocolVersion = "protocolVersion";
        private const string KeyRunRef = "runRef";
        private const string LegacyVersion = "2025-11-25";
        private const string ModernVersion = "2026-07-28";
        private const string ServerName = "anointed-compliance-mcp";
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions { WriteIndented = false };

        private readonly Func<DateTimeOffset> now;
        private readonly McpServerOptions options;
        private readonly Func<AuditRequest, CancellationToken, AuditResult> runAudit;
        private readonly AuditRunStore store;

        /// <summary>Creates the server.</summary>
        internal McpServer(McpServerOptions options)
            : this(options, new AuditRunStore(options.MaxStoredRuns, options.RunTtl), () => DateTimeOffset.UtcNow, AuditRunner.Run)
        {
        }

        /// <summary>Creates the server with explicit dependencies.</summary>
        internal McpServer(McpServerOptions options, AuditRunStore store, Func<DateTimeOffset> now, Func<AuditRequest, CancellationToken, AuditResult> runAudit)
        {
            this.options = options ?? throw new ArgumentNullException(nameof(options));
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            this.now = now ?? throw new ArgumentNullException(nameof(now));
            this.runAudit = runAudit ?? throw new ArgumentNullException(nameof(runAudit));
        }

        /// <summary>Handles one JSON-RPC line and returns a response line, or null for notifications.</summary>
        internal async Task<string?> HandleLineAsync(string line)
        {
            JsonObject? request;
            JsonNode? idNode;
            string? method;
            string? parseError = TryParseRequest(line, out request, out idNode, out method);
            if (parseError != null)
            {
                return parseError;
            }

            JsonObject parameters = GetParameters(request!);
            try
            {
                return await DispatchAsync(method!, idNode, parameters).ConfigureAwait(false);
            }
            catch (McpProtocolException ex)
            {
                LogMessage.Warning("ComplianceMcp.HandleLineAsync: protocol error.", ex, ("method", method), ("code", ex.Code));
                return SerializeError(idNode, ex.Code, ex.Message);
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is IOException || ex is UnauthorizedAccessException || ex is JsonException || ex is FormatException)
            {
                LogMessage.Error("ComplianceMcp: request failed.", ex, ("method", method));
                return SerializeError(idNode, -32603, "Internal error.");
            }
        }

        /// <summary>Runs the stdio loop.</summary>
        internal async Task<int> RunAsync(TextReader stdin, TextWriter stdout, TextWriter stderr)
        {
            if (stdin == null) { throw new ArgumentNullException(nameof(stdin)); }
            if (stdout == null) { throw new ArgumentNullException(nameof(stdout)); }
            if (stderr == null) { throw new ArgumentNullException(nameof(stderr)); }

            string? line;
            while ((line = await stdin.ReadLineAsync().ConfigureAwait(false)) != null)
            {
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }
                string? response = await HandleLineAsync(line).ConfigureAwait(false);
                if (response != null)
                {
                    await stdout.WriteLineAsync(response).ConfigureAwait(false);
                    await stdout.FlushAsync().ConfigureAwait(false);
                }
            }

            return 0;
        }

        private static JsonObject BuildTool(string name, string description, JsonObject schema)
        {
            return new JsonObject { ["name"] = name, ["description"] = description, ["inputSchema"] = schema };
        }

        private async Task<string?> DispatchAsync(string method, JsonNode? idNode, JsonObject parameters)
        {
            switch (method)
            {
                case "server/discover":
                    return HandleDiscover(idNode);
                case "initialize":
                    return HandleInitialize(idNode, parameters);
                case "notifications/initialized":
                    return null;
                case "tools/list":
                    return HandleToolsList(idNode, parameters);
                case "tools/call":
                    return await HandleToolsCallAsync(idNode, parameters).ConfigureAwait(false);
                default:
                    if (idNode == null)
                    {
                        return null;
                    }
                    return SerializeError(idNode, -32601, "Method not found.");
            }
        }

        private static JsonObject EmptySchema()
        {
            JsonObject schema = new JsonObject();
            schema["type"] = JsonObjectType;
            schema[JsonProperties] = new JsonObject();
            schema[JsonAdditionalProperties] = false;
            return schema;
        }

        private Task<JsonObject> ExecuteToolAsync(string toolName, JsonObject arguments)
        {
            switch (toolName)
            {
                case "compliance_export":
                    return Task.FromResult(Export(arguments));
                case "compliance_findings":
                    return Task.FromResult(GetFindings(arguments));
                case "compliance_list_frameworks":
                    return Task.FromResult(ListFrameworks());
                case "compliance_run":
                    return Task.FromResult(RunAudit(arguments));
                default:
                    throw new McpProtocolException(-32602, "Unknown tool.");
            }
        }

        private JsonObject Export(JsonObject arguments)
        {
            string runRef = ReadRequiredString(arguments, KeyRunRef);
            string artifact = ReadRequiredString(arguments, KeyArtifact);
            string outputPath = ReadRequiredString(arguments, KeyOutputPath);

            if (!store.TryGet(runRef, now(), out AuditRunStore.StoredRun? run, out string error) || run == null || run.Result == null)
            {
                throw new McpProtocolException(-32000, error);
            }
            if (!run.Result.Artifacts.TryGetValue(artifact, out string? content))
            {
                throw new McpProtocolException(-32602, "The artifact is not available for this run. Request includeArtifacts when running the audit.");
            }
            if (!PathSecurity.TryResolveOutputFile(outputPath, options.AllowedRoots, out string resolvedOutput, out string outputError))
            {
                throw new McpProtocolException(-32602, outputError);
            }
            if (!IsUnderRoot(run.Root, resolvedOutput))
            {
                throw new McpProtocolException(-32602, "The output path is outside the run's approved root.");
            }

            string? parent = Path.GetDirectoryName(resolvedOutput);
            if (string.IsNullOrWhiteSpace(parent))
            {
                throw new McpProtocolException(-32602, "The output path has no parent directory.");
            }
            Directory.CreateDirectory(parent);
            File.WriteAllText(resolvedOutput, content, new UTF8Encoding(false));

            return new JsonObject
            {
                [KeyArtifact] = artifact,
                ["bytes"] = Encoding.UTF8.GetByteCount(content),
                [KeyOutputPath] = resolvedOutput,
                ["runId"] = run.Result.RunId,
                [KeyRunRef] = run.RunRef
            };
        }

        private static JsonObject ExportSchema()
        {
            JsonObject properties = new JsonObject();
            properties[KeyArtifact] = new JsonObject { ["type"] = JsonStringType };
            properties[KeyOutputPath] = new JsonObject { ["type"] = JsonStringType };
            properties[KeyRunRef] = new JsonObject { ["type"] = JsonStringType };
            JsonObject schema = new JsonObject();
            schema["type"] = JsonObjectType;
            schema[JsonProperties] = properties;
            schema["required"] = new JsonArray(KeyRunRef, KeyArtifact, KeyOutputPath);
            schema[JsonAdditionalProperties] = false;
            return schema;
        }

        private static JsonObject FindingsSchema()
        {
            JsonObject properties = new JsonObject();
            properties["cursor"] = new JsonObject { ["type"] = JsonStringType };
            properties["pageSize"] = new JsonObject { ["type"] = "integer", ["minimum"] = 1, ["maximum"] = AuditContract.MaxPageSize };
            properties[KeyRunRef] = new JsonObject { ["type"] = JsonStringType };
            JsonObject schema = new JsonObject();
            schema["type"] = JsonObjectType;
            schema[JsonProperties] = properties;
            schema["required"] = new JsonArray(KeyRunRef);
            schema[JsonAdditionalProperties] = false;
            return schema;
        }

        private JsonObject GetFindings(JsonObject arguments)
        {
            string runRef = ReadRequiredString(arguments, KeyRunRef);
            string? cursor = ReadOptionalString(arguments, "cursor");
            int maxPage = Math.Min(options.MaxFindingsPage, AuditContract.MaxPageSize);
            int pageSize = arguments.TryGetPropertyValue("pageSize", out JsonNode? pageNode) && pageNode != null
                ? ReadOptionalInt(arguments, "pageSize", 1, maxPage)
                : maxPage;

            if (!store.TryGet(runRef, now(), out AuditRunStore.StoredRun? run, out string error) || run == null || run.Result == null)
            {
                throw new McpProtocolException(-32000, error);
            }
            if (cursor != null && !cursor.StartsWith(run.Result.RunId + ":", StringComparison.Ordinal))
            {
                throw new McpProtocolException(-32602, "The cursor does not belong to the requested run.");
            }

            AuditFindingPage page;
            try
            {
                page = run.Result.Page(cursor, pageSize);
            }
            catch (ArgumentException ex)
            {
                LogMessage.Warning("ComplianceMcp: invalid findings cursor.", ex);
                throw new McpProtocolException(-32602, "The cursor is invalid for the requested run.");
            }

            JsonArray items = new JsonArray();
            foreach (AuditFinding finding in page.Items)
            {
                items.Add(new JsonObject
                {
                    ["controlId"] = finding.ControlId,
                    ["filePath"] = finding.FilePath,
                    ["line"] = finding.line,
                    ["message"] = finding.Message,
                    ["remediation"] = finding.Remediation,
                    ["ruleId"] = finding.RuleId,
                    ["severity"] = finding.severity.ToString()
                });
            }

            return new JsonObject
            {
                ["items"] = items,
                ["nextCursor"] = page.NextCursor == null ? null : JsonValue.Create(page.NextCursor),
                ["offset"] = page.offset,
                ["runId"] = page.RunId,
                [KeyRunRef] = run.RunRef,
                ["total"] = page.total
            };
        }

        private static JsonObject GetParameters(JsonObject request)
        {
            if (!request.TryGetPropertyValue("params", out JsonNode? paramsNode) || paramsNode == null)
            {
                return new JsonObject();
            }
            JsonObject? obj = paramsNode as JsonObject;
            if (obj == null)
            {
                throw new McpProtocolException(-32602, "Invalid Request: params must be an object.");
            }
            return obj;
        }

        private static JsonNode GetRequiredNode(JsonObject obj, string name)
        {
            if (!obj.TryGetPropertyValue(name, out JsonNode? node) || node == null)
            {
                throw new McpProtocolException(-32602, "The " + name + " value is required.");
            }
            return node;
        }

        private static string HandleDiscover(JsonNode? idNode)
        {
            JsonObject result = new JsonObject
            {
                ["capabilities"] = new JsonObject { ["tools"] = new JsonObject { ["listChanged"] = false } },
                ["instructions"] = "Use compliance_list_frameworks, compliance_run, compliance_findings, and compliance_export. Supply explicit runRef values from compliance_run; no connection state is used.",
                [KeyProtocolVersion] = ModernVersion,
                ["serverInfo"] = new JsonObject { ["name"] = ServerName, ["version"] = AuditRunner.ToolVersion },
                ["supportedVersions"] = new JsonArray(ModernVersion, LegacyVersion)
            };
            return SerializeResult(idNode, result);
        }

        private static string HandleInitialize(JsonNode? idNode, JsonObject parameters)
        {
            string version = LegacyVersion;
            if (parameters.TryGetPropertyValue(KeyProtocolVersion, out JsonNode? versionNode) && versionNode is JsonValue versionValue && versionValue.TryGetValue<string>(out string? requested) && !string.IsNullOrWhiteSpace(requested))
            {
                version = requested;
            }
            if (!string.Equals(version, LegacyVersion, StringComparison.Ordinal) && !string.Equals(version, ModernVersion, StringComparison.Ordinal))
            {
                throw new McpProtocolException(-32602, "Unsupported protocol version.");
            }

            JsonObject result = new JsonObject
            {
                ["capabilities"] = new JsonObject { ["tools"] = new JsonObject() },
                [KeyProtocolVersion] = version,
                ["serverInfo"] = new JsonObject { ["name"] = ServerName, ["version"] = AuditRunner.ToolVersion }
            };
            return SerializeResult(idNode, result);
        }

        private async Task<string> HandleToolsCallAsync(JsonNode? idNode, JsonObject parameters)
        {
            ProtocolContext context = ReadProtocolContext(parameters, true);
            if (!parameters.TryGetPropertyValue("name", out JsonNode? nameNode) || nameNode is not JsonValue nameValue || !nameValue.TryGetValue<string>(out string? toolName) || string.IsNullOrWhiteSpace(toolName))
            {
                throw new McpProtocolException(-32602, "Invalid params: missing tool name.");
            }

            if (!parameters.TryGetPropertyValue("arguments", out JsonNode? argumentsNode) || argumentsNode is not JsonObject arguments)
            {
                throw new McpProtocolException(-32602, "Invalid params: arguments must be an object.");
            }

            JsonObject structured = await ExecuteToolAsync(toolName, arguments).ConfigureAwait(false);
            JsonObject result = new JsonObject
            {
                ["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = structured.ToJsonString(JsonOptions) }),
                ["isError"] = false,
                ["structuredContent"] = structured
            };
            if (context.IsModern)
            {
                result["resultType"] = "tool/result";
            }
            return SerializeResult(idNode, result);
        }

        private static string HandleToolsList(JsonNode? idNode, JsonObject parameters)
        {
            ProtocolContext context = ReadProtocolContext(parameters, true);
            JsonArray tools = new JsonArray(BuildTool("compliance_list_frameworks", "List supported compliance audit frameworks/profiles.", EmptySchema()),
                BuildTool("compliance_run", "Run a local compliance audit under an approved root and return a bounded summary with a server-minted run reference.", RunSchema()),
                BuildTool("compliance_findings", "Page findings for a previously minted run reference.", FindingsSchema()),
                BuildTool("compliance_export", "Write an existing report artifact for a previously minted run reference to an approved output path.", ExportSchema()));

            JsonObject result = new JsonObject { ["tools"] = tools };
            if (context.IsModern)
            {
                result["resultType"] = "tools/list";
            }
            return SerializeResult(idNode, result);
        }

        private static bool IsUnderRoot(string root, string candidate)
        {
            string normalizedRoot = PathSecurity.NormalizeDirectory(root);
            string normalizedCandidate = Path.GetFullPath(candidate);
            if (string.Equals(normalizedRoot, normalizedCandidate, StringComparison.Ordinal))
            {
                return true;
            }
            string prefix = normalizedRoot + Path.DirectorySeparatorChar;
            return normalizedCandidate.StartsWith(prefix, StringComparison.Ordinal);
        }

        private static JsonObject ListFrameworks()
        {
            JsonArray frameworks = new JsonArray();
            foreach (AuditProfileInfo profile in AuditProfiles.List())
            {
                frameworks.Add(new JsonObject
                {
                    ["artifacts"] = new JsonArray(profile.Artifacts.Select(item => JsonValue.Create(item)).ToArray()),
                    ["framework"] = profile.framework.ToString(),
                    ["id"] = profile.Id,
                    ["title"] = profile.Title
                });
            }
            return new JsonObject { ["contractVersion"] = AuditContract.Version, ["profiles"] = frameworks };
        }

        private static bool ReadIncludeArtifacts(JsonObject arguments)
        {
            if (!arguments.TryGetPropertyValue("includeArtifacts", out JsonNode? includeNode) || includeNode == null)
            {
                return false;
            }
            return ReadOptionalBool(arguments, "includeArtifacts");
        }

        private static int ReadMaxFiles(JsonObject arguments)
        {
            if (!arguments.TryGetPropertyValue("maxFiles", out JsonNode? maxFilesNode) || maxFilesNode == null)
            {
                return ScanOptions.DefaultMaxScannedFiles;
            }
            return ReadOptionalInt(arguments, "maxFiles", 1, ScanOptions.DefaultMaxScannedFiles);
        }

        private static bool ReadOptionalBool(JsonObject obj, string name)
        {
            JsonNode node = GetRequiredNode(obj, name);
            if (node is JsonValue value && value.TryGetValue<bool>(out bool parsed))
            {
                return parsed;
            }
            throw new McpProtocolException(-32602, "The " + name + " value is invalid.");
        }

        private static int ReadOptionalInt(JsonObject obj, string name, int min, int max)
        {
            JsonNode node = GetRequiredNode(obj, name);
            if (node is not JsonValue value || !value.TryGetValue<int>(out int parsed))
            {
                throw new McpProtocolException(-32602, "The " + name + " value is invalid.");
            }
            if (parsed < min || parsed > max)
            {
                throw new McpProtocolException(-32602, "The " + name + " value is out of range.");
            }
            return parsed;
        }

        private static string? ReadOptionalString(JsonObject obj, string name)
        {
            if (!obj.TryGetPropertyValue(name, out JsonNode? node) || node == null)
            {
                return null;
            }
            if (node is JsonValue value && value.TryGetValue<string>(out string? parsed))
            {
                return parsed;
            }
            throw new McpProtocolException(-32602, "The " + name + " value is invalid.");
        }

        private static ProtocolContext ReadProtocolContext(JsonObject parameters, bool requireModernMetaForModern)
        {
            if (!parameters.TryGetPropertyValue("_meta", out JsonNode? metaNode) || metaNode is not JsonObject meta)
            {
                return ProtocolContext.Legacy();
            }

            string? version = ReadOptionalString(meta, KeyProtocolVersion);
            if (string.IsNullOrWhiteSpace(version))
            {
                return ProtocolContext.Legacy();
            }
            if (!string.Equals(version, ModernVersion, StringComparison.Ordinal))
            {
                throw new McpProtocolException(-32602, "Unsupported protocol version.");
            }
            if (requireModernMetaForModern && meta["clientCapabilities"] == null)
            {
                throw new McpProtocolException(-32602, "Modern requests must include clientCapabilities in params._meta.");
            }
            return ProtocolContext.Modern(version);
        }

        private static string ReadRequiredString(JsonObject obj, string name)
        {
            string? value = ReadOptionalString(obj, name);
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new McpProtocolException(-32602, "The " + name + " value is required.");
            }
            return value;
        }

        private string RootFor(string resolvedPath)
        {
            string? match = options.AllowedRoots.OrderByDescending(item => item.Length).FirstOrDefault(root => IsUnderRoot(root, resolvedPath));
            if (match == null)
            {
                throw new McpProtocolException(-32602, "The path is outside the approved workspace roots.");
            }
            return match;
        }

        private JsonObject RunAudit(JsonObject arguments)
        {
            string profile = ReadRequiredString(arguments, KeyProfile);
            string path = ReadRequiredString(arguments, "path");
            bool includeArtifacts = ReadIncludeArtifacts(arguments);
            int maxFiles = ReadMaxFiles(arguments);

            if (!PathSecurity.TryResolveDirectory(path, options.AllowedRoots, true, out string resolvedPath, out string pathError))
            {
                throw new McpProtocolException(-32602, pathError);
            }

            DateTimeOffset started = now();
            if (!store.TryBegin(options.MaxConcurrentRuns, RootFor(resolvedPath), resolvedPath, started, out string runRef, out string beginError))
            {
                throw new McpProtocolException(-32000, beginError);
            }

            try
            {
                using CancellationTokenSource cts = new CancellationTokenSource(options.MaxRunDuration);
                AuditRequest request = new AuditRequest
                {
                    ExcludePatterns = new List<string>(),
                    includeArtifacts = includeArtifacts,
                    maxFiles = maxFiles,
                    Profile = profile,
                    RootPath = resolvedPath
                };

                AuditResult result = runAudit(request, cts.Token);
                if (!store.TryComplete(runRef, result, now(), out string completeError))
                {
                    throw new McpProtocolException(-32000, completeError);
                }

                JsonObject response = new JsonObject
                {
                    ["artifacts"] = new JsonArray(result.Artifacts.Keys.Select(item => JsonValue.Create(item)).ToArray()),
                    ["contractVersion"] = result.ContractVersion,
                    ["controlCount"] = result.Controls.Count,
                    ["counts"] = ToJsonObject(result.Counts),
                    ["disclaimer"] = result.Disclaimer,
                    ["error"] = result.Error == null ? null : JsonValue.Create(result.Error),
                    ["findingCount"] = result.Findings.Count,
                    ["framework"] = result.framework.ToString(),
                    ["outcome"] = result.outcome.ToString(),
                    [KeyProfile] = result.Profile,
                    ["ruleSetVersion"] = result.RuleSetVersion,
                    ["runId"] = result.RunId,
                    [KeyRunRef] = runRef,
                    ["toolVersion"] = result.ToolVersion
                };
                return response;
            }
            catch (OperationCanceledException ex)
            {
                store.Abandon(runRef);
                LogMessage.Warning("ComplianceMcp: audit run canceled or timed out.", ex, (KeyRunRef, runRef));
                throw new McpProtocolException(-32000, "The audit exceeded the configured time limit.");
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is IOException || ex is UnauthorizedAccessException)
            {
                store.Abandon(runRef);
                LogMessage.Error("ComplianceMcp: audit run failed.", ex, (KeyRunRef, runRef));
                throw;
            }
        }

        private static JsonObject RunSchema()
        {
            JsonObject properties = new JsonObject();
            properties["includeArtifacts"] = new JsonObject { ["type"] = "boolean" };
            properties["maxFiles"] = new JsonObject { ["type"] = "integer", ["minimum"] = 1 };
            properties["path"] = new JsonObject { ["type"] = JsonStringType };
            properties[KeyProfile] = new JsonObject { ["type"] = JsonStringType };
            JsonObject schema = new JsonObject();
            schema["type"] = JsonObjectType;
            schema[JsonProperties] = properties;
            schema["required"] = new JsonArray(KeyProfile, "path");
            schema[JsonAdditionalProperties] = false;
            return schema;
        }

        private static string SerializeError(JsonNode? idNode, int code, string message)
        {
            JsonObject response = new JsonObject();
            response["jsonrpc"] = "2.0";
            response["id"] = idNode == null ? null : idNode.DeepClone();
            response["error"] = new JsonObject { ["code"] = code, ["message"] = message };
            return response.ToJsonString(JsonOptions);
        }

        private static string SerializeResult(JsonNode? idNode, JsonObject result)
        {
            JsonObject response = new JsonObject();
            response["jsonrpc"] = "2.0";
            response["id"] = idNode == null ? null : idNode.DeepClone();
            response["result"] = result;
            return response.ToJsonString(JsonOptions);
        }

        private static JsonObject ToJsonObject(SortedDictionary<string, int> counts)
        {
            JsonObject obj = new JsonObject();
            foreach (KeyValuePair<string, int> pair in counts)
            {
                obj[pair.Key] = pair.Value;
            }
            return obj;
        }

        private static string? TryParseRequest(string line, out JsonObject? request, out JsonNode? idNode, out string? method)
        {
            request = null;
            idNode = null;
            method = null;
            JsonNode? node;
            try
            {
                node = JsonNode.Parse(line);
            }
            catch (JsonException ex)
            {
                LogMessage.Warning("ComplianceMcp: invalid JSON.", ex);
                return SerializeError(null, -32700, "Parse error.");
            }

            request = node as JsonObject;
            if (request == null)
            {
                return SerializeError(null, -32600, "Invalid Request.");
            }

            idNode = request["id"];
            if (!request.TryGetPropertyValue("method", out JsonNode? methodNode) || methodNode is not JsonValue methodValue || !methodValue.TryGetValue<string>(out string? parsed) || string.IsNullOrWhiteSpace(parsed))
            {
                return SerializeError(idNode, -32600, "Invalid Request: missing method.");
            }

            method = parsed;
            return null;
        }

        private sealed class ProtocolContext
        {
            private ProtocolContext(bool isModern, string version)
            {
                IsModern = isModern;
                Version = version;
            }

            public bool IsModern { get; }

            public string Version { get; }

            public static ProtocolContext Legacy() { return new ProtocolContext(false, LegacyVersion); }

            public static ProtocolContext Modern(string version) { return new ProtocolContext(true, version); }
        }
    }
}
