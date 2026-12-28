// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using AnointedAutomation.Algorithms;

namespace AnointedAutomation.Algorithms.Cli
{
    /// <summary>
    /// The command line itself: list the algorithms, describe one, or run one and print its result as JSON. Every
    /// method writes to the writers it is given, so the tests capture the output.
    /// </summary>
    internal static class CliApp
    {

        private const string AlgorithmPrefix = "The algorithm '";

        /// <summary>The exit code of a command whose algorithm threw.</summary>
        internal const int ExitAlgorithmFailed = 1;
        /// <summary>The exit code of a command that did its work.</summary>
        internal const int ExitSuccess = 0;

        /// <summary>The exit code of a bad command, an unknown algorithm or an argument that does not fit its type.</summary>
        internal const int ExitUsage = 2;

        /// <summary>
        /// The JSON settings: characters such as the greater-than sign stay as they are, so the card reads like the text the
        /// algorithm carries, while the writing stays valid JSON for any parser.
        /// </summary>
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };

        /// <summary>The three forms the tool accepts, the examples and the exit codes.</summary>
        private static readonly string[] UsageLines = new string[]
        {
            "Usage: anointed-algo list",
            "       anointed-algo describe <name>",
            "       anointed-algo <name> <args...>",
            string.Empty,
            "Runs any AnointedAutomation.Algorithms algorithm and prints an exact, machine-readable result.",
            string.Empty,
            "  list              List every algorithm: name, a tab, then the pattern it solves.",
            "  describe <name>   Describe one algorithm as JSON: its pattern, inputs, output, example and parameters.",
            "  <name> <args...>  Run one algorithm and print {\"algorithm\",\"inputs\",\"result\"} as one line of JSON.",
            "  help, --help, -h  Show this help.",
            string.Empty,
            "Examples:",
            "  anointed-algo list",
            "  anointed-algo describe wrap-add",
            "  anointed-algo wrap-add 11 3 12",
            string.Empty,
            "Exit codes:",
            "  0  the command did its work, or asked for help",
            "  1  the algorithm threw an error",
            "  2  a usage error, an unknown algorithm, or an argument that does not fit its type",
        };

        /// <summary>
        /// Runs one command.
        /// </summary>
        /// <param name="args">The command and its arguments.</param>
        /// <param name="stdout">Where results and the help text go.</param>
        /// <param name="stderr">Where errors go, the tool's log channel.</param>
        /// <returns>0 on success, 1 when an algorithm throws, 2 on a usage error.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        internal static int Run(string[] args, TextWriter stdout, TextWriter stderr)
        {
            if (args == null)
            {
                throw new ArgumentNullException(nameof(args));
            }

            if (stdout == null)
            {
                throw new ArgumentNullException(nameof(stdout));
            }

            if (stderr == null)
            {
                throw new ArgumentNullException(nameof(stderr));
            }

            // A call with no command cannot do anything, so it is told how to call the tool and fails, never exits 0.
            if (args.Length == 0)
            {
                WriteUsage(stderr);
                return ExitUsage;
            }

            string command = args[0];
            if (string.Equals(command, "help", StringComparison.Ordinal)
                || string.Equals(command, "--help", StringComparison.Ordinal)
                || string.Equals(command, "-h", StringComparison.Ordinal))
            {
                WriteUsage(stdout);
                return ExitSuccess;
            }

            if (string.Equals(command, "list", StringComparison.Ordinal))
            {
                return List(stdout);
            }

            if (string.Equals(command, "describe", StringComparison.Ordinal))
            {
                return Describe(args, stdout, stderr);
            }

            return Execute(args, stdout, stderr);
        }

        private static void AddOutputs(string name, IReadOnlyList<ParameterInfo> parameters, object[] values, JsonObject payload)
        {
            bool hasOutputs = false;
            JsonObject outputs = new JsonObject();
            for (int i = 0; i < parameters.Count; i++)
            {
                if (!parameters[i].IsOut)
                {
                    continue;
                }

                string? parameterName = parameters[i].Name;
                if (parameterName == null)
                {
                    throw new InvalidOperationException(
                        AlgorithmPrefix + name + "' has an out parameter without a name, so its result cannot be reported.");
                }

                outputs[parameterName] = ToNode(values[i]);
                hasOutputs = true;
            }

            if (hasOutputs)
            {
                payload["outputs"] = outputs;
            }
        }

        /// <summary>
        /// Writes one algorithm as a JSON card: its name, pattern, inputs, output, example and parameters.
        /// </summary>
        /// <param name="args">The command line, with the algorithm name second.</param>
        /// <param name="stdout">Where the card goes.</param>
        /// <param name="stderr">Where a usage error goes.</param>
        /// <returns>0 when the card is written, 2 on a missing or unknown name.</returns>
        private static int Describe(string[] args, TextWriter stdout, TextWriter stderr)
        {
            if (args.Length != 2)
            {
                stderr.WriteLine("describe expects 1 arg: the algorithm name");
                return ExitUsage;
            }

            AlgorithmInfo? info;
            if (!AlgorithmCatalog.TryFind(args[1], out info) || info == null || info.inProcessOnly)
            {
                stderr.WriteLine(Unknown(args[1]));
                return ExitUsage;
            }

            ParameterInfo[] methodParameters = ResolveMethod(info).GetParameters();
            JsonArray parameters = new JsonArray();
            for (int i = 0; i < methodParameters.Length; i++)
            {
                ParameterInfo parameter = methodParameters[i];
                if (parameter.IsOut)
                {
                    continue;
                }

                string? parameterName = parameter.Name;
                if (parameterName == null)
                {
                    throw new InvalidOperationException(
                        AlgorithmPrefix + info.Name + "' has a parameter without a name, so the card cannot name it.");
                }

                parameters.Add(new JsonObject
                {
                    ["name"] = parameterName,
                    ["type"] = ArgumentConverter.TypeName(parameter.ParameterType),
                });
            }

            JsonObject card = new JsonObject
            {
                ["name"] = info.Name,
                ["pattern"] = info.Pattern,
                ["inputs"] = info.Inputs,
                ["output"] = info.Output,
                ["example"] = info.Example,
                ["parameters"] = parameters,
            };
            stdout.WriteLine(card.ToJsonString(JsonOptions));
            return ExitSuccess;
        }

        /// <summary>
        /// Runs one algorithm with the given arguments and writes its result as one line of JSON.
        /// </summary>
        /// <param name="args">The algorithm name and its arguments.</param>
        /// <param name="stdout">Where the result goes.</param>
        /// <param name="stderr">Where an error goes.</param>
        /// <returns>0 when the algorithm returns, 1 when it throws, 2 on a bad name or argument.</returns>
        private static int Execute(string[] args, TextWriter stdout, TextWriter stderr)
        {
            string name = args[0];
            AlgorithmInfo? info;
            if (!AlgorithmCatalog.TryFind(name, out info) || info == null || info.inProcessOnly)
            {
                stderr.WriteLine(Unknown(name));
                return ExitUsage;
            }

            MethodInfo method = ResolveMethod(info);
            IReadOnlyList<ParameterInfo> parameters = method.GetParameters();
            int inputCount = 0;
            for (int i = 0; i < parameters.Count; i++)
            {
                if (!parameters[i].IsOut)
                {
                    inputCount++;
                }
            }

            if (args.Length - 1 != inputCount)
            {
                stderr.WriteLine(
                    name + " expects " + inputCount.ToString(CultureInfo.InvariantCulture) + " args: " + info.Inputs);
                return ExitUsage;
            }

            object[] values = new object[parameters.Count];
            object[] inputsValues = new object[inputCount];
            try
            {
                ParseInputs(args, parameters, values, inputsValues);
            }
            catch (FormatException exception)
            {
                return LogArgumentFailure(stderr, exception);
            }

            object? result;
            try
            {
                result = method.Invoke(null, values);
            }
            catch (TargetInvocationException exception)
            {
                return LogAlgorithmFailure(stderr, exception);
            }

            if (result == null)
            {
                throw new InvalidOperationException(
                    AlgorithmPrefix + name + "' returned nothing, which cannot cross a command line.");
            }

            JsonArray inputs = new JsonArray();
            for (int i = 0; i < inputsValues.Length; i++)
            {
                inputs.Add(ToNode(inputsValues[i]));
            }

            JsonObject payload = new JsonObject
            {
                ["algorithm"] = name,
                ["inputs"] = inputs,
                ["result"] = ToNode(result),
            };

            AddOutputs(name, parameters, values, payload);

            stdout.WriteLine(payload.ToJsonString(JsonOptions));
            return ExitSuccess;
        }

        /// <summary>
        /// Writes one line per algorithm: its name, a tab, then the pattern it solves.
        /// </summary>
        /// <param name="stdout">Where the list goes.</param>
        /// <returns>0, because listing always succeeds.</returns>
        private static int List(TextWriter stdout)
        {
            IReadOnlyList<AlgorithmInfo> all = AlgorithmCatalog.All;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].inProcessOnly)
                {
                    continue;
                }

                stdout.WriteLine(all[i].Name + "\t" + all[i].Pattern);
            }

            return ExitSuccess;
        }

        /// <summary>
        /// Writes the failure of an algorithm to the tool's log channel, stderr, so the caller reads what went wrong inside
        /// it, and returns the algorithm exit code.
        /// </summary>
        /// <param name="stderr">Where the message goes.</param>
        /// <param name="exception">The failure reflection wrapped around the algorithm's own exception.</param>
        /// <returns>1, the exit code of an algorithm that threw.</returns>
        /// <exception cref="TargetInvocationException">The wrapper carries no inner exception to report.</exception>
        private static int LogAlgorithmFailure(TextWriter stderr, TargetInvocationException exception)
        {
            Exception? inner = exception.InnerException;
            if (inner == null)
            {
                throw exception;
            }

            stderr.WriteLine("error: " + inner.Message);
            return ExitAlgorithmFailed;
        }

        /// <summary>
        /// Writes the message of an argument that does not fit its type to the tool's log channel, stderr, so the caller
        /// reads why the call was refused, and returns the usage exit code.
        /// </summary>
        /// <param name="stderr">Where the message goes.</param>
        /// <param name="exception">The refusal from the converter.</param>
        /// <returns>2, the exit code of a usage error.</returns>
        private static int LogArgumentFailure(TextWriter stderr, FormatException exception)
        {
            stderr.WriteLine(exception.Message);
            return ExitUsage;
        }

        private static void ParseInputs(string[] args, IReadOnlyList<ParameterInfo> parameters, object[] values, object[] inputsValues)
        {
            int argument = 0;
            for (int i = 0; i < parameters.Count; i++)
            {
                ParameterInfo parameter = parameters[i];
                if (parameter.IsOut)
                {
                    continue;
                }

                string? parameterName = parameter.Name;
                if (parameterName == null)
                {
                    throw new InvalidOperationException(
                        AlgorithmPrefix + args[0] + "' has a parameter without a name, so its argument cannot be reported.");
                }

                object value = ArgumentConverter.Convert(args[argument + 1], parameter.ParameterType, parameterName);
                values[i] = value;
                inputsValues[argument] = value;
                argument++;
            }
        }

        /// <summary>
        /// Closes a generic algorithm's method over <see cref="string"/>, the only element type the command line binds, so
        /// an algorithm such as myers-diff can be described and run.
        /// </summary>
        /// <param name="info">The catalog entry.</param>
        /// <returns>The method to reflect on, closed over string when it is generic.</returns>
        /// <exception cref="InvalidOperationException">The method has more than one generic parameter.</exception>
        private static MethodInfo ResolveMethod(AlgorithmInfo info)
        {
            if (!info.Method.IsGenericMethodDefinition)
            {
                return info.Method;
            }

            Type[] genericArguments = info.Method.GetGenericArguments();
            if (genericArguments.Length != 1)
            {
                throw new InvalidOperationException(
                    AlgorithmPrefix + info.Name + "' has " + genericArguments.Length.ToString(CultureInfo.InvariantCulture)
                    + " generic parameters, but the command line can bind only one over string.");
            }

            return info.Method.MakeGenericMethod(typeof(string));
        }

        /// <summary>
        /// Turns one typed value into its JSON node, so a number prints as a number and a string as a quoted string.
        /// </summary>
        /// <param name="value">The value the algorithm or the converter produced.</param>
        /// <returns>The JSON node.</returns>
        /// <exception cref="InvalidOperationException">The value cannot be written as JSON.</exception>
        private static JsonNode ToNode(object value)
        {
            JsonNode? node = JsonSerializer.SerializeToNode(value, value.GetType());
            if (node == null)
            {
                throw new InvalidOperationException(
                    "The value of type " + value.GetType().Name + " cannot be written as JSON.");
            }

            return node;
        }

        /// <summary>
        /// Writes the message for a name the catalog does not hold.
        /// </summary>
        /// <param name="name">The name the caller typed.</param>
        /// <returns>The message, without a line break.</returns>
        private static string Unknown(string name)
        {
            return "unknown algorithm '" + name + "'; run 'anointed-algo list'";
        }

        /// <summary>
        /// Writes the usage text.
        /// </summary>
        /// <param name="writer">Where the text goes.</param>
        private static void WriteUsage(TextWriter writer)
        {
            for (int i = 0; i < UsageLines.Length; i++)
            {
                writer.WriteLine(UsageLines[i]);
            }
        }
    }
}
