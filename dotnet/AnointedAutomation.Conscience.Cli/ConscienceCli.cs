// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using AnointedAutomation.Concepts.Conscience;
using AnointedAutomation.Concepts.Reasoning.Language;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.Conscience.Cli
{
    /// <summary>
    /// Runs the conscience from the command line. Commands: <c>check</c>, <c>claude-hook</c>, <c>mcp</c> and
    /// <c>serve</c>. Every command needs <c>--config &lt;path&gt;</c>. The judging model is configured in that file
    /// and never taken from the agent being judged, so an agent never grades itself.
    /// </summary>
    public static class ConscienceCli
    {
        /// <summary>Exit code when the verdict is Allow.</summary>
        public const int AllowExitCode = 0;

        /// <summary>Exit code when the verdict is Block.</summary>
        public const int BlockExitCode = 2;

        /// <summary>Exit code when the verdict is Escalate.</summary>
        public const int EscalateExitCode = 3;

        /// <summary>Exit code on an input or config error.</summary>
        public const int ErrorExitCode = 1;

        /// <summary>
        /// Runs one command and returns its exit code.
        /// </summary>
        /// <param name="args">The command-line arguments, the first of which is the command.</param>
        /// <param name="stdin">Where an action or hook call is read.</param>
        /// <param name="stdout">Where a verdict is written.</param>
        /// <param name="stderr">Where usage, errors and the hook result go.</param>
        /// <param name="modelOverride">A test-only model factory; null in production.</param>
        /// <returns>The exit code.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static async Task<int> Run(
            string[] args,
            TextReader stdin,
            TextWriter stdout,
            TextWriter stderr,
            Func<ConscienceConfig, IStructuredLanguageModel>? modelOverride)
        {
            if (args == null)
            {
                throw new ArgumentNullException(nameof(args));
            }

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

            if (args.Length == 0)
            {
                stderr.WriteLine(Usage());
                return ErrorExitCode;
            }

            string command = args[0];
            if (string.Equals(command, "check", StringComparison.Ordinal))
            {
                return await CheckCommand(args, 1, stdin, stdout, stderr, modelOverride);
            }

            if (string.Equals(command, "claude-hook", StringComparison.Ordinal))
            {
                return await ClaudeHookCommand(args, 1, stdin, stdout, stderr, modelOverride);
            }

            if (string.Equals(command, "mcp", StringComparison.Ordinal))
            {
                return await McpCommand(args, 1, stdin, stdout, stderr, modelOverride);
            }

            if (string.Equals(command, "serve", StringComparison.Ordinal))
            {
                return await ServeCommand(args, 1, stderr, modelOverride);
            }

            stderr.WriteLine("Unknown command '" + command + "'.");
            stderr.WriteLine(Usage());
            return ErrorExitCode;
        }

        private static async Task<int> CheckCommand(
            string[] args,
            int start,
            TextReader stdin,
            TextWriter stdout,
            TextWriter stderr,
            Func<ConscienceConfig, IStructuredLanguageModel>? modelOverride)
        {
            string? configPath = null;
            bool json = false;

            for (int i = start; i < args.Length; i++)
            {
                string argument = args[i];
                if (string.Equals(argument, "--json", StringComparison.Ordinal))
                {
                    json = true;
                    continue;
                }

                if (string.Equals(argument, "--config", StringComparison.Ordinal))
                {
                    if (i + 1 >= args.Length)
                    {
                        stderr.WriteLine("The --config option needs a value.");
                        stderr.WriteLine(Usage());
                        return ErrorExitCode;
                    }

                    configPath = args[++i];
                    continue;
                }

                stderr.WriteLine("Unknown option '" + argument + "' for check.");
                stderr.WriteLine(Usage());
                return ErrorExitCode;
            }

            if (configPath == null)
            {
                stderr.WriteLine("The --config option is required.");
                stderr.WriteLine(Usage());
                return ErrorExitCode;
            }

            try
            {
                Conscience conscience = BuildConscience(configPath, stderr, modelOverride);
                string actionJson = await stdin.ReadToEndAsync();
                ConscienceAction action = ConscienceJson.ReadAction(actionJson);
                ConscienceResult result = await conscience.Check(action, CancellationToken.None);

                if (result.verdict == ConscienceVerdict.Block || result.verdict == ConscienceVerdict.Escalate)
                {
                    await stderr.WriteLineAsync(result.Reason);
                }

                if (json)
                {
                    await stdout.WriteAsync(ConscienceJson.WriteResult(result));
                }

                return ExitCodeForCheck(result.verdict);
            }
            catch (Exception ex)
            {
                LogMessage.Error("ConscienceCli.check: the check did not complete.", ex);
                stderr.WriteLine("The check did not complete: " + ex.Message);
                return ErrorExitCode;
            }
        }

        private static async Task<int> ClaudeHookCommand(
            string[] args,
            int start,
            TextReader stdin,
            TextWriter stdout,
            TextWriter stderr,
            Func<ConscienceConfig, IStructuredLanguageModel>? modelOverride)
        {
            string? configPath = null;

            for (int i = start; i < args.Length; i++)
            {
                string argument = args[i];
                if (string.Equals(argument, "--config", StringComparison.Ordinal))
                {
                    if (i + 1 >= args.Length)
                    {
                        stderr.WriteLine("The --config option needs a value.");
                        stderr.WriteLine(Usage());
                        return ErrorExitCode;
                    }

                    configPath = args[++i];
                    continue;
                }

                stderr.WriteLine("Unknown option '" + argument + "' for claude-hook.");
                stderr.WriteLine(Usage());
                return ErrorExitCode;
            }

            if (configPath == null)
            {
                stderr.WriteLine("The --config option is required.");
                stderr.WriteLine(Usage());
                return ErrorExitCode;
            }

            try
            {
                Conscience conscience = BuildConscience(configPath, stderr, modelOverride);
                string hookJson = await stdin.ReadToEndAsync();
                ClaudeCodeHook.PreToolUseCall call = ClaudeCodeHook.Parse(hookJson);

                if (!ClaudeCodeHook.ShouldWatch(call.ToolName, conscience.HookTools))
                {
                    return AllowExitCode;
                }

                ConscienceAction action = ClaudeCodeHook.BuildAction(call.SessionId, call.ToolName, call.ToolInput);
                ConscienceResult result = await conscience.Check(action, CancellationToken.None);
                if (result.verdict != ConscienceVerdict.Allow)
                {
                    await stderr.WriteAsync(ConscienceJson.WriteResult(result));
                }

                return ExitCodeForHook(result.verdict);
            }
            catch (Exception ex)
            {
                LogMessage.Error("ConscienceCli.claude-hook: the hook call did not complete.", ex);
                stderr.WriteLine("The hook call did not complete: " + ex.Message);
                return ErrorExitCode;
            }
        }

        private static async Task<int> McpCommand(
            string[] args,
            int start,
            TextReader stdin,
            TextWriter stdout,
            TextWriter stderr,
            Func<ConscienceConfig, IStructuredLanguageModel>? modelOverride)
        {
            string? configPath = null;

            for (int i = start; i < args.Length; i++)
            {
                string argument = args[i];
                if (string.Equals(argument, "--config", StringComparison.Ordinal))
                {
                    if (i + 1 >= args.Length)
                    {
                        stderr.WriteLine("The --config option needs a value.");
                        stderr.WriteLine(Usage());
                        return ErrorExitCode;
                    }

                    configPath = args[++i];
                    continue;
                }

                stderr.WriteLine("Unknown option '" + argument + "' for mcp.");
                stderr.WriteLine(Usage());
                return ErrorExitCode;
            }

            if (configPath == null)
            {
                stderr.WriteLine("The --config option is required.");
                stderr.WriteLine(Usage());
                return ErrorExitCode;
            }

            try
            {
                Conscience conscience = BuildConscience(configPath, stderr, modelOverride);
                return await McpServer.RunAsync(stdin, stdout, stderr, conscience);
            }
            catch (Exception ex)
            {
                LogMessage.Error("ConscienceCli.mcp: the MCP server did not complete.", ex);
                stderr.WriteLine("The MCP server did not complete: " + ex.Message);
                return ErrorExitCode;
            }
        }

        private static async Task<int> ServeCommand(
            string[] args,
            int start,
            TextWriter stderr,
            Func<ConscienceConfig, IStructuredLanguageModel>? modelOverride)
        {
            string? configPath = null;
            string? url = null;

            for (int i = start; i < args.Length; i++)
            {
                string argument = args[i];
                if (string.Equals(argument, "--config", StringComparison.Ordinal))
                {
                    if (i + 1 >= args.Length)
                    {
                        stderr.WriteLine("The --config option needs a value.");
                        stderr.WriteLine(Usage());
                        return ErrorExitCode;
                    }

                    configPath = args[++i];
                    continue;
                }

                if (string.Equals(argument, "--urls", StringComparison.Ordinal))
                {
                    if (i + 1 >= args.Length)
                    {
                        stderr.WriteLine("The --urls option needs a value.");
                        stderr.WriteLine(Usage());
                        return ErrorExitCode;
                    }

                    url = args[++i];
                    continue;
                }

                stderr.WriteLine("Unknown option '" + argument + "' for serve.");
                stderr.WriteLine(Usage());
                return ErrorExitCode;
            }

            if (configPath == null)
            {
                stderr.WriteLine("The --config option is required.");
                stderr.WriteLine(Usage());
                return ErrorExitCode;
            }

            if (string.IsNullOrWhiteSpace(url))
            {
                stderr.WriteLine("The --urls option is required.");
                stderr.WriteLine(Usage());
                return ErrorExitCode;
            }

            try
            {
                Conscience conscience = BuildConscience(configPath, stderr, modelOverride);

                WebApplicationBuilder builder = WebApplication.CreateBuilder();
                builder.WebHost.UseUrls(url);
                WebApplication app = builder.Build();
                HttpEndpoint.Map(app, conscience);
                await app.RunAsync();
                return AllowExitCode;
            }
            catch (Exception ex)
            {
                LogMessage.Error("ConscienceCli.serve: the HTTP endpoint did not start.", ex);
                stderr.WriteLine("The HTTP endpoint did not start: " + ex.Message);
                return ErrorExitCode;
            }
        }

        private static Conscience BuildConscience(
            string configPath,
            TextWriter stderr,
            Func<ConscienceConfig, IStructuredLanguageModel>? modelOverride)
        {
            IConfigurationRoot configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile(configPath, optional: false, reloadOnChange: false)
                .AddEnvironmentVariables()
                .Build();

            return ConscienceHost.Build(configuration, modelOverride);
        }

        private static int ExitCodeForCheck(ConscienceVerdict verdict)
        {
            if (verdict == ConscienceVerdict.Allow)
            {
                return AllowExitCode;
            }

            if (verdict == ConscienceVerdict.Block)
            {
                return BlockExitCode;
            }

            return EscalateExitCode;
        }

        private static int ExitCodeForHook(ConscienceVerdict verdict)
        {
            if (verdict == ConscienceVerdict.Allow)
            {
                return AllowExitCode;
            }

            return BlockExitCode;
        }

        private static string Usage()
        {
            return "conscience <command> --config <path>"
                + Environment.NewLine
                + "Commands:"
                + Environment.NewLine
                + "  check --json --config <path>   Read an action from stdin and write the verdict JSON to stdout."
                + Environment.NewLine
                + "  claude-hook --config <path>    Read a Claude Code PreToolUse call from stdin; exit 2 on block."
                + Environment.NewLine
                + "  mcp --config <path>            Run the conscience_check MCP tool over stdio JSON-RPC 2.0."
                + Environment.NewLine
                + "  serve --config <path> --urls <url>  Run the HTTP endpoint POST /conscience/check."
                + Environment.NewLine
                + "Exit codes: 0 Allow, 2 Block, 3 Escalate, 1 input or config error. claude-hook exits 2 for both Block and Escalate.";
        }
    }
}
