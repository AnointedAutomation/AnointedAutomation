// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using AnointedAutomation.Foundations;

namespace AnointedAutomation.Foundations.Cli
{
    /// <summary>
    /// The command-line entry point: read an assumption, ground it against the theory catalog, and print JSON.
    /// </summary>
    public static class GroundingCli
    {
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions { WriteIndented = true };

        /// <summary>
        /// Runs the tool with the given arguments and writers.
        /// </summary>
        /// <param name="args">The command-line arguments.</param>
        /// <param name="output">The writer for the JSON result.</param>
        /// <param name="error">The writer for errors and help.</param>
        /// <returns>0 on a successful query (any verdict), 2 on usage or input error.</returns>
        public static int Run(string[] args, TextWriter output, TextWriter error)
        {
            if (args == null)
            {
                throw new ArgumentNullException(nameof(args));
            }

            try
            {
                if (args.Length == 0)
                {
                    error.WriteLine(HelpText);
                    return 2;
                }

                if (args[0] == "--help" || args[0] == "-h")
                {
                    output.WriteLine(HelpText);
                    return 0;
                }

                if (args[0] != "ground")
                {
                    error.WriteLine("Unknown command '" + args[0] + "'. Run with --help.");
                    return 2;
                }

                Assumption assumption = ParseAssumption(args.Skip(1).ToArray());
                Grounding grounding = new GroundingLedger().Ground(assumption);
                output.WriteLine(JsonSerializer.Serialize(new
                {
                    assumption = new
                    {
                        id = assumption.Id,
                        statement = assumption.Statement,
                        theoryIds = assumption.TheoryIds,
                        domain = assumption.Domain
                    },
                    verdict = grounding.Verdict.ToString(),
                    derivation = grounding.Derivation
                }, JsonOptions));
                return 0;
            }
            catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or JsonException or IOException or UnauthorizedAccessException)
            {
                error.WriteLine(exception.Message);
                return 2;
            }
        }

        private static Assumption ParseAssumption(string[] args)
        {
            string? id = null;
            string? statement = null;
            string? domain = null;
            var theoryIds = new List<string>();
            string? inputPath = null;

            for (int i = 0; i < args.Length; i++)
            {
                string argument = args[i];
                switch (argument)
                {
                    case "--id" or "-i":
                        id = NextValue(args, ref i);
                        break;
                    case "--statement" or "-s":
                        statement = NextValue(args, ref i);
                        break;
                    case "--theory" or "-t":
                        foreach (string theoryId in NextValue(args, ref i).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                        {
                            theoryIds.Add(theoryId);
                        }

                        break;
                    case "--domain" or "-d":
                        domain = NextValue(args, ref i);
                        break;
                    case "--assumption" or "--file" or "--input":
                        inputPath = NextValue(args, ref i);
                        break;
                    default:
                        if (argument.StartsWith("-", StringComparison.Ordinal))
                        {
                            throw new ArgumentException("Unknown option '" + argument + "'.", nameof(args));
                        }

                        if (inputPath != null)
                        {
                            throw new ArgumentException("Only one input file is allowed.", nameof(args));
                        }

                        inputPath = argument;
                        break;
                }
            }

            string text;
            if (inputPath != null)
            {
                text = inputPath == "-" ? Console.In.ReadToEnd() : File.ReadAllText(inputPath);
            }
            else
            {
                if (id == null || statement == null)
                {
                    throw new ArgumentException("An assumption needs --id and --statement, or a JSON input file.", nameof(args));
                }

                text = JsonSerializer.Serialize(new
                {
                    id,
                    statement,
                    theoryIds,
                    domain
                });
            }

            InputAssumption? input;
            try
            {
                input = JsonSerializer.Deserialize<InputAssumption>(text);
            }
            catch (JsonException exception)
            {
                throw new ArgumentException("The assumption is not valid JSON: " + exception.Message, nameof(args));
            }

            if (input == null || string.IsNullOrWhiteSpace(input.Id) || string.IsNullOrWhiteSpace(input.Statement))
            {
                throw new ArgumentException("The assumption needs a non-empty id and statement.", nameof(args));
            }

            var theoryIds = input.TheoryIds ?? new List<string>();
            return new Assumption(input.Id, input.Statement, theoryIds, input.Domain);
        }

        private static string NextValue(string[] args, ref int index)
        {
            if (index + 1 >= args.Length)
            {
                throw new ArgumentException("Option '" + args[index] + "' needs a value.", nameof(args));
            }

            return args[++index];
        }

        private sealed class InputAssumption
        {
            public string? Id { get; set; }

            public string? Statement { get; set; }

            public List<string>? TheoryIds { get; set; }

            public string? Domain { get; set; }
        }

        private const string HelpText =
            "Usage: anointed-ground ground <assumption.json>\n" +
            "       anointed-ground ground --id <id> --statement <text> --theory <id> [--theory <id> ...] [--domain <domain>]\n" +
            "       anointed-ground ground --assumption - < assumption.json\n\n" +
            "Grounds one assumption against the theory catalog and prints JSON with the verdict and derivation.\n" +
            "Exit codes: 0 for a successful query (any verdict), 2 for usage or input error.";
    }
}
