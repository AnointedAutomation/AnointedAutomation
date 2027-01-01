// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading.Tasks;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Compliance.Mcp
{
    /// <summary>Process entry point for the local compliance MCP adapter.</summary>
    public static class Program
    {
        /// <summary>Runs the MCP server over stdio.</summary>
        /// <param name="args">Command-line arguments.</param>
        /// <returns>Exit code.</returns>
        public static async Task<int> Main(string[] args)
        {
            if (!McpServerOptions.TryParse(args, out McpServerOptions? options, out string? error) || options == null)
            {
                await Console.Error.WriteLineAsync(error).ConfigureAwait(false);
                await Console.Error.WriteLineAsync(McpServerOptions.Usage()).ConfigureAwait(false);
                return 2;
            }

            try
            {
                McpServer server = new McpServer(options);
                return await server.RunAsync(Console.In, Console.Out, Console.Error).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is System.IO.IOException || ex is UnauthorizedAccessException)
            {
                LogMessage.Error("ComplianceMcp: fatal startup/runtime error.", ex);
                await Console.Error.WriteLineAsync("The compliance MCP server did not complete.").ConfigureAwait(false);
                return 1;
            }
        }
    }
}
