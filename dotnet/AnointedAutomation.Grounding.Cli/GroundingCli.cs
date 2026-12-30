// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

#pragma warning disable AA0011, AA0012, AA0014

using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using AnointedAutomation.Concepts.Reasoning;
using AnointedAutomation.Concepts.ScriptureGrounding;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Grounding.Cli
{
    /// <summary>
    /// Runs the local Christian grounding CLI.
    /// </summary>
    internal static class GroundingCli
    {
        private static IScriptureCorpus? LoadCorpus(string? corpusPath)
        {
            if (string.IsNullOrWhiteSpace(corpusPath))
            {
                return null;
            }

            string full = Path.GetFullPath(corpusPath);
            return EbibleCorpus.Load(full);
        }

        private static JsonElement LookupArguments(GroundingCommand command)
        {
            JsonObject obj = new JsonObject
            {
                ["reference"] = command.Reference,
                ["edition"] = command.Edition,
            };
            return JsonSerializer.Deserialize<JsonElement>(obj.ToJsonString());
        }

        private static JsonElement ClaimArguments(GroundingCommand command)
        {
            JsonArray context = new JsonArray();
            foreach (string item in command.Context)
            {
                context.Add(item);
            }

            JsonObject obj = new JsonObject
            {
                ["subject"] = command.Subject,
                ["relation"] = command.Relation,
                ["object"] = command.Object,
                ["context"] = context,
            };
            return JsonSerializer.Deserialize<JsonElement>(obj.ToJsonString());
        }

        /// <summary>
        /// Runs the command.
        /// </summary>
#pragma warning disable S3776, CA1502
        public static int Run(string[] args, TextReader input, TextWriter output, TextWriter error)
        {
            ArgumentNullException.ThrowIfNull(args);
            ArgumentNullException.ThrowIfNull(input);
            ArgumentNullException.ThrowIfNull(output);
            ArgumentNullException.ThrowIfNull(error);

            if (args.Length == 1 && (string.Equals(args[0], "--help", StringComparison.Ordinal) || string.Equals(args[0], "-h", StringComparison.Ordinal) || string.Equals(args[0], "help", StringComparison.Ordinal)))
            {
                output.WriteLine(Usage());
                return 0;
            }

            if (!GroundingCommand.TryParse(args, out GroundingCommand? command, out string? usageError) || command == null)
            {
                error.WriteLine(usageError);
                error.WriteLine(Usage());
                return 2;
            }

            if (string.Equals(command.Command, "--help", StringComparison.Ordinal) || string.Equals(command.Command, "-h", StringComparison.Ordinal) || string.Equals(command.Command, "help", StringComparison.Ordinal))
            {
                output.WriteLine(Usage());
                return 0;
            }

            try
            {
                return RunCore(command, input, output);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException || ex is ArgumentException || ex is FormatException || ex is JsonException || ex is NotSupportedException)
            {
                LogMessage.Error("GroundingCli.Run: command failed.", ("command", command.Command), ("outcome", "error"));
                error.WriteLine(ex.Message);
                return 2;
            }
        }



        private static int RunCore(GroundingCommand command, TextReader input, TextWriter output)
        {
            IScriptureCorpus? corpus = LoadCorpus(command.CorpusPath);
            GroundingTools tools = new GroundingTools(corpus);

            switch (command.Command)
            {
                case "mcp":
                    return McpServer.RunAsync(input, output, TextWriter.Null, tools).GetAwaiter().GetResult();
                case "grounding":
                    output.WriteLine(GroundingTools.GroundingResult().ToJsonString(new JsonSerializerOptions(JsonSerializerDefaults.Web)));
                    return 0;
                case "lookup":
                    return WriteOutcome(output, tools.Call(GroundingTools.LookupToolName, LookupArguments(command)));
                case "claim":
                    return WriteOutcome(output, tools.Call(GroundingTools.ClaimToolName, ClaimArguments(command)));
                default:
                    throw new InvalidOperationException("Unknown command '" + command.Command + "'.");
            }
        }

        private static int WriteOutcome(TextWriter output, ToolOutcome outcome)
        {
            output.WriteLine(outcome.Payload.ToJsonString(new JsonSerializerOptions(JsonSerializerDefaults.Web)));
            return outcome.IsError ? 2 : 0;
        }

        private static string Usage()
        {
            return "christian-grounding <command> [options]"
                + Environment.NewLine
                + "Commands:"
                + Environment.NewLine
                + "  mcp [--corpus <folder>]                       Run MCP JSON-RPC over stdio."
                + Environment.NewLine
                + "  grounding                                     Print the grounding profile JSON."
                + Environment.NewLine
                + "  lookup --corpus <folder> --reference <ref> --edition <code>  Look up verse text."
                + Environment.NewLine
                + "  claim --subject <kind:id> --relation <name> --object <kind:id> [--context <text>]..."
                + Environment.NewLine
                + "No model calls. No network. No keys. Lookup reads only files inside --corpus.";
        }
    }
#pragma warning restore AA0011, AA0012, AA0014
}
