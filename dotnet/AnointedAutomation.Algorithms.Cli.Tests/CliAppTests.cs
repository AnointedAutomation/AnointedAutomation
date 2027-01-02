// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Text.Json;
using Xunit;

namespace AnointedAutomation.Algorithms.Cli.Tests
{
    /// <summary>
    /// Unit tests for the <c>anointed-algo</c> command line: it lists the catalog, describes one algorithm, runs one and
    /// answers every bad call with the message and the exit code the tool promises.
    /// </summary>
    public class CliAppTests
    {
        private const string Algorithm = "algorithm";
        private const string Describe = "describe";
        private const string Inputs = "inputs";
        private const string MyersDiff = "myers-diff";
        private const string Outputs = "outputs";
        private const string Parameters = "parameters";
        private const string Result = "result";
        private const string TopologicalSort = "topological-sort";
        private const string WrapAdd = "wrap-add";

        /// <summary>
        /// Proves that <c>describe median-absolute-deviation</c> names the single input as a <c>double[]</c>,
        /// so the card for a list-valued algorithm reads its parameter instead of failing the command-line type check.
        /// </summary>
        [Fact]
        public void Describe_MedianAbsoluteDeviation_PrintsDoubleList()
        {
            CliResult result = Run(Describe, "median-absolute-deviation");

            Assert.Equal(0, result.ExitCode);
            Assert.Equal(string.Empty, result.Error);
            using JsonDocument card = JsonDocument.Parse(result.Output);
            JsonElement root = card.RootElement;
            Assert.Equal("median-absolute-deviation", root.GetProperty("name").GetString());
            JsonElement parameters = root.GetProperty(Parameters);
            Assert.Equal(1, parameters.GetArrayLength());
            Assert.Equal("values", parameters[0].GetProperty("name").GetString());
            Assert.Equal("double[]", parameters[0].GetProperty("type").GetString());
        }

        /// <summary>
        /// Proves that <c>describe myers-diff</c> closes the generic algorithm over string and names all four input
        /// parameters, so the catalog entry does not crash the tool and a caller sees the list and comparer types.
        /// </summary>
        [Fact]
        public void Describe_MyersDiff_PrintsClosedStringParameters()
        {
            CliResult result = Run(Describe, MyersDiff);

            Assert.Equal(0, result.ExitCode);
            Assert.Equal(string.Empty, result.Error);
            using JsonDocument card = JsonDocument.Parse(result.Output);
            JsonElement root = card.RootElement;
            Assert.Equal(MyersDiff, root.GetProperty("name").GetString());
            JsonElement parameters = root.GetProperty(Parameters);
            Assert.Equal(4, parameters.GetArrayLength());
            Assert.Equal("before", parameters[0].GetProperty("name").GetString());
            Assert.Equal("IReadOnlyList<string>", parameters[0].GetProperty("type").GetString());
            Assert.Equal("after", parameters[1].GetProperty("name").GetString());
            Assert.Equal("IReadOnlyList<string>", parameters[1].GetProperty("type").GetString());
            Assert.Equal("comparer", parameters[2].GetProperty("name").GetString());
            Assert.Equal("IEqualityComparer<string>", parameters[2].GetProperty("type").GetString());
            Assert.Equal("maxEdits", parameters[3].GetProperty("name").GetString());
            Assert.Equal("int", parameters[3].GetProperty("type").GetString());
        }

        /// <summary>
        /// Proves that <c>describe topological-sort</c> names the three input parameters with their types and leaves out
        /// the two out parameters, so the card lists what the caller must pass.
        /// </summary>
        [Fact]
        public void Describe_TopologicalSort_PrintsInputParameters()
        {
            CliResult result = Run(Describe, TopologicalSort);

            Assert.Equal(0, result.ExitCode);
            Assert.Equal(string.Empty, result.Error);
            using JsonDocument card = JsonDocument.Parse(result.Output);
            JsonElement root = card.RootElement;
            Assert.Equal(TopologicalSort, root.GetProperty("name").GetString());
            JsonElement parameters = root.GetProperty(Parameters);
            Assert.Equal(3, parameters.GetArrayLength());
            Assert.Equal("nodeCount", parameters[0].GetProperty("name").GetString());
            Assert.Equal("int", parameters[0].GetProperty("type").GetString());
            Assert.Equal("edgeFrom", parameters[1].GetProperty("name").GetString());
            Assert.Equal("int[]", parameters[1].GetProperty("type").GetString());
            Assert.Equal("edgeTo", parameters[2].GetProperty("name").GetString());
            Assert.Equal("int[]", parameters[2].GetProperty("type").GetString());
        }

        /// <summary>
        /// Proves that <c>describe wrap-add</c> writes the card as JSON with the name, the pattern, the inputs, the output,
        /// the example and one parameter per argument, each with its parameter name and C# type.
        /// </summary>
        [Fact]
        public void Describe_WrapAdd_PrintsCardJson()
        {
            CliResult result = Run(Describe, WrapAdd);

            Assert.Equal(0, result.ExitCode);
            Assert.Equal(string.Empty, result.Error);
            using JsonDocument card = JsonDocument.Parse(result.Output);
            JsonElement root = card.RootElement;
            Assert.Equal(WrapAdd, root.GetProperty("name").GetString());
            Assert.StartsWith("Anything that wraps around:", root.GetProperty("pattern").GetString()!, StringComparison.Ordinal);
            Assert.Equal("value (long), step (long, may be negative), size (long > 0)", root.GetProperty(Inputs).GetString());
            Assert.Equal("long in [0, size)", root.GetProperty("output").GetString());
            Assert.Equal("wrap-add 11 3 12 => 2", root.GetProperty("example").GetString());

            JsonElement parameters = root.GetProperty(Parameters);
            Assert.Equal(3, parameters.GetArrayLength());
            Assert.Equal("value", parameters[0].GetProperty("name").GetString());
            Assert.Equal("long", parameters[0].GetProperty("type").GetString());
            Assert.Equal("step", parameters[1].GetProperty("name").GetString());
            Assert.Equal("long", parameters[1].GetProperty("type").GetString());
            Assert.Equal("size", parameters[2].GetProperty("name").GetString());
            Assert.Equal("long", parameters[2].GetProperty("type").GetString());
        }

        /// <summary>
        /// Proves that help writes the usage text on stdout and exits 0 for each of its three spellings, so asking how to
        /// call the tool is never an error.
        /// </summary>
        [Fact]
        public void Help_Exit0_UsageOnStdout()
        {
            string[] spellings = new string[] { "help", "--help", "-h" };
            for (int i = 0; i < spellings.Length; i++)
            {
                CliResult result = Run(spellings[i]);

                Assert.Equal(0, result.ExitCode);
                Assert.Equal(string.Empty, result.Error);
                Assert.Contains("Usage: anointed-algo list", result.Output);
                Assert.Contains("Exit codes:", result.Output);
            }
        }
        /// <summary>
        /// Proves that <c>list</c> writes one line per algorithm as name, a tab, then the pattern, in catalog order, so a
        /// script can read the names and a person can see what each one solves.
        /// </summary>
        [Fact]
        public void List_PrintsEveryAlgorithmInNameOrder()
        {
            CliResult result = Run("list");

            Assert.Equal(0, result.ExitCode);
            Assert.Equal(string.Empty, result.Error);
            string[] lines = result.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            Assert.Equal(39, lines.Length);
            Assert.StartsWith("align-down\t", lines[0], StringComparison.Ordinal);
            for (int i = 0; i < lines.Length; i++)
            {
                Assert.Contains("\t", lines[i]);
            }

            Assert.Contains(
                "wrap-add\tAnything that wraps around: clocks, compass headings, weekdays, months, ring buffers, rotating schedules.",
                lines);
            Assert.Contains("median-absolute-deviation\t", result.Output);
            Assert.Contains("robust-outlier-indices\t", result.Output);
            Assert.Contains(lines, line => line.StartsWith("period-index\t", StringComparison.Ordinal));
            Assert.Contains(lines, line => line.StartsWith("next-occurrence\t", StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves that a call with no command writes the usage text on stderr and exits 2, so the tool never answers a bare
        /// call with a result or a pass.
        /// </summary>
        [Fact]
        public void NoArgs_Exit2_Usage()
        {
            CliResult result = Run();

            Assert.Equal(2, result.ExitCode);
            Assert.Equal(string.Empty, result.Output);
            Assert.Contains("Usage: anointed-algo list", result.Error);
            Assert.Contains("anointed-algo describe <name>", result.Error);
            Assert.Contains("anointed-algo <name> <args...>", result.Error);
        }

        /// <summary>
        /// Proves that a circle of size zero makes the algorithm throw, which the tool reports as one error line and exit 1,
        /// so a failure inside the algorithm is told apart from a bad call.
        /// </summary>
        [Fact]
        public void Run_AlgorithmThrows_Exit1()
        {
            CliResult result = Run(WrapAdd, "11", "3", "0");

            Assert.Equal(1, result.ExitCode);
            Assert.Equal(string.Empty, result.Output);
            Assert.StartsWith("error: The circle size must be greater than zero", result.Error, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves that an in-process-only algorithm such as find-then-refute is neither run nor described from a shell,
        /// because its interface and callback parameters cannot cross a command line.
        /// </summary>
        [Fact]
        public void Run_InProcessOnly_Exit2_Unknown()
        {
            CliResult run = Run("find-then-refute");
            CliResult describe = Run(Describe, "find-then-refute");

            Assert.Equal(2, run.ExitCode);
            Assert.Equal("unknown algorithm 'find-then-refute'; run 'anointed-algo list'\n", run.Error);
            Assert.Equal(2, describe.ExitCode);
        }

        /// <summary>
        /// Proves that <c>myers-diff</c> runs through the tool: string lists are parsed from brackets, the comparer is
        /// ordinal, and the edit runs come back as JSON, so the generic algorithm is callable from the command line.
        /// </summary>
        [Fact]
        public void Run_MyersDiff_PrintsEditRuns()
        {
            CliResult result = Run(MyersDiff, "[a,b,c]", "[a,c]", "ordinal", "10");

            Assert.Equal(0, result.ExitCode);
            Assert.Equal(string.Empty, result.Error);
            using JsonDocument payload = JsonDocument.Parse(result.Output);
            JsonElement root = payload.RootElement;
            Assert.Equal(MyersDiff, root.GetProperty(Algorithm).GetString());
            JsonElement runs = root.GetProperty(Result);
            Assert.Equal(3, runs.GetArrayLength());
            Assert.Equal(1, runs[0].GetProperty("Kind").GetInt32());
            Assert.Equal(3, runs[1].GetProperty("Kind").GetInt32());
            Assert.Equal(1, runs[2].GetProperty("Kind").GetInt32());
        }

        /// <summary>
        /// Proves that a word where a number belongs names the parameter that refused it, and exits 2, so the caller knows
        /// which argument to fix.
        /// </summary>
        [Fact]
        public void Run_NotANumber_Exit2_NamesParameter()
        {
            CliResult result = Run(WrapAdd, "11", "three", "12");

            Assert.Equal(2, result.ExitCode);
            Assert.Equal(string.Empty, result.Output);
            Assert.Equal("argument 'step' must be long: got 'three'\n", result.Error);
        }

        /// <summary>
        /// Proves that <c>robust-outlier-indices</c> runs through the tool: the double list crosses from a bracketed
        /// argument and the outlier indices come back as JSON, so the new algorithm is callable from the command line.
        /// </summary>
        [Fact]
        public void Run_RobustOutlierIndices_ReadsDoubleList()
        {
            CliResult result = Run("robust-outlier-indices", "[1,2,3,4,100]", "3");

            Assert.Equal(0, result.ExitCode);
            Assert.Equal(string.Empty, result.Error);
            using JsonDocument payload = JsonDocument.Parse(result.Output);
            JsonElement root = payload.RootElement;
            Assert.Equal("robust-outlier-indices", root.GetProperty(Algorithm).GetString());
            JsonElement outliers = root.GetProperty(Result);
            Assert.Equal(1, outliers.GetArrayLength());
            Assert.Equal(4, outliers[0].GetInt32());
        }

        /// <summary>
        /// Proves that the documented topological-sort example runs: the arrays cross as inputs, the return value is the
        /// result, and the out arrays appear under outputs. A cyclic call reports its cycle the same way.
        /// </summary>
        [Fact]
        public void Run_TopologicalSort_PrintsResultAndOutputs()
        {
            CliResult acyclic = Run(TopologicalSort, "3", "[0,0]", "[1,2]");

            Assert.Equal(0, acyclic.ExitCode);
            Assert.Equal(string.Empty, acyclic.Error);
            using JsonDocument acyclicPayload = JsonDocument.Parse(acyclic.Output);
            JsonElement acyclicRoot = acyclicPayload.RootElement;
            Assert.Equal(TopologicalSort, acyclicRoot.GetProperty(Algorithm).GetString());
            Assert.Equal(3, acyclicRoot.GetProperty(Inputs).GetArrayLength());
            Assert.Equal(3, acyclicRoot.GetProperty(Inputs)[0].GetInt32());
            Assert.True(acyclicRoot.GetProperty(Result).GetBoolean());
            JsonElement order = acyclicRoot.GetProperty(Outputs).GetProperty("order");
            Assert.Equal(3, order.GetArrayLength());
            Assert.Equal(0, order[0].GetInt32());
            Assert.Equal(1, order[1].GetInt32());
            Assert.Equal(2, order[2].GetInt32());
            Assert.Equal(0, acyclicRoot.GetProperty(Outputs).GetProperty("cycle").GetArrayLength());

            CliResult cyclic = Run(TopologicalSort, "2", "[0,1]", "[1,0]");

            Assert.Equal(0, cyclic.ExitCode);
            Assert.Equal(string.Empty, cyclic.Error);
            using JsonDocument cyclicPayload = JsonDocument.Parse(cyclic.Output);
            JsonElement cyclicRoot = cyclicPayload.RootElement;
            Assert.False(cyclicRoot.GetProperty(Result).GetBoolean());
            Assert.Equal(0, cyclicRoot.GetProperty(Outputs).GetProperty("order").GetArrayLength());
            JsonElement cycle = cyclicRoot.GetProperty(Outputs).GetProperty("cycle");
            Assert.Equal(2, cycle.GetArrayLength());
            Assert.Equal(0, cycle[0].GetInt32());
            Assert.Equal(1, cycle[1].GetInt32());
        }

        /// <summary>
        /// Proves that an unknown name writes the one line that says how to see the names, on stderr only, and exits 2, so a
        /// script cannot read a typo as a result.
        /// </summary>
        [Fact]
        public void Run_UnknownName_Exit2_Stderr()
        {
            CliResult result = Run("nope");

            Assert.Equal(2, result.ExitCode);
            Assert.Equal(string.Empty, result.Output);
            Assert.Equal("unknown algorithm 'nope'; run 'anointed-algo list'\n", result.Error);
        }

        /// <summary>
        /// Proves that the documented clock example prints one line of JSON with the algorithm, the typed inputs and the
        /// result, so a script computes with the library instead of by hand.
        /// </summary>
        [Fact]
        public void Run_WrapAdd_ClockExample_PrintsResultTwo()
        {
            CliResult result = Run(WrapAdd, "11", "3", "12");

            Assert.Equal(0, result.ExitCode);
            Assert.Equal(string.Empty, result.Error);
            Assert.Equal("{\"algorithm\":\"wrap-add\",\"inputs\":[11,3,12],\"result\":2}\n", result.Output);
        }

        /// <summary>
        /// Proves that a negative step is read as a backward move, so moving one hour back from 11 on a 12 hour clock gives
        /// 10 rather than a wrapping error.
        /// </summary>
        [Fact]
        public void Run_WrapAdd_NegativeStep_ParsesNegative()
        {
            CliResult result = Run(WrapAdd, "1", "-3", "12");

            Assert.Equal(0, result.ExitCode);
            using JsonDocument payload = JsonDocument.Parse(result.Output);
            Assert.Equal(-3, payload.RootElement.GetProperty(Inputs)[1].GetInt64());
            Assert.Equal(10, payload.RootElement.GetProperty(Result).GetInt64());
        }

        /// <summary>
        /// Proves that too few arguments write how many the algorithm expects and what they are, and exit 2, so the caller
        /// reads the shape of the call instead of guessing.
        /// </summary>
        [Fact]
        public void Run_WrongArgCount_Exit2_ShowsInputs()
        {
            CliResult result = Run(WrapAdd, "11", "3");

            Assert.Equal(2, result.ExitCode);
            Assert.Equal(string.Empty, result.Output);
            Assert.Equal(
                "wrap-add expects 3 args: value (long), step (long, may be negative), size (long > 0)\n",
                result.Error);
        }

        /// <summary>
        /// Runs the tool with the given arguments and captures both writers.
        /// </summary>
        /// <param name="args">The command line.</param>
        /// <returns>The exit code and what each writer received.</returns>
        private static CliResult Run(params string[] args)
        {
            using StringWriter stdout = new StringWriter();
            using StringWriter stderr = new StringWriter();
            int exitCode = CliApp.Run(args, stdout, stderr);
            CliResult result = new CliResult(exitCode, stdout.ToString(), stderr.ToString());
            return result;
        }

        /// <summary>
        /// One run of the tool: its exit code and the text of each writer.
        /// </summary>
        private sealed class CliResult
        {
            /// <summary>
            /// Keeps what one run wrote.
            /// </summary>
            /// <param name="exitCode">The exit code.</param>
            /// <param name="output">What stdout received.</param>
            /// <param name="error">What stderr received.</param>
            internal CliResult(int exitCode, string output, string error)
            {
                ExitCode = exitCode;
                Output = output;
                Error = error;
            }

            /// <summary>Gets what stderr received.</summary>
            internal string Error { get; }

            /// <summary>Gets the exit code.</summary>
            internal int ExitCode { get; }

            /// <summary>Gets what stdout received.</summary>
            internal string Output { get; }
        }
    }
}
