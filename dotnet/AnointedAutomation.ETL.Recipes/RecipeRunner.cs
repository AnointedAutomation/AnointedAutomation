// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;

namespace AnointedAutomation.ETL.Recipes
{
    /// <summary>
    /// The execution mode. Preview and dry-run are read-only; apply requires an exact approval or a bounded
    /// standing grant and verifies the written outputs against the manifest.
    /// </summary>
    public enum RecipeMode
    {
        /// <summary>Computes outputs in memory and writes nothing.</summary>
        Preview = 0,
        /// <summary>Computes outputs in memory, checks output destinations and writes nothing.</summary>
        DryRun = 1,
        /// <summary>Requires approval or a grant, writes outputs and verifies them.</summary>
        Apply = 2
    }

    /// <summary>
    /// A completed run: the result, its mode, and whether the written outputs verified against the manifest.
    /// </summary>
    public sealed class RecipeRun
    {
        /// <summary>
        /// Creates a run record.
        /// </summary>
        /// <param name="result">The result.</param>
        /// <param name="mode">The execution mode.</param>
        /// <param name="verified">True when apply wrote and re-read every output and the manifest matched.</param>
        /// <param name="verificationIssues">The verification issues; empty when verified.</param>
        /// <param name="writtenPaths">The output paths written by apply, or null for read-only runs.</param>
        public RecipeRun(RecipeResult result, RecipeMode mode, bool verified, IReadOnlyList<string> verificationIssues, IReadOnlyDictionary<string, string>? writtenPaths = null)
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            if (verificationIssues == null)
            {
                throw new ArgumentNullException(nameof(verificationIssues));
            }

            Result = result;
            Mode = mode;
            Verified = verified;
            VerificationIssues = verificationIssues;
            WrittenPaths = writtenPaths == null
                ? new Dictionary<string, string>(StringComparer.Ordinal)
                : new Dictionary<string, string>(writtenPaths, StringComparer.Ordinal);
        }

        /// <summary>Gets the run manifest.</summary>
        public RecipeManifest Manifest => Result.CreateManifest();

        /// <summary>Gets the execution mode.</summary>
        public RecipeMode Mode { get; }

        /// <summary>Gets the result.</summary>
        public RecipeResult Result { get; }

        /// <summary>Gets the verification issues; empty when verified.</summary>
        public IReadOnlyList<string> VerificationIssues { get; }

        /// <summary>Gets whether the written outputs verified against the manifest.</summary>
        public bool Verified { get; }

        /// <summary>Gets the output paths written by an apply run; empty for read-only runs.</summary>
        public IReadOnlyDictionary<string, string> WrittenPaths { get; }
    }

    /// <summary>
    /// Runs recipe specs against local CSV/JSON inputs. Preview and dry-run write nothing; apply requires an
    /// exact approval or a bounded grant, writes outputs atomically, re-reads them and verifies the manifest.
    /// Incremental runs reuse a watermarked state only when the recipe, version and plan fingerprint still match.
    /// </summary>
    public sealed class RecipeRunner
    {
        private readonly RecipeLibrary library;

        /// <summary>
        /// Creates a runner.
        /// </summary>
        /// <param name="library">The recipe library.</param>
        public RecipeRunner(RecipeLibrary library)
        {
            if (library == null)
            {
                throw new ArgumentNullException(nameof(library));
            }

            this.library = library;
        }

        /// <summary>
        /// Applies a recipe with an exact approval or a bounded grant, writes the outputs and verifies them.
        /// </summary>
        /// <param name="request">The run request.</param>
        /// <param name="approval">The exact approval; null when a grant is used.</param>
        /// <param name="grant">The bounded grant; null when an approval is used.</param>
        /// <param name="cancellationToken">The caller cancellation token.</param>
        /// <returns>The applied run with verification results.</returns>
        /// <exception cref="RecipeApprovalException">Neither an approval nor a grant was supplied, or one does not match the exact plan.</exception>
        public Task<RecipeRun> ApplyAsync(
            RecipeRunRequest request,
            RecipeApproval? approval,
            RecipeGrant? grant,
            CancellationToken cancellationToken)
        {
            return ExecuteAsync(request, RecipeMode.Apply, approval, grant, cancellationToken);
        }

        /// <summary>
        /// Dry-runs a recipe: computes outputs, checks that outputs do not overwrite inputs, and writes nothing.
        /// </summary>
        /// <param name="request">The run request.</param>
        /// <param name="cancellationToken">The caller cancellation token.</param>
        /// <returns>The dry-run run.</returns>
        public Task<RecipeRun> DryRunAsync(RecipeRunRequest request, CancellationToken cancellationToken)
        {
            return ExecuteAsync(request, RecipeMode.DryRun, null, null, cancellationToken);
        }

        /// <summary>
        /// Previews a recipe: computes and returns outputs and counts without writing anything.
        /// </summary>
        /// <param name="request">The run request.</param>
        /// <param name="cancellationToken">The caller cancellation token.</param>
        /// <returns>The read-only preview run.</returns>
        public Task<RecipeRun> PreviewAsync(RecipeRunRequest request, CancellationToken cancellationToken)
        {
            return ExecuteAsync(request, RecipeMode.Preview, null, null, cancellationToken);
        }

        private static void AuthorizeApply(
            RecipeApproval? approval,
            RecipeGrant? grant,
            RecipeResult result,
            LoadedInputs loaded)
        {
            if (approval == null && grant == null)
            {
                throw new RecipeApprovalException("Applying a recipe requires an exact approval or a bounded grant.");
            }

            if (approval != null)
            {
                approval.EnsureMatches(result);
            }
            else
            {
                grant!.EnsureAllows(result, loaded.Tables.Values.Sum(table => table.Count));
            }
        }

        private static string ComputePlanFingerprint(
            RecipeSpec spec,
            IReadOnlyDictionary<string, string> inputFingerprints,
            IReadOnlyDictionary<string, string> parameters,
            bool incremental,
            string? sinceUtc,
            IReadOnlyDictionary<string, IReadOnlyList<string>>? processedKeys)
        {
            StringBuilder builder = new StringBuilder();
            builder.Append(spec.ComputeHash()).Append('\n');
            string[] inputIds = RecipeSupport.SortedKeys(inputFingerprints);
            for (int index = 0; index < inputIds.Length; index++)
            {
                builder.Append("I").Append(inputIds[index]).Append('=').Append(inputFingerprints[inputIds[index]]).Append('\n');
            }

            string[] parameterIds = RecipeSupport.SortedKeys(parameters);
            for (int index = 0; index < parameterIds.Length; index++)
            {
                builder.Append("P").Append(parameterIds[index]).Append('=').Append(parameters[parameterIds[index]]).Append('\n');
            }

            builder.Append("M").Append(incremental ? "1" : "0").Append('\n');
            if (sinceUtc != null)
            {
                builder.Append("S").Append(sinceUtc).Append('\n');
            }

            if (processedKeys != null)
            {
                string[] processedIds = RecipeSupport.SortedKeys(processedKeys);
                for (int index = 0; index < processedIds.Length; index++)
                {
                    builder.Append("K").Append(processedIds[index]).Append('=');
                    IReadOnlyList<string> keys = processedKeys[processedIds[index]];
                    for (int keyIndex = 0; keyIndex < keys.Count; keyIndex++)
                    {
                        if (keyIndex > 0)
                        {
                            builder.Append(',');
                        }

                        builder.Append(keys[keyIndex]);
                    }

                    builder.Append('\n');
                }
            }

            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString())));
        }

        private static string ComputeStateFingerprint(
            RecipeSpec spec,
            IReadOnlyDictionary<string, string> parameters)
        {
            StringBuilder builder = new StringBuilder();
            builder.Append(spec.ComputeHash()).Append('\n');
            string[] parameterIds = RecipeSupport.SortedKeys(parameters);
            for (int index = 0; index < parameterIds.Length; index++)
            {
                builder.Append(parameterIds[index]).Append('=').Append(parameters[parameterIds[index]]).Append('\n');
            }

            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString())));
        }

        private static RecipeRun CreateReadOnlyRun(
            RecipeMode mode,
            Dictionary<string, string> inputPaths,
            Dictionary<string, string> outputPaths,
            RecipeResult result)
        {
            if (mode == RecipeMode.DryRun)
            {
                EnsureOutputsDoNotOverlapInputs(inputPaths, outputPaths);
            }

            return new RecipeRun(result, mode, false, Array.Empty<string>());
        }

        private static void EnsureOutputsDoNotOverlapInputs(
            Dictionary<string, string> inputPaths,
            Dictionary<string, string> outputPaths)
        {
            HashSet<string> seenOutputPaths = new HashSet<string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> output in outputPaths)
            {
                string fullOutputPath = Path.GetFullPath(output.Value);
                if (!seenOutputPaths.Add(fullOutputPath))
                {
                    throw new RecipeInputException(RecipeSupport.OutputLabel + output.Key + "' would overwrite another output.");
                }

                string? matchingInputKey = inputPaths
                    .Where(input => string.Equals(Path.GetFullPath(input.Value), fullOutputPath, StringComparison.Ordinal))
                    .Select(input => input.Key)
                    .FirstOrDefault();
                if (matchingInputKey != null)
                {
                    throw new RecipeInputException(RecipeSupport.OutputLabel + output.Key + "' would overwrite input '" + matchingInputKey + "'.");
                }
            }
        }

        private static void EnsureVersionMatches(RecipeRunRequest request, RecipeSpec spec)
        {
            if (request.RecipeVersion != null && !string.Equals(request.RecipeVersion, spec.Version, StringComparison.Ordinal))
            {
                throw new RecipeInputException("The request version '" + request.RecipeVersion + "' does not match recipe '" + spec.Id + "' version '" + spec.Version + "'.");
            }
        }

        private static void EnsureWritableParent(string path)
        {
            string? directory = Path.GetDirectoryName(Path.GetFullPath(path));
            if (string.IsNullOrEmpty(directory))
            {
                return;
            }

            if (!Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }
        }

        private async Task<RecipeRun> ExecuteAsync(
            RecipeRunRequest request,
            RecipeMode mode,
            RecipeApproval? approval,
            RecipeGrant? grant,
            CancellationToken cancellationToken)
        {
            RecipeDefinition definition = library.Find(request.RecipeId);
            EnsureVersionMatches(request, definition.Spec);
            RecipeParameters parameters = new RecipeParameters(definition.Spec, request.Parameters);
            LoadedInputs loaded = LoadInputs(definition, request);
            string stateFingerprint = ComputeStateFingerprint(definition.Spec, parameters.Values);
            (string? sinceUtc, bool incremental, RecipeIncrementalState? previousState) = ResolveIncremental(request, definition.Spec, stateFingerprint);
            string planFingerprint = ComputePlanFingerprint(definition.Spec, loaded.Fingerprints, parameters.Values, incremental, sinceUtc, previousState == null ? null : previousState.ProcessedKeys);
            Dictionary<string, string> outputPaths = (mode == RecipeMode.Apply || mode == RecipeMode.DryRun)
                ? NormalizeOutputPaths(ResolveOutputPaths(definition.Spec, request, planFingerprint, incremental))
                : new Dictionary<string, string>(StringComparer.Ordinal);
            Dictionary<string, string> baseOutputPaths = new Dictionary<string, string>(StringComparer.Ordinal);
            if (request.OutputDirectory != null || request.OutputPaths.Count > 0)
            {
                baseOutputPaths = NormalizeOutputPaths(ResolveOutputPaths(definition.Spec, request, planFingerprint, false));
            }
            RecipeExecutionResult execution = await RunRecipeAsync(definition, loaded, parameters, sinceUtc, incremental, previousState == null ? new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal) : previousState.ProcessedKeys, cancellationToken).ConfigureAwait(false);
            ValidateExecution(definition.Spec, execution);
            RecipeResult result = new RecipeResult(
                definition.Spec,
                definition.Spec.ComputeHash(),
                planFingerprint,
                parameters.Values,
                loaded.Fingerprints,
                execution.Outputs,
                execution.Counts,
                execution.Watermark,
                incremental,
                sinceUtc,
                execution.ProcessedKeys,
                loaded.Paths,
                baseOutputPaths);
            if (mode != RecipeMode.Apply)
            {
                return CreateReadOnlyRun(mode, loaded.Paths, outputPaths, result);
            }

            return await ApplyVerifiedAsync(request, definition, loaded, result, approval, grant, incremental, previousState, outputPaths, cancellationToken).ConfigureAwait(false);
        }

        private async Task<RecipeRun> ApplyVerifiedAsync(
            RecipeRunRequest request,
            RecipeDefinition definition,
            LoadedInputs loaded,
            RecipeResult result,
            RecipeApproval? approval,
            RecipeGrant? grant,
            bool incremental,
            RecipeIncrementalState? previousState,
            Dictionary<string, string> outputPaths,
            CancellationToken cancellationToken)
        {
            AuthorizeApply(approval, grant, result, loaded);
            bool hasNewRows = !incremental || result.ProcessedKeys.Values.SelectMany(keys => keys).Any();
            if (!hasNewRows)
            {
                return new RecipeRun(result, RecipeMode.Apply, true, Array.Empty<string>(), outputPaths);
            }

            await WriteOutputsAsync(definition.Spec, loaded.Paths, result, outputPaths, cancellationToken).ConfigureAwait(false);
            VerifyOrThrow(definition.Spec, result, outputPaths);
            PersistIncremental(request, definition.Spec, stateFingerprint, planFingerprint, result, previousState == null ? null : previousState.ProcessedKeys);
            return new RecipeRun(result, RecipeMode.Apply, true, Array.Empty<string>(), outputPaths);
        }

        private LoadedInputs LoadInputs(RecipeDefinition definition, RecipeRunRequest request)
        {
            Dictionary<string, Table> tables = new Dictionary<string, Table>(StringComparer.Ordinal);
            Dictionary<string, string> fingerprints = new Dictionary<string, string>(StringComparer.Ordinal);
            Dictionary<string, string> paths = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (RecipeInput input in definition.Spec.Inputs)
            {
                string configured = request.InputPaths.TryGetValue(input.Id, out string? overridePath) ? overridePath : input.Path;
                string fullPath = Path.IsPathRooted(configured) ? configured : Path.Combine(library.BaseDirectory, configured);
                if (!File.Exists(fullPath))
                {
                    throw new RecipeInputException("Input '" + input.Id + "' file not found: " + fullPath);
                }

                string text = File.ReadAllText(fullPath);
                Table table = string.Equals(input.Kind, "csv", StringComparison.Ordinal)
                    ? Table.ParseCsv(text, input.Columns)
                    : Table.ParseJson(text, input.Columns);
                tables[input.Id] = table;
                fingerprints[input.Id] = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
                paths[input.Id] = Path.GetFullPath(fullPath);
            }

            return new LoadedInputs(tables, fingerprints, paths);
        }

        private static Dictionary<string, string> NormalizeOutputPaths(Dictionary<string, string> paths)
        {
            Dictionary<string, string> normalized = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> entry in paths)
            {
                normalized[entry.Key] = Path.GetFullPath(entry.Value);
            }

            return normalized;
        }

        private static void PersistIncremental(
            RecipeRunRequest request,
            RecipeSpec spec,
            string stateFingerprint,
            string planFingerprint,
            RecipeResult result,
            IReadOnlyDictionary<string, IReadOnlyList<string>>? previousProcessedKeys)
        {
            if (!request.Incremental)
            {
                return;
            }

            if (result.Watermark == null)
            {
                throw new RecipeStateException("The recipe did not produce a watermark, so incremental state cannot be persisted.");
            }

            Dictionary<string, IReadOnlyList<string>> processedKeys = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
            if (previousProcessedKeys != null)
            {
                foreach (KeyValuePair<string, IReadOnlyList<string>> entry in previousProcessedKeys)
                {
                    processedKeys[entry.Key] = entry.Value;
                }
            }

            foreach (KeyValuePair<string, IReadOnlyList<string>> entry in result.ProcessedKeys)
            {
                processedKeys[entry.Key] = entry.Value;
            }

            new RecipeIncrementalState(
                spec.Id,
                spec.Version,
                planFingerprint,
                stateFingerprint,
                DateTimeOffset.UtcNow,
                result.Watermark,
                processedKeys).Save(request.IncrementalStatePath!);
        }

        private static (string? SinceUtc, bool Incremental, RecipeIncrementalState? State) ResolveIncremental(
            RecipeRunRequest request,
            RecipeSpec spec,
            string stateFingerprint)
        {
            if (!request.Incremental)
            {
                return (null, false, null);
            }

            if (string.IsNullOrWhiteSpace(request.IncrementalStatePath))
            {
                throw new RecipeStateException("An incremental run needs an incrementalStatePath.");
            }

            if (!File.Exists(request.IncrementalStatePath))
            {
                return (null, false, null);
            }

            RecipeIncrementalState state = RecipeIncrementalState.Load(request.IncrementalStatePath);
            if (!string.Equals(state.RecipeId, spec.Id, StringComparison.Ordinal) ||
                !string.Equals(state.Version, spec.Version, StringComparison.Ordinal) ||
                !string.Equals(state.StateFingerprint, stateFingerprint, StringComparison.Ordinal))
            {
                return (null, false, null);
            }

            return (state.Watermark, true, state);
        }

        private static string ResolveOutputPath(RecipeOutput output, RecipeRunRequest request, string planFingerprint, bool incremental)
        {
            string path;
            if (request.OutputPaths.TryGetValue(output.Id, out string? configured))
            {
                path = configured;
            }
            else if (!string.IsNullOrWhiteSpace(request.OutputDirectory))
            {
                path = Path.Combine(request.OutputDirectory, output.Id + "." + output.Kind);
            }
            else
            {
                throw new RecipeInputException("No output path or output directory is provided for '" + output.Id + "'.");
            }

            if (!incremental)
            {
                return path;
            }

            string stamp = planFingerprint.Substring(0, Math.Min(16, planFingerprint.Length));
            return path + ".incremental." + stamp + "." + output.Kind;
        }

        private static Dictionary<string, string> ResolveOutputPaths(
            RecipeSpec spec,
            RecipeRunRequest request,
            string planFingerprint,
            bool incremental)
        {
            Dictionary<string, string> paths = spec.Outputs.ToDictionary(
                output => output.Id,
                output => ResolveOutputPath(output, request, planFingerprint, incremental),
                StringComparer.Ordinal);
            return paths;
        }

        private static async Task<RecipeExecutionResult> RunRecipeAsync(
            RecipeDefinition definition,
            LoadedInputs loaded,
            RecipeParameters parameters,
            string? sinceUtc,
            bool incremental,
            IReadOnlyDictionary<string, IReadOnlyList<string>> processedKeys,
            CancellationToken cancellationToken)
        {
            RecipeExecutionContext context = new RecipeExecutionContext(
                definition.Spec,
                loaded.Tables,
                parameters,
                sinceUtc,
                incremental,
                cancellationToken,
                processedKeys);
            return await definition.Recipe.ExecuteAsync(context, cancellationToken).ConfigureAwait(false);
        }

        private static void ValidateExecution(RecipeSpec spec, RecipeExecutionResult execution)
        {
            if (execution == null)
            {
                throw new RecipeInputException("The recipe returned no execution result.");
            }

            HashSet<string> expected = new HashSet<string>(spec.Outputs.Select(output => output.Id), StringComparer.Ordinal);
            HashSet<string> actual = new HashSet<string>(execution.Outputs.Keys, StringComparer.Ordinal);
            if (!expected.SetEquals(actual))
            {
                throw new RecipeInputException("The recipe outputs do not match the spec outputs. Missing: " + string.Join(", ", expected.Where(id => !actual.Contains(id))) + ". Extra: " + string.Join(", ", actual.Where(id => !expected.Contains(id))) + ".");
            }

            foreach (RecipeOutput output in spec.Outputs)
            {
                IReadOnlyList<IReadOnlyDictionary<string, object?>> rows = execution.Outputs[output.Id];
                HashSet<string> columns = new HashSet<string>(output.Columns, StringComparer.Ordinal);
                foreach (IReadOnlyDictionary<string, object?> row in rows)
                {
                    if (row == null)
                    {
                        throw new RecipeInputException("The recipe returned a null row for output '" + output.Id + "'.");
                    }

                    HashSet<string> rowColumns = new HashSet<string>(row.Keys, StringComparer.Ordinal);
                    if (!rowColumns.SetEquals(columns))
                    {
                        throw new RecipeInputException("A row for output '" + output.Id + "' has columns [" + string.Join(", ", rowColumns) + "] but the spec requires [" + string.Join(", ", output.Columns) + "].");
                    }
                }
            }
        }

        private static void VerifyOrThrow(RecipeSpec spec, RecipeResult result, Dictionary<string, string> outputPaths)
        {
            List<string> issues = VerifyWrittenOutputs(spec, result, outputPaths);
            if (issues.Count > 0)
            {
                throw new RecipeManifestException("The written outputs do not match the manifest: " + string.Join("; ", issues));
            }
        }

        private static List<string> VerifyWrittenOutputs(
            RecipeSpec spec,
            RecipeResult result,
            Dictionary<string, string> outputPaths)
        {
            List<string> issues = new List<string>();
            RecipeManifest manifest = result.CreateManifest();
            foreach (RecipeOutput output in spec.Outputs)
            {
                string path = outputPaths[output.Id];
                if (!File.Exists(path))
                {
                    issues.Add(RecipeSupport.OutputLabel + output.Id + "' was not written.");
                    continue;
                }

                string text = File.ReadAllText(path);
                Table table = string.Equals(output.Kind, "csv", StringComparison.Ordinal)
                    ? Table.ParseCsv(text)
                    : Table.ParseJson(text);
                OutputFingerprint expected = manifest.Outputs[output.Id];
                if (expected.RowCount != table.Count)
                {
                    issues.Add(RecipeSupport.OutputLabel + output.Id + "' row count differs after write: " + expected.RowCount + " vs " + table.Count + ".");
                }

                if (!string.Equals(expected.Hash, table.Fingerprint(), StringComparison.Ordinal))
                {
                    issues.Add(RecipeSupport.OutputLabel + output.Id + "' content hash differs after write.");
                }
            }

            return issues;
        }

        private static async Task WriteOutputsAsync(
            RecipeSpec spec,
            Dictionary<string, string> inputPaths,
            RecipeResult result,
            Dictionary<string, string> outputPaths,
            CancellationToken cancellationToken)
        {
            EnsureOutputsDoNotOverlapInputs(inputPaths, outputPaths);
            foreach (RecipeOutput output in spec.Outputs)
            {
                string path = outputPaths[output.Id];
                EnsureWritableParent(path);
                Table table = Table.FromRows(output.Columns, result.Outputs[output.Id]);
                string text = string.Equals(output.Kind, "csv", StringComparison.Ordinal) ? table.ToCsv() : table.ToJson();
                string temporary = path + ".tmp";
                await File.WriteAllTextAsync(temporary, text, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
                File.Move(temporary, path, true);
            }
        }

        private sealed class LoadedInputs
        {
            public LoadedInputs(
                Dictionary<string, Table> tables,
                Dictionary<string, string> fingerprints,
                Dictionary<string, string> paths)
            {
                Tables = tables;
                Fingerprints = fingerprints;
                Paths = paths;
            }

            public Dictionary<string, string> Fingerprints { get; }

            public Dictionary<string, string> Paths { get; }

            public Dictionary<string, Table> Tables { get; }
        }
    }
}