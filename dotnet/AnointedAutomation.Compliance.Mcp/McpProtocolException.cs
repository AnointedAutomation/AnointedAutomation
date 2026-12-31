// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Compliance.Mcp
{
    /// <summary>Represents a JSON-RPC/MCP protocol error with a stable error code.</summary>
    internal sealed class McpProtocolException : Exception
    {
        /// <summary>Creates the exception.</summary>
        /// <param name="code">JSON-RPC error code.</param>
        /// <param name="message">Error message.</param>
        internal McpProtocolException(int code, string message) : base(message)
        {
            Code = code;
        }

        /// <summary>Gets the JSON-RPC error code.</summary>
        internal int Code { get; }
    }
}
