// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace AnointedAutomation.Grounding.Cli
{
    /// <summary>
    /// One parsed christian-grounding invocation.
    /// </summary>
    internal sealed class GroundingCommand
    {
        /// <summary>
        /// The command name.
        /// </summary>
        public string Command { get; private set; } = string.Empty;

        /// <summary>
        /// The claim context items.
        /// </summary>
        public IReadOnlyList<string> Context { get; private set; } = Array.Empty<string>();

        /// <summary>
        /// The local corpus folder, when provided.
        /// </summary>
        public string? CorpusPath { get; private set; }

        /// <summary>
        /// The requested edition for lookup.
        /// </summary>
        public string? Edition { get; private set; }

        /// <summary>
        /// The claim object for the claim command.
        /// </summary>
        public string? Object { get; private set; }

        /// <summary>
        /// The requested reference for lookup.
        /// </summary>
        public string? Reference { get; private set; }

        /// <summary>
        /// The claim relation for the claim command.
        /// </summary>
        public string? Relation { get; private set; }

        /// <summary>
        /// The claim subject for the claim command.
        /// </summary>
        public string? Subject { get; private set; }

        /// <summary>
        /// Parses arguments.
        /// </summary>
        public static bool TryParse(string[] args, out GroundingCommand? command, out string? error)
        {
            command = null;
            error = null;
            if (args == null || args.Length == 0)
            {
                error = "No command was given.";
                return false;
            }

            GroundingCommand parsed = new GroundingCommand { Command = args[0] };
            if (IsHelp(parsed.Command))
            {
                command = parsed;
                return true;
            }

            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            List<string> context = new List<string>();
            if (!ParseOptions(parsed, args, seen, context, out error))
            {
                return false;
            }

            parsed.Context = context.AsReadOnly();
            if (!Validate(parsed, out error))
            {
                return false;
            }

            command = parsed;
            return true;
        }

        internal static bool IsHelp(string value)
        {
            return string.Equals(value, "--help", StringComparison.Ordinal)
                || string.Equals(value, "-h", StringComparison.Ordinal)
                || string.Equals(value, "help", StringComparison.Ordinal);
        }

        private static bool ApplyOption(GroundingCommand command, string argument, string value, out string? error)
        {
            error = null;
            switch (argument)
            {
                case "--corpus":
                    command.CorpusPath = value;
                    return true;
                case "--reference":
                    command.Reference = value;
                    return true;
                case "--edition":
                    command.Edition = value;
                    return true;
                case "--subject":
                    command.Subject = value;
                    return true;
                case "--relation":
                    command.Relation = value;
                    return true;
                case "--object":
                    command.Object = value;
                    return true;
                default:
                    error = "Unknown option '" + argument + "'.";
                    return false;
            }
        }

        private static bool ParseOptions(GroundingCommand parsed, string[] args, HashSet<string> seen, List<string> context, out string? error)
        {
            error = null;
            int index = 1;
            while (index < args.Length)
            {
                string argument = args[index];
                index++;
                if (string.Equals(argument, "--context", StringComparison.Ordinal))
                {
                    if (index >= args.Length)
                    {
                        error = "The option '--context' needs a value.";
                        return false;
                    }
                    context.Add(args[index]);
                    index++;
                    continue;
                }

                if (!argument.StartsWith("--", StringComparison.Ordinal))
                {
                    error = "Unexpected argument '" + argument + "'.";
                    return false;
                }

                if (index >= args.Length)
                {
                    error = "The option '" + argument + "' needs a value.";
                    return false;
                }

                string value = args[index];
                index++;
                if (!seen.Add(argument))
                {
                    error = "The option '" + argument + "' was given twice.";
                    return false;
                }

                if (!ApplyOption(parsed, argument, value, out error))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool Validate(GroundingCommand command, out string? error)
        {
            error = null;
            switch (command.Command)
            {
                case "mcp":
                case "grounding":
                    return true;
                case "lookup":
                    return ValidateLookup(command, out error);
                case "claim":
                    return ValidateClaim(command, out error);
                default:
                    error = "Unknown command '" + command.Command + "'.";
                    return false;
            }
        }

        private static bool ValidateClaim(GroundingCommand command, out string? error)
        {
            error = null;
            if (string.IsNullOrWhiteSpace(command.Subject) || string.IsNullOrWhiteSpace(command.Relation) || string.IsNullOrWhiteSpace(command.Object))
            {
                error = "The claim command needs --subject, --relation and --object.";
                return false;
            }

            return true;
        }

        private static bool ValidateLookup(GroundingCommand command, out string? error)
        {
            error = null;
            if (string.IsNullOrWhiteSpace(command.Reference) || string.IsNullOrWhiteSpace(command.Edition))
            {
                error = "The lookup command needs --reference and --edition.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(command.CorpusPath))
            {
                error = "The lookup command needs --corpus <folder>.";
                return false;
            }

            return true;
        }
    }
}
