// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using AnointedAutomation.Concepts.Anthropic;
using ConscienceEngine = AnointedAutomation.Concepts.Conscience.Conscience;
using ConscienceAction = AnointedAutomation.Concepts.Conscience.ConscienceAction;
using ConscienceConfig = AnointedAutomation.Conscience.Cli.ConscienceConfig;
using ConscienceResult = AnointedAutomation.Concepts.Conscience.ConscienceResult;
using ConscienceVerdict = AnointedAutomation.Concepts.Conscience.ConscienceVerdict;
using ConscienceJson = AnointedAutomation.Concepts.Conscience.ConscienceJson;
using AnointedAutomation.Concepts.Gemini;
using AnointedAutomation.Concepts.OpenAI;
using AnointedAutomation.Concepts.Reasoning.Language;
using AnointedAutomation.Logging;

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

        private const string ConfigNeedsValue = "The --config option needs a value.";

        private const string ConfigOption = "--config";

        private const string ConfigRequired = "The --config option is required.";

        /// <summary>Exit code on an input or config error.</summary>
        public const int ErrorExitCode = 1;

        /// <summary>Exit code when the verdict is Escalate.</summary>
        public const int EscalateExitCode = 3;

        private const string UnknownOptionPrefix = "Unknown option '";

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
                await stderr.WriteLineAsync(Usage()).ConfigureAwait(false);
                return ErrorExitCode;
            }

            string command = args[0];
            if (string.Equals(command, "check", StringComparison.Ordinal))
            {
                return await CheckCommand(args, 1, stdin, stdout, stderr, modelOverride).ConfigureAwait(false);
            }

            if (string.Equals(command, "claude-hook", StringComparison.Ordinal))
            {
                return await ClaudeHookCommand(args, 1, stdin, stderr, modelOverride).ConfigureAwait(false);
            }

            if (string.Equals(command, "mcp", StringComparison.Ordinal))
            {
                return await McpCommand(args, 1, stdin, stdout, stderr, modelOverride).ConfigureAwait(false);
            }

            if (string.Equals(command, "serve", StringComparison.Ordinal))
            {
                return await ServeCommand(args, 1, stderr, modelOverride).ConfigureAwait(false);
            }

            await stderr.WriteLineAsync("Unknown command '" + command + "'.").ConfigureAwait(false);
            await stderr.WriteLineAsync(Usage()).ConfigureAwait(false);
            return ErrorExitCode;
        }

        private static (ConscienceEngine Conscience, ConscienceConfig Config) BuildConscience(
            string configPath,
            Func<ConscienceConfig, IStructuredLanguageModel>? modelOverride)
        {
            IConfigurationRoot configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile(configPath, optional: false, reloadOnChange: false)
                .AddEnvironmentVariables()
                .Build();

            return ConscienceHost.Build(configuration, modelOverride);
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

            int i = start;
            while (i < args.Length)
            {
                string argument = args[i];
                if (string.Equals(argument, "--json", StringComparison.Ordinal))
                {
                    json = true;
                    i++;
                    continue;
                }

                if (string.Equals(argument, ConfigOption, StringComparison.Ordinal))
                {
                    if (i + 1 >= args.Length)
                    {
                        await stderr.WriteLineAsync(ConfigNeedsValue).ConfigureAwait(false);
                        await stderr.WriteLineAsync(Usage()).ConfigureAwait(false);
                        return ErrorExitCode;
                    }

                    configPath = args[i + 1];
                    i += 2;
                    continue;
                }

                await stderr.WriteLineAsync(UnknownOptionPrefix + argument + "' for check.").ConfigureAwait(false);
                await stderr.WriteLineAsync(Usage()).ConfigureAwait(false);
                return ErrorExitCode;
            }

            if (configPath == null)
            {
                await stderr.WriteLineAsync(ConfigRequired).ConfigureAwait(false);
                await stderr.WriteLineAsync(Usage()).ConfigureAwait(false);
                return ErrorExitCode;
            }

            return await ExecuteGuarded(
                async () =>
                {
                    (ConscienceEngine conscience, _) = BuildConscience(configPath, modelOverride);
                    string actionJson = await stdin.ReadToEndAsync().ConfigureAwait(false);
                    ConscienceAction action = ConscienceJson.ReadAction(actionJson);
                    ConscienceResult result = await conscience.Check(action, CancellationToken.None).ConfigureAwait(false);

                    if (result.verdict == ConscienceVerdict.Block || result.verdict == ConscienceVerdict.Escalate)
                    {
                        await stderr.WriteLineAsync(result.Reason).ConfigureAwait(false);
                    }

                    if (json)
                    {
                        await stdout.WriteAsync(ConscienceJson.WriteResult(result)).ConfigureAwait(false);
                    }

                    return ExitCodeForCheck(result.verdict);
                },
                "ConscienceCli.check",
                "The check did not complete: ",
                stderr).ConfigureAwait(false);
        }

        private static async Task<int> ClaudeHookCommand(
            string[] args,
            int start,
            TextReader stdin,
            TextWriter stderr,
            Func<ConscienceConfig, IStructuredLanguageModel>? modelOverride)
        {
            string? configPath = null;

            int i = start;
            while (i < args.Length)
            {
                string argument = args[i];
                if (string.Equals(argument, ConfigOption, StringComparison.Ordinal))
                {
                    if (i + 1 >= args.Length)
                    {
                        await stderr.WriteLineAsync(ConfigNeedsValue).ConfigureAwait(false);
                        await stderr.WriteLineAsync(Usage()).ConfigureAwait(false);
                        return ErrorExitCode;
                    }

                    configPath = args[i + 1];
                    i += 2;
                    continue;
                }

                await stderr.WriteLineAsync(UnknownOptionPrefix + argument + "' for claude-hook.").ConfigureAwait(false);
                await stderr.WriteLineAsync(Usage()).ConfigureAwait(false);
                return ErrorExitCode;
            }

            if (configPath == null)
            {
                await stderr.WriteLineAsync(ConfigRequired).ConfigureAwait(false);
                await stderr.WriteLineAsync(Usage()).ConfigureAwait(false);
                return ErrorExitCode;
            }

            return await ExecuteGuarded(
                async () =>
                {
                    (ConscienceEngine conscience, ConscienceConfig config) = BuildConscience(configPath, modelOverride);
                    string hookJson = await stdin.ReadToEndAsync().ConfigureAwait(false);
                    ClaudeCodeHook.PreToolUseCall call = ClaudeCodeHook.Parse(hookJson);

                    if (!ClaudeCodeHook.ShouldWatch(call.ToolName, config.HookTools))
                    {
                        return AllowExitCode;
                    }

                    ConscienceAction action = ClaudeCodeHook.BuildAction(call.SessionId, call.ToolName, call.ToolInput);
                    ConscienceResult result = await conscience.Check(action, CancellationToken.None).ConfigureAwait(false);
                    if (result.verdict != ConscienceVerdict.Allow)
                    {
                        await stderr.WriteAsync(ConscienceJson.WriteResult(result)).ConfigureAwait(false);
                    }

                    return ExitCodeForHook(result.verdict);
                },
                "ConscienceCli.claude-hook",
                "The hook call did not complete: ",
                stderr).ConfigureAwait(false);
        }

        private static async Task<int> ExecuteGuarded(
            Func<Task<int>> action,
            string logContext,
            string userMessage,
            TextWriter stderr)
        {
            try
            {
                return await action().ConfigureAwait(false);
            }
            catch (InvalidOperationException ex)
            {
                return await Fail(ex, logContext, userMessage, stderr).ConfigureAwait(false);
            }
            catch (ArgumentException ex)
            {
                return await Fail(ex, logContext, userMessage, stderr).ConfigureAwait(false);
            }
            catch (JsonException ex)
            {
                return await Fail(ex, logContext, userMessage, stderr).ConfigureAwait(false);
            }
            catch (IOException ex)
            {
                return await Fail(ex, logContext, userMessage, stderr).ConfigureAwait(false);
            }
            catch (TimeoutException ex)
            {
                return await Fail(ex, logContext, userMessage, stderr).ConfigureAwait(false);
            }
            catch (HttpRequestException ex)
            {
                return await Fail(ex, logContext, userMessage, stderr).ConfigureAwait(false);
            }
            catch (TaskCanceledException ex)
            {
                return await Fail(ex, logContext, userMessage, stderr).ConfigureAwait(false);
            }
            catch (InterpretationRejectedException ex)
            {
                return await Fail(ex, logContext, userMessage, stderr).ConfigureAwait(false);
            }
            catch (AnthropicTransientException ex)
            {
                return await Fail(ex, logContext, userMessage, stderr).ConfigureAwait(false);
            }
            catch (AnthropicConfigurationException ex)
            {
                return await Fail(ex, logContext, userMessage, stderr).ConfigureAwait(false);
            }
            catch (OpenAITransientException ex)
            {
                return await Fail(ex, logContext, userMessage, stderr).ConfigureAwait(false);
            }
            catch (OpenAIConfigurationException ex)
            {
                return await Fail(ex, logContext, userMessage, stderr).ConfigureAwait(false);
            }
            catch (GeminiTransientException ex)
            {
                return await Fail(ex, logContext, userMessage, stderr).ConfigureAwait(false);
            }
            catch (GeminiConfigurationException ex)
            {
                return await Fail(ex, logContext, userMessage, stderr).ConfigureAwait(false);
            }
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

        private static async Task<int> Fail(Exception ex, string logContext, string userMessage, TextWriter stderr)
        {
            LogMessage.Error(logContext + ": " + userMessage, ex);
            await stderr.WriteLineAsync(userMessage + ex.Message).ConfigureAwait(false);
            return ErrorExitCode;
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

            int i = start;
            while (i < args.Length)
            {
                string argument = args[i];
                if (string.Equals(argument, ConfigOption, StringComparison.Ordinal))
                {
                    if (i + 1 >= args.Length)
                    {
                        await stderr.WriteLineAsync(ConfigNeedsValue).ConfigureAwait(false);
                        await stderr.WriteLineAsync(Usage()).ConfigureAwait(false);
                        return ErrorExitCode;
                    }

                    configPath = args[i + 1];
                    i += 2;
                    continue;
                }

                await stderr.WriteLineAsync(UnknownOptionPrefix + argument + "' for mcp.").ConfigureAwait(false);
                await stderr.WriteLineAsync(Usage()).ConfigureAwait(false);
                return ErrorExitCode;
            }

            if (configPath == null)
            {
                await stderr.WriteLineAsync(ConfigRequired).ConfigureAwait(false);
                await stderr.WriteLineAsync(Usage()).ConfigureAwait(false);
                return ErrorExitCode;
            }

            return await ExecuteGuarded(
                async () =>
                {
                    (ConscienceEngine conscience, _) = BuildConscience(configPath, modelOverride);
                    return await McpServer.RunAsync(stdin, stdout, stderr, conscience).ConfigureAwait(false);
                },
                "ConscienceCli.mcp",
                "The MCP server did not complete: ",
                stderr).ConfigureAwait(false);
        }

        private static async Task<int> ServeCommand(
            string[] args,
            int start,
            TextWriter stderr,
            Func<ConscienceConfig, IStructuredLanguageModel>? modelOverride)
        {
            string? configPath = null;
            string? url = null;

            int i = start;
            while (i < args.Length)
            {
                string argument = args[i];
                if (string.Equals(argument, ConfigOption, StringComparison.Ordinal))
                {
                    if (i + 1 >= args.Length)
                    {
                        await stderr.WriteLineAsync(ConfigNeedsValue).ConfigureAwait(false);
                        await stderr.WriteLineAsync(Usage()).ConfigureAwait(false);
                        return ErrorExitCode;
                    }

                    configPath = args[i + 1];
                    i += 2;
                    continue;
                }

                if (string.Equals(argument, "--urls", StringComparison.Ordinal))
                {
                    if (i + 1 >= args.Length)
                    {
                        await stderr.WriteLineAsync("The --urls option needs a value.").ConfigureAwait(false);
                        await stderr.WriteLineAsync(Usage()).ConfigureAwait(false);
                        return ErrorExitCode;
                    }

                    url = args[i + 1];
                    i += 2;
                    continue;
                }

                await stderr.WriteLineAsync(UnknownOptionPrefix + argument + "' for serve.").ConfigureAwait(false);
                await stderr.WriteLineAsync(Usage()).ConfigureAwait(false);
                return ErrorExitCode;
            }

            if (configPath == null)
            {
                await stderr.WriteLineAsync(ConfigRequired).ConfigureAwait(false);
                await stderr.WriteLineAsync(Usage()).ConfigureAwait(false);
                return ErrorExitCode;
            }

            if (string.IsNullOrWhiteSpace(url))
            {
                await stderr.WriteLineAsync("The --urls option is required.").ConfigureAwait(false);
                await stderr.WriteLineAsync(Usage()).ConfigureAwait(false);
                return ErrorExitCode;
            }

            return await ExecuteGuarded(
                async () =>
                {
                    (ConscienceEngine conscience, _) = BuildConscience(configPath, modelOverride);

                    WebApplicationBuilder builder = WebApplication.CreateBuilder();
                    builder.WebHost.UseUrls(url);
                    WebApplication app = builder.Build();
                    HttpEndpoint.Map(app, conscience);
                    await app.RunAsync().ConfigureAwait(false);
                    return AllowExitCode;
                },
                "ConscienceCli.serve",
                "The HTTP endpoint did not start: ",
                stderr).ConfigureAwait(false);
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
