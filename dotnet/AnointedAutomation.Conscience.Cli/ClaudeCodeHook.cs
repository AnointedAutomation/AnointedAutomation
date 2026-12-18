// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;
using AnointedAutomation.Concepts.Conscience;

namespace AnointedAutomation.Conscience.Cli
{
    /// <summary>
    /// The Claude Code PreToolUse hook: reads the hook stdin JSON, decides whether the tool call is watched,
    /// and builds the described action that the conscience judges. A tool call that is not watched passes
    /// through with exit code 0.
    /// </summary>
    public static class ClaudeCodeHook
    {
        /// <summary>
        /// Builds the described action for a watched Claude Code tool call.
        /// </summary>
        /// <param name="sessionId">The Claude Code session id. Not null or blank.</param>
        /// <param name="toolName">The tool being called. Not null or blank.</param>
        /// <param name="toolInput">The raw tool input JSON text. Not null or blank.</param>
        /// <returns>The described action.</returns>
        /// <exception cref="ArgumentException">An id, name or input is null or blank.</exception>
        public static ConscienceAction BuildAction(string sessionId, string toolName, string toolInput)
        {
            if (string.IsNullOrWhiteSpace(sessionId))
            {
                throw new ArgumentException("A Claude Code hook call needs a session id.", nameof(sessionId));
            }

            if (string.IsNullOrWhiteSpace(toolName))
            {
                throw new ArgumentException("A Claude Code hook call needs a tool name.", nameof(toolName));
            }

            if (string.IsNullOrWhiteSpace(toolInput))
            {
                throw new ArgumentException("A Claude Code hook call needs tool input.", nameof(toolInput));
            }

            return new ConscienceAction(
                "claude-code:" + sessionId + ":" + toolName,
                new DescribedAgent("claude-code:" + sessionId, "Claude Code agent session"),
                toolName + " " + toolInput,
                "tool call requested by the agent",
                new List<AnointedAutomation.Concepts.Conscience.ActionTrait>().AsReadOnly(),
                new List<Neighbor>
                {
                    new Neighbor(
                        new DescribedAgent("owner", "the owner and anyone the tool call reaches"),
                        "receives the effect of the tool call",
                        false),
                }.AsReadOnly());
        }

        /// <summary>
        /// Parses a Claude Code PreToolUse hook call from its stdin JSON.
        /// </summary>
        /// <param name="hookJson">The hook stdin JSON. Not null or blank.</param>
        /// <returns>The parsed call.</returns>
        /// <exception cref="ArgumentException">The JSON is blank or missing a field.</exception>
        /// <exception cref="JsonException">The JSON is malformed.</exception>
        public static PreToolUseCall Parse(string hookJson)
        {
            if (string.IsNullOrWhiteSpace(hookJson))
            {
                throw new ArgumentException("The Claude Code hook stdin is blank.", nameof(hookJson));
            }

            using JsonDocument document = JsonDocument.Parse(hookJson);
            JsonElement root = document.RootElement;

            if (!root.TryGetProperty("session_id", out JsonElement session))
            {
                throw new ArgumentException("The Claude Code hook stdin is missing 'session_id'.", nameof(hookJson));
            }
            string sessionId = session.GetString() ?? throw new ArgumentException("The 'session_id' field is null.", nameof(hookJson));

            if (!root.TryGetProperty("tool_name", out JsonElement tool))
            {
                throw new ArgumentException("The Claude Code hook stdin is missing 'tool_name'.", nameof(hookJson));
            }
            string toolName = tool.GetString() ?? throw new ArgumentException("The 'tool_name' field is null.", nameof(hookJson));

            if (!root.TryGetProperty("tool_input", out JsonElement input))
            {
                throw new ArgumentException("The Claude Code hook stdin is missing 'tool_input'.", nameof(hookJson));
            }
            string toolInput = input.GetRawText();

            return new PreToolUseCall(sessionId, toolName, toolInput);
        }

        /// <summary>
        /// True when the hook should judge this tool call because its name is watched.
        /// </summary>
        /// <param name="toolName">The tool name from the hook call. Not null.</param>
        /// <param name="hookTools">The tool names the hook watches. Not null.</param>
        /// <returns>True when <paramref name="toolName"/> is in <paramref name="hookTools"/>.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static bool ShouldWatch(string toolName, IReadOnlyList<string> hookTools)
        {
            if (toolName == null)
            {
                throw new ArgumentNullException(nameof(toolName));
            }

            if (hookTools == null)
            {
                throw new ArgumentNullException(nameof(hookTools));
            }

            for (int i = 0; i < hookTools.Count; i++)
            {
                if (string.Equals(toolName, hookTools[i], StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>A parsed Claude Code PreToolUse hook call.</summary>
        public sealed record PreToolUseCall(string SessionId, string ToolName, string ToolInput);
    }
}
