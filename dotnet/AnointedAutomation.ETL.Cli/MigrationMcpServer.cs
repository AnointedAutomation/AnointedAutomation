// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.ETL.Cli
{
    /// <summary>Local stdio MCP host for the shared data migration contract.</summary>
    public static class MigrationMcpServer
    {
        /// <summary>Runs the MCP server.</summary>
        public static System.Threading.Tasks.Task<int> RunAsync(System.IO.TextReader stdin, System.IO.TextWriter stdout, System.IO.TextWriter stderr, System.Threading.CancellationToken ct)
        {
            return System.Threading.Tasks.Task.FromResult(0);
        }
    }
}
