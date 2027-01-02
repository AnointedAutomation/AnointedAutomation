// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL.Recipes
{
    /// <summary>
    /// The base type for recipe failures. Every failure names the recipe, the output or parameter involved and
    /// carries no raw business records or credentials.
    /// </summary>
    public class RecipeException : Exception
    {
        /// <summary>
        /// Creates a recipe exception.
        /// </summary>
        /// <param name="code">The stable machine-readable code.</param>
        /// <param name="message">The safe message.</param>
        /// <param name="innerException">The optional inner exception.</param>
        protected RecipeException(string code, string message, Exception? innerException = null)
            : base(message, innerException)
        {
            Code = code;
        }

        /// <summary>Gets the stable machine-readable code.</summary>
        public string Code { get; }
    }

    /// <summary>Thrown when an input file, column mapping or parameter is missing or malformed.</summary>
    public sealed class RecipeInputException : RecipeException
    {
        /// <summary>
        /// Creates the exception.
        /// </summary>
        /// <param name="message">The safe message.</param>
        /// <param name="innerException">The optional inner exception.</param>
        public RecipeInputException(string message, Exception? innerException = null)
            : base("recipe-input", message, innerException)
        {
        }
    }

    /// <summary>Thrown when a row violates a recipe's data rules; the recipe quarantines it instead.</summary>
    public sealed class RecipeDataException : Exception
    {
        /// <summary>
        /// Creates the exception.
        /// </summary>
        /// <param name="message">The safe message.</param>
        public RecipeDataException(string message)
            : base(message)
        {
        }
    }

    /// <summary>Thrown when a write is attempted without an exact approval or a valid bounded grant.</summary>
    public sealed class RecipeApprovalException : RecipeException
    {
        /// <summary>
        /// Creates the exception.
        /// </summary>
        /// <param name="message">The safe message.</param>
        /// <param name="innerException">The optional inner exception.</param>
        public RecipeApprovalException(string message, Exception? innerException = null)
            : base("recipe-approval", message, innerException)
        {
        }
    }

    /// <summary>Thrown when a manifest does not match the current result or inputs.</summary>
    public sealed class RecipeManifestException : RecipeException
    {
        /// <summary>
        /// Creates the exception.
        /// </summary>
        /// <param name="message">The safe message.</param>
        /// <param name="innerException">The optional inner exception.</param>
        public RecipeManifestException(string message, Exception? innerException = null)
            : base("recipe-manifest", message, innerException)
        {
        }
    }

    /// <summary>Thrown when an incremental state file is missing, stale or unreadable.</summary>
    public sealed class RecipeStateException : RecipeException
    {
        /// <summary>
        /// Creates the exception.
        /// </summary>
        /// <param name="message">The safe message.</param>
        /// <param name="innerException">The optional inner exception.</param>
        public RecipeStateException(string message, Exception? innerException = null)
            : base("recipe-state", message, innerException)
        {
        }
    }

    /// <summary>
    /// A run request: recipe identity, optional input/output path overrides, parameter overrides and incremental
    /// state. Paths are keyed by the recipe's input/output ids.
    /// </summary>
    public sealed class RecipeRunRequest
    {
        /// <summary>
        /// Creates a run request.
        /// </summary>
        /// <param name="recipeId">The recipe id.</param>
        /// <param name="recipeVersion">The optional recipe version; must match the loaded spec.</param>
        /// <param name="inputPaths">Optional input path overrides by input id.</param>
        /// <param name="outputPaths">Optional output paths by output id, used only by apply.</param>
        /// <param name="outputDirectory">The optional directory for default output file names, used only by apply.</param>
        /// <param name="parameters">Optional parameter overrides by parameter id.</param>
        /// <param name="incremental">True to use the incremental state watermark when available.</param>
        /// <param name="incrementalStatePath">The incremental state file path.</param>
        /// <exception cref="ArgumentException">The recipe id, path key or parameter key is blank, or a list is null.</exception>
        public RecipeRunRequest(
            string recipeId,
            string? recipeVersion = null,
            IReadOnlyDictionary<string, string>? inputPaths = null,
            IReadOnlyDictionary<string, string>? outputPaths = null,
            string? outputDirectory = null,
            IReadOnlyDictionary<string, string>? parameters = null,
            bool incremental = false,
            string? incrementalStatePath = null)
        {
            if (string.IsNullOrWhiteSpace(recipeId))
            {
                throw new ArgumentException("The recipe id must not be empty.", nameof(recipeId));
            }

            RecipeId = recipeId;
            RecipeVersion = recipeVersion;
            InputPaths = CopyPaths(inputPaths, nameof(inputPaths));
            OutputPaths = CopyPaths(outputPaths, nameof(outputPaths));
            OutputDirectory = outputDirectory;
            Parameters = CopyParameters(parameters);
            Incremental = incremental;
            IncrementalStatePath = incrementalStatePath;
        }

        /// <summary>Gets whether the run should use the incremental watermark.</summary>
        public bool Incremental { get; }

        /// <summary>Gets the incremental state file path, or null.</summary>
        public string? IncrementalStatePath { get; }

        /// <summary>Gets the input path overrides, or an empty dictionary.</summary>
        public IReadOnlyDictionary<string, string> InputPaths { get; }

        /// <summary>Gets the optional output directory.</summary>
        public string? OutputDirectory { get; }

        /// <summary>Gets the output path overrides, or an empty dictionary.</summary>
        public IReadOnlyDictionary<string, string> OutputPaths { get; }

        /// <summary>Gets the parameter overrides, or an empty dictionary.</summary>
        public IReadOnlyDictionary<string, string> Parameters { get; }

        /// <summary>Gets the recipe id.</summary>
        public string RecipeId { get; }

        /// <summary>Gets the optional recipe version.</summary>
        public string? RecipeVersion { get; }

        private static Dictionary<string, string> CopyParameters(IReadOnlyDictionary<string, string>? parameters)
        {
            Dictionary<string, string> copy = new Dictionary<string, string>(StringComparer.Ordinal);
            if (parameters == null)
            {
                return copy;
            }

            foreach (KeyValuePair<string, string> entry in parameters)
            {
                if (string.IsNullOrWhiteSpace(entry.Key))
                {
                    throw new ArgumentException("A parameter key must not be empty.", nameof(parameters));
                }

                if (entry.Value == null)
                {
                    throw new ArgumentException("The value for parameter '" + entry.Key + "' must not be null.", nameof(parameters));
                }

                copy[entry.Key] = entry.Value;
            }

            return copy;
        }

        private static Dictionary<string, string> CopyPaths(IReadOnlyDictionary<string, string>? paths, string parameterName)
        {
            Dictionary<string, string> copy = new Dictionary<string, string>(StringComparer.Ordinal);
            if (paths == null)
            {
                return copy;
            }

            foreach (KeyValuePair<string, string> entry in paths)
            {
                if (string.IsNullOrWhiteSpace(entry.Key))
                {
                    throw new ArgumentException("A path key must not be empty.", parameterName);
                }

                if (string.IsNullOrWhiteSpace(entry.Value))
                {
                    throw new ArgumentException("The path for '" + entry.Key + "' must not be empty.", parameterName);
                }

                copy[entry.Key] = entry.Value;
            }

            return copy;
        }
    }

    /// <summary>
    /// The immutable parameters of a run, resolved from the spec defaults and the request overrides. Unknown keys
    /// and values outside bounds fail with a clear error; no fallback value is invented.
    /// </summary>
    public sealed class RecipeParameters
    {
        private const string ParameterPrefix = "The parameter '";

        private readonly Dictionary<string, string> values;

        /// <summary>
        /// Creates the resolved parameters.
        /// </summary>
        /// <param name="spec">The recipe spec.</param>
        /// <param name="overrides">The caller overrides, or an empty dictionary.</param>
        /// <exception cref="RecipeInputException">A key is unknown, a value is malformed or a value is outside its bounds.</exception>
        public RecipeParameters(RecipeSpec spec, IReadOnlyDictionary<string, string> overrides)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (overrides == null)
            {
                throw new ArgumentNullException(nameof(overrides));
            }

            Dictionary<string, string> resolved = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (RecipeParameter parameter in spec.Parameters)
            {
                if (overrides.TryGetValue(parameter.Id, out string? overrideValue))
                {
                    try
                    {
                        RecipeParameter.ValidateValue(parameter.Id, parameter.Type, overrideValue, parameter.Min, parameter.Max);
                    }
                    catch (ArgumentException exception)
                    {
                        LogMessage.Warning("ETL.Recipes.RecipeParameters: the parameter value is invalid.", exception, ("recipe", spec.Id), ("parameter", parameter.Id), ("exceptionType", exception.GetType().Name));
                        throw new RecipeInputException("The parameter '" + parameter.Id + "' value '" + overrideValue + "' is invalid: " + exception.Message, exception);
                    }

                    resolved[parameter.Id] = overrideValue;
                }
                else if (parameter.Default != null)
                {
                    resolved[parameter.Id] = parameter.Default;
                }
                else
                {
                    throw new RecipeInputException(ParameterPrefix + parameter.Id + "' has no default and was not supplied.");
                }
            }

            foreach (string key in overrides.Keys)
            {
                bool known = spec.Parameters.Any(parameter => string.Equals(parameter.Id, key, StringComparison.Ordinal));
                if (!known)
                {
                    throw new RecipeInputException(ParameterPrefix + key + "' is not part of recipe '" + spec.Id + "'.");
                }
            }

            values = resolved;
        }

        /// <summary>Gets every resolved value keyed by parameter id.</summary>
        public IReadOnlyDictionary<string, string> Values => new ReadOnlyDictionary<string, string>(values);

        /// <summary>Gets a bool value.</summary>
        /// <param name="id">The parameter id.</param>
        /// <returns>The value.</returns>
        /// <exception cref="RecipeInputException">The parameter is unknown or not a bool.</exception>
        public bool GetBool(string id)
        {
            string value = GetString(id);
            if (!bool.TryParse(value, out bool parsed))
            {
                throw new RecipeInputException(ParameterPrefix + id + "' is not a bool: '" + value + "'.");
            }

            return parsed;
        }

        /// <summary>Gets a decimal value in the invariant culture.</summary>
        /// <param name="id">The parameter id.</param>
        /// <returns>The value.</returns>
        /// <exception cref="RecipeInputException">The parameter is unknown or not a decimal.</exception>
        public decimal GetDecimal(string id)
        {
            string value = GetString(id);
            if (!decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal parsed))
            {
                throw new RecipeInputException(ParameterPrefix + id + "' is not a decimal: '" + value + "'.");
            }

            return parsed;
        }

        /// <summary>Gets an int value in the invariant culture.</summary>
        /// <param name="id">The parameter id.</param>
        /// <returns>The value.</returns>
        /// <exception cref="RecipeInputException">The parameter is unknown or not an int.</exception>
        public int GetInt(string id)
        {
            string value = GetString(id);
            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
            {
                throw new RecipeInputException(ParameterPrefix + id + "' is not an int: '" + value + "'.");
            }

            return parsed;
        }

        /// <summary>Gets a string value.</summary>
        /// <param name="id">The parameter id.</param>
        /// <returns>The value.</returns>
        /// <exception cref="RecipeInputException">The parameter is unknown.</exception>
        public string GetString(string id)
        {
            if (!values.TryGetValue(id, out string? value))
            {
                throw new RecipeInputException(ParameterPrefix + id + "' is not part of this recipe.");
            }

            return value;
        }
    }

    /// <summary>
    /// The result of a preview, dry run or approved apply, including deterministic per-output row data and a
    /// manifest that can be verified without rerunning the recipe.
    /// </summary>
    public sealed class RecipeResult
    {
        /// <summary>
        /// Creates a result.
        /// </summary>
        /// <param name="spec">The recipe spec.</param>
        /// <param name="recipeHash">The spec hash.</param>
        /// <param name="planFingerprint">The hash over spec, input fingerprints and parameter values.</param>
        /// <param name="parameters">The resolved parameter values.</param>
        /// <param name="inputFingerprints">The SHA-256 of each input file.</param>
        /// <param name="outputs">The output rows keyed by output id.</param>
        /// <param name="counts">The exact outcome counts keyed by stable code.</param>
        /// <param name="watermark">The optional incremental watermark.</param>
        /// <param name="isIncremental">True when the run used the watermark.</param>
        /// <param name="sinceUtc">The optional watermark used by this run.</param>
        /// <param name="processedKeys">Keys processed by this run, keyed by input id.</param>
        /// <param name="inputPaths">The resolved absolute input paths, or null when unknown.</param>
        /// <param name="outputPaths">The resolved absolute base output paths (never an incremental stamp), or null when unknown.</param>
        public RecipeResult(
            RecipeSpec spec,
            string recipeHash,
            string planFingerprint,
            IReadOnlyDictionary<string, string> parameters,
            IReadOnlyDictionary<string, string> inputFingerprints,
            IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>> outputs,
            IReadOnlyDictionary<string, long> counts,
            string? watermark,
            bool isIncremental,
            string? sinceUtc,
            IReadOnlyDictionary<string, IReadOnlyList<string>>? processedKeys = null,
            IReadOnlyDictionary<string, string>? inputPaths = null,
            IReadOnlyDictionary<string, string>? outputPaths = null)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (recipeHash == null)
            {
                throw new ArgumentNullException(nameof(recipeHash));
            }

            if (planFingerprint == null)
            {
                throw new ArgumentNullException(nameof(planFingerprint));
            }

            if (parameters == null)
            {
                throw new ArgumentNullException(nameof(parameters));
            }

            if (inputFingerprints == null)
            {
                throw new ArgumentNullException(nameof(inputFingerprints));
            }

            if (outputs == null)
            {
                throw new ArgumentNullException(nameof(outputs));
            }

            if (counts == null)
            {
                throw new ArgumentNullException(nameof(counts));
            }

            Spec = spec;
            RecipeHash = recipeHash;
            PlanFingerprint = planFingerprint;
            Parameters = new ReadOnlyDictionary<string, string>(new Dictionary<string, string>(parameters, StringComparer.Ordinal));
            InputFingerprints = new ReadOnlyDictionary<string, string>(new Dictionary<string, string>(inputFingerprints, StringComparer.Ordinal));
            InputPaths = new ReadOnlyDictionary<string, string>(CopyPaths(inputPaths));
            OutputPaths = new ReadOnlyDictionary<string, string>(CopyPaths(outputPaths));
            Outputs = CopyOutputs(outputs);
            Counts = new ReadOnlyDictionary<string, long>(new Dictionary<string, long>(counts, StringComparer.Ordinal));
            Watermark = watermark;
            IsIncremental = isIncremental;
            SinceUtc = sinceUtc;
            ProcessedKeys = processedKeys == null
                ? new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
                : new Dictionary<string, IReadOnlyList<string>>(processedKeys, StringComparer.Ordinal);
        }

        /// <summary>Gets the exact outcome counts keyed by stable code.</summary>
        public IReadOnlyDictionary<string, long> Counts { get; }

        /// <summary>Gets the SHA-256 of each input file.</summary>
        public IReadOnlyDictionary<string, string> InputFingerprints { get; }

        /// <summary>
        /// Gets the resolved absolute input paths keyed by input id; empty when the runner did not resolve them.
        /// </summary>
        public IReadOnlyDictionary<string, string> InputPaths { get; }

        /// <summary>Gets whether the run used the incremental watermark.</summary>
        public bool IsIncremental { get; }

        /// <summary>
        /// Gets the resolved absolute base output paths keyed by output id, never an incremental stamp path; empty when the runner did not resolve them.
        /// </summary>
        public IReadOnlyDictionary<string, string> OutputPaths { get; }

        /// <summary>Gets the output rows keyed by output id.</summary>
        public IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>> Outputs { get; }

        /// <summary>Gets the resolved parameter values.</summary>
        public IReadOnlyDictionary<string, string> Parameters { get; }

        /// <summary>Gets the plan fingerprint over spec, inputs and parameters.</summary>
        public string PlanFingerprint { get; }

        /// <summary>
        /// Gets keys processed by this run, keyed by input id; empty for a full run.
        /// </summary>
        public IReadOnlyDictionary<string, IReadOnlyList<string>> ProcessedKeys { get; }

        /// <summary>Gets the recipe hash.</summary>
        public string RecipeHash { get; }

        /// <summary>Gets the optional watermark used by this run.</summary>
        public string? SinceUtc { get; }

        /// <summary>Gets the recipe spec.</summary>
        public RecipeSpec Spec { get; }

        /// <summary>Gets the optional incremental watermark written after a successful verified run.</summary>
        public string? Watermark { get; }

        /// <summary>
        /// Builds the manifest for this result.
        /// </summary>
        /// <returns>The immutable manifest.</returns>
        public RecipeManifest CreateManifest()
        {
            Dictionary<string, OutputFingerprint> outputs = new Dictionary<string, OutputFingerprint>(StringComparer.Ordinal);
            string[] outputIds = new string[Outputs.Count];
            int index = 0;
            foreach (KeyValuePair<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>> entry in Outputs)
            {
                outputIds[index] = entry.Key;
                index++;
            }

            Array.Sort(outputIds, StringComparer.Ordinal);
            for (int outputIndex = 0; outputIndex < outputIds.Length; outputIndex++)
            {
                string id = outputIds[outputIndex];
                IReadOnlyList<IReadOnlyDictionary<string, object?>> rows = Outputs[id];
                outputs[id] = new OutputFingerprint(rows.Count, FingerprintRows(rows));
            }

            return new RecipeManifest(
                Spec.Id,
                Spec.Version,
                RecipeHash,
                PlanFingerprint,
                InputFingerprints,
                Parameters,
                outputs.AsReadOnly(),
                ComputeManifestHash(
                    Spec.Id,
                    Spec.Version,
                    RecipeHash,
                    PlanFingerprint,
                    InputFingerprints,
                    Parameters,
                    outputs));
        }

        internal static string FingerprintRows(IReadOnlyList<IReadOnlyDictionary<string, object?>> rows)
        {
            StringBuilder builder = new StringBuilder();
            for (int index = 0; index < rows.Count; index++)
            {
                if (index > 0)
                {
                    builder.Append('\n');
                }

                IReadOnlyDictionary<string, object?> row = rows[index];
                string[] keys = new string[row.Count];
                int keyIndex = 0;
                foreach (string key in row.Keys)
                {
                    keys[keyIndex] = key;
                    keyIndex++;
                }

                Array.Sort(keys, StringComparer.Ordinal);
                for (int keyIndex2 = 0; keyIndex2 < keys.Length; keyIndex2++)
                {
                    if (keyIndex2 > 0)
                    {
                        builder.Append('\u001F');
                    }

                    builder.Append(Escape(keys[keyIndex2]));
                    builder.Append('=');
                    builder.Append(Escape(ConvertToText(row[keys[keyIndex2]])));
                }
            }

            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString())));
        }

        private static string ComputeManifestHash(
            string recipeId,
            string version,
            string recipeHash,
            string planFingerprint,
            IReadOnlyDictionary<string, string> inputFingerprints,
            IReadOnlyDictionary<string, string> parameters,
            Dictionary<string, OutputFingerprint> outputs)
        {
            StringBuilder builder = new StringBuilder();
            builder.Append(recipeId).Append('\n').Append(version).Append('\n').Append(recipeHash).Append('\n').Append(planFingerprint).Append('\n');
            string[] inputIds = new string[inputFingerprints.Count];
            int index = 0;
            foreach (string key in inputFingerprints.Keys)
            {
                inputIds[index] = key;
                index++;
            }

            Array.Sort(inputIds, StringComparer.Ordinal);
            for (int inputIndex = 0; inputIndex < inputIds.Length; inputIndex++)
            {
                builder.Append("I").Append(inputIds[inputIndex]).Append('=').Append(inputFingerprints[inputIds[inputIndex]]).Append('\n');
            }

            string[] parameterIds = new string[parameters.Count];
            index = 0;
            foreach (string key in parameters.Keys)
            {
                parameterIds[index] = key;
                index++;
            }

            Array.Sort(parameterIds, StringComparer.Ordinal);
            for (int parameterIndex = 0; parameterIndex < parameterIds.Length; parameterIndex++)
            {
                builder.Append("P").Append(parameterIds[parameterIndex]).Append('=').Append(parameters[parameterIds[parameterIndex]]).Append('\n');
            }

            string[] outputIds = new string[outputs.Count];
            index = 0;
            foreach (string key in outputs.Keys)
            {
                outputIds[index] = key;
                index++;
            }

            Array.Sort(outputIds, StringComparer.Ordinal);
            for (int outputIndex = 0; outputIndex < outputIds.Length; outputIndex++)
            {
                OutputFingerprint output = outputs[outputIds[outputIndex]];
                builder.Append("O").Append(outputIds[outputIndex]).Append('=').Append(output.RowCount).Append(':').Append(output.Hash).Append('\n');
            }

            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString())));
        }

        private static string ConvertToText(object? value)
        {
            return value switch
            {
                null => string.Empty,
                string text => text,
                decimal number => number.ToString(CultureInfo.InvariantCulture),
                int number => number.ToString(CultureInfo.InvariantCulture),
                long number => number.ToString(CultureInfo.InvariantCulture),
                bool flag => flag ? "true" : "false",
                _ => value.ToString() ?? throw new InvalidOperationException("The value could not be converted to a string.")
            };
        }

        private static IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>> CopyOutputs(
            IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>> outputs)
        {
            Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>> copy = new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>> entry in outputs)
            {
                List<IReadOnlyDictionary<string, object?>> rows = new List<IReadOnlyDictionary<string, object?>>(entry.Value.Count);
                foreach (IReadOnlyDictionary<string, object?> row in entry.Value)
                {
                    if (row == null)
                    {
                        throw new ArgumentException("An output row is null for output '" + entry.Key + "'.", nameof(outputs));
                    }

                    Dictionary<string, object?> copied = new Dictionary<string, object?>(row.Count, StringComparer.Ordinal);
                    foreach (KeyValuePair<string, object?> cell in row)
                    {
                        if (cell.Key == null)
                        {
                            throw new ArgumentException("An output cell key is null for output '" + entry.Key + "'.", nameof(outputs));
                        }

                        copied[cell.Key] = cell.Value;
                    }

                    rows.Add(new ReadOnlyDictionary<string, object?>(copied));
                }

                copy[entry.Key] = rows.AsReadOnly();
            }

            return copy.AsReadOnly();
        }

        private static Dictionary<string, string> CopyPaths(IReadOnlyDictionary<string, string>? paths)
        {
            if (paths == null)
            {
                return new Dictionary<string, string>(StringComparer.Ordinal);
            }

            return new Dictionary<string, string>(paths, StringComparer.Ordinal);
        }

        private static string Escape(string value)
        {
            return value.Replace("\\", "\\\\").Replace("\u001F", "\\u001F").Replace("\n", "\\n").Replace("\r", "\\r");
        }
    }

    /// <summary>
    /// The fingerprint of one output: its row count and a SHA-256 over its rows and columns in a stable order.
    /// </summary>
    public sealed class OutputFingerprint
    {
        /// <summary>
        /// Creates an output fingerprint.
        /// </summary>
        /// <param name="rowCount">The number of rows.</param>
        /// <param name="hash">The uppercase SHA-256 of the rows.</param>
        public OutputFingerprint(int rowCount, string hash)
        {
            if (rowCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(rowCount), rowCount, "The row count cannot be negative.");
            }

            if (string.IsNullOrWhiteSpace(hash))
            {
                throw new ArgumentException("The output hash must not be empty.", nameof(hash));
            }

            RowCount = rowCount;
            Hash = hash;
        }

        /// <summary>Gets the uppercase SHA-256 hash.</summary>
        public string Hash { get; }

        /// <summary>Gets the number of rows.</summary>
        public int RowCount { get; }
    }

    /// <summary>
    /// A verified, serializable record of a run's inputs, parameters and outputs. The manifest contains no raw
    /// records, only counts and hashes.
    /// </summary>
    public sealed class RecipeManifest
    {

        /// <summary>
        /// Creates a manifest.
        /// </summary>
        /// <param name="recipeId">The recipe id.</param>
        /// <param name="version">The recipe version.</param>
        /// <param name="recipeHash">The recipe hash.</param>
        /// <param name="planFingerprint">The plan fingerprint.</param>
        /// <param name="inputFingerprints">The input file hashes.</param>
        /// <param name="parameters">The parameter values.</param>
        /// <param name="outputs">The output fingerprints keyed by output id.</param>
        /// <param name="manifestHash">The manifest hash.</param>
        public RecipeManifest(
            string recipeId,
            string version,
            string recipeHash,
            string planFingerprint,
            IReadOnlyDictionary<string, string> inputFingerprints,
            IReadOnlyDictionary<string, string> parameters,
            IReadOnlyDictionary<string, OutputFingerprint> outputs,
            string manifestHash)
        {
            RequireText(recipeId, "The recipe id must not be empty.", nameof(recipeId));
            RequireText(version, "The recipe version must not be empty.", nameof(version));
            RequireText(recipeHash, "The recipe hash must not be empty.", nameof(recipeHash));
            RequireText(planFingerprint, "The plan fingerprint must not be empty.", nameof(planFingerprint));
            ArgumentNullException.ThrowIfNull(inputFingerprints);
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(outputs);
            RequireText(manifestHash, "The manifest hash must not be empty.", nameof(manifestHash));

            Dictionary<string, OutputFingerprint> copied = new Dictionary<string, OutputFingerprint>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, OutputFingerprint> entry in outputs)
            {
                if (entry.Key == null || entry.Value == null)
                {
                    throw new ArgumentException("An output fingerprint key or value is null.", nameof(outputs));
                }

                copied[entry.Key] = entry.Value;
            }

            RecipeId = recipeId;
            Version = version;
            RecipeHash = recipeHash;
            PlanFingerprint = planFingerprint;
            InputFingerprints = new ReadOnlyDictionary<string, string>(new Dictionary<string, string>(inputFingerprints, StringComparer.Ordinal));
            Parameters = new ReadOnlyDictionary<string, string>(new Dictionary<string, string>(parameters, StringComparer.Ordinal));
            Outputs = copied.AsReadOnly();
            ManifestHash = manifestHash;
        }

        /// <summary>Gets the input file hashes.</summary>
        public IReadOnlyDictionary<string, string> InputFingerprints { get; }

        /// <summary>Gets the manifest hash.</summary>
        public string ManifestHash { get; }

        /// <summary>Gets the output fingerprints keyed by output id.</summary>
        public IReadOnlyDictionary<string, OutputFingerprint> Outputs { get; }

        /// <summary>Gets the parameter values.</summary>
        public IReadOnlyDictionary<string, string> Parameters { get; }

        /// <summary>Gets the plan fingerprint.</summary>
        public string PlanFingerprint { get; }

        /// <summary>Gets the recipe hash.</summary>
        public string RecipeHash { get; }

        /// <summary>Gets the recipe id.</summary>
        public string RecipeId { get; }

        /// <summary>Gets the recipe version.</summary>
        public string Version { get; }

        /// <summary>
        /// Creates a manifest from a run result.
        /// </summary>
        /// <param name="result">The run result.</param>
        /// <returns>The manifest.</returns>
        public static RecipeManifest Create(RecipeResult result)
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            return result.CreateManifest();
        }

        /// <summary>
        /// Renders the manifest as JSON.
        /// </summary>
        /// <returns>The JSON text.</returns>
        public string ToJson()
        {
            using MemoryStream stream = new MemoryStream();
            using (Utf8JsonWriter writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
            {
                writer.WriteStartObject();
                writer.WriteString("recipeId", RecipeId);
                writer.WriteString("version", Version);
                writer.WriteString("recipeHash", RecipeHash);
                writer.WriteString("planFingerprint", PlanFingerprint);
                writer.WriteString("manifestHash", ManifestHash);
                writer.WritePropertyName("inputFingerprints");
                writer.WriteStartObject();
                string[] inputIds = RecipeSupport.SortedKeys(InputFingerprints);
                for (int index = 0; index < inputIds.Length; index++)
                {
                    writer.WriteString(inputIds[index], InputFingerprints[inputIds[index]]);
                }

                writer.WriteEndObject();
                writer.WritePropertyName("parameters");
                writer.WriteStartObject();
                string[] parameterIds = RecipeSupport.SortedKeys(Parameters);
                for (int index = 0; index < parameterIds.Length; index++)
                {
                    writer.WriteString(parameterIds[index], Parameters[parameterIds[index]]);
                }

                writer.WriteEndObject();
                writer.WritePropertyName("outputs");
                writer.WriteStartObject();
string[] outputIds = RecipeSupport.SortedKeys(Outputs);
                for (int index = 0; index < outputIds.Length; index++)
                {
                    OutputFingerprint output = Outputs[outputIds[index]];
                    writer.WriteStartObject(outputIds[index]);
                    writer.WriteNumber("rowCount", output.RowCount);
                    writer.WriteString("hash", output.Hash);
                    writer.WriteEndObject();
                }

                writer.WriteEndObject();
                writer.WriteEndObject();
            }

            return Encoding.UTF8.GetString(stream.ToArray());
        }

        /// <summary>
        /// Compares this manifest with a current result. Returns an empty list when the recipe, inputs,
        /// parameters and every output fingerprint match; otherwise returns stable issue strings.
        /// </summary>
        /// <param name="result">The current run result.</param>
        /// <returns>The list of issues; empty when verified.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="result"/> is null.</exception>
        public IReadOnlyList<string> Verify(RecipeResult result)
        {
            ArgumentNullException.ThrowIfNull(result);
            List<string> issues = new List<string>();
            AddHeaderIssues(result, issues);
            CompareFingerprints(InputFingerprints, result.InputFingerprints, "input", issues);
            CompareValues(Parameters, result.Parameters, "parameter", issues);
            AddOutputIssues(result, issues);
            AddUnexpectedOutputIssues(result, issues);
            return issues.AsReadOnly();
        }

        private void AddHeaderIssues(RecipeResult result, List<string> issues)
        {
            if (!string.Equals(RecipeId, result.Spec.Id, StringComparison.Ordinal))
            {
                issues.Add("Recipe id differs: " + RecipeId + " vs " + result.Spec.Id + ".");
            }

            if (!string.Equals(Version, result.Spec.Version, StringComparison.Ordinal))
            {
                issues.Add("Recipe version differs: " + Version + " vs " + result.Spec.Version + ".");
            }

            if (!string.Equals(RecipeHash, result.RecipeHash, StringComparison.Ordinal))
            {
                issues.Add("Recipe hash differs.");
            }

            if (!string.Equals(PlanFingerprint, result.PlanFingerprint, StringComparison.Ordinal))
            {
                issues.Add("Plan fingerprint differs.");
            }
        }

        private void AddOutputIssues(RecipeResult result, List<string> issues)
        {
            string[] outputIds = RecipeSupport.SortedKeys(Outputs);
            foreach (string id in outputIds)
            {
                if (!result.Outputs.TryGetValue(id, out IReadOnlyList<IReadOnlyDictionary<string, object?>>? rows))
                {
                    issues.Add(RecipeSupport.OutputLabel + id + "' is missing.");
                    continue;
                }

                OutputFingerprint expected = Outputs[id];
                string actualHash = RecipeResult.FingerprintRows(rows);
                if (expected.RowCount != rows.Count)
                {
                    issues.Add(RecipeSupport.OutputLabel + id + "' row count differs: " + expected.RowCount + " vs " + rows.Count + ".");
                }

                if (!string.Equals(expected.Hash, actualHash, StringComparison.Ordinal))
                {
                    issues.Add(RecipeSupport.OutputLabel + id + "' content hash differs.");
                }
            }
        }

        private void AddUnexpectedOutputIssues(RecipeResult result, List<string> issues)
        {
            string[] resultOutputIds = result.Outputs.Keys.OrderBy(id => id, StringComparer.Ordinal).ToArray();
            foreach (string id in resultOutputIds.Where(id => !Outputs.ContainsKey(id)))
            {
                issues.Add(RecipeSupport.OutputLabel + id + "' is not in the manifest.");
            }
        }

        private static void CompareFingerprints(
            IReadOnlyDictionary<string, string> expected,
            IReadOnlyDictionary<string, string> actual,
            string label,
            List<string> issues)
        {
            string[] expectedIds = new string[expected.Count];
            int index = 0;
            foreach (string key in expected.Keys)
            {
                expectedIds[index] = key;
                index++;
            }

            Array.Sort(expectedIds, StringComparer.Ordinal);
            foreach (string id in expectedIds)
            {
                if (!actual.TryGetValue(id, out string? value))
                {
                    issues.Add(label + " '" + id + "' is missing.");
                }
                else if (!string.Equals(expected[id], value, StringComparison.Ordinal))
                {
                    issues.Add(label + " '" + id + "' content differs.");
                }
            }

            foreach (string id in actual.Keys.Where(id => !expected.ContainsKey(id)).OrderBy(id => id, StringComparer.Ordinal))
            {
                issues.Add(label + " '" + id + "' is not in the manifest.");
            }
        }

        private static void CompareValues(
            IReadOnlyDictionary<string, string> expected,
            IReadOnlyDictionary<string, string> actual,
            string label,
            List<string> issues)
        {
            string[] expectedIds = new string[expected.Count];
            int index = 0;
            foreach (string key in expected.Keys)
            {
                expectedIds[index] = key;
                index++;
            }

            Array.Sort(expectedIds, StringComparer.Ordinal);
            foreach (string id in expectedIds)
            {
                if (!actual.TryGetValue(id, out string? value))
                {
                    issues.Add(label + " '" + id + "' is missing.");
                }
                else if (!string.Equals(expected[id], value, StringComparison.Ordinal))
                {
                    issues.Add(label + " '" + id + "' value differs.");
                }
            }
        }

        private static void RequireText(string value, string message, string parameterName)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException(message, parameterName);
            }
        }
    }

    /// <summary>
    /// An exact, operator-approved plan. The approval binds the recipe hash and the plan fingerprint over the
    /// recipe definition, input contents and parameter values; anything else invalidates it.
    /// </summary>
    public sealed class RecipeApproval
    {
        /// <summary>
        /// Creates an approval from a preview or dry-run result. The caller (an operator or a UI) records the
        /// approved plan; this constructor does not read the inputs or invent an approval.
        /// </summary>
        /// <param name="result">The preview or dry-run result whose plan is approved.</param>
        /// <param name="approvedBy">The authorized operator id; not empty.</param>
        /// <param name="expiresUtc">The optional expiry; null means no expiry.</param>
        /// <exception cref="ArgumentNullException">A required argument is null.</exception>
        /// <exception cref="ArgumentException">The approver is blank or the result has no plan fingerprint.</exception>
        public RecipeApproval(RecipeResult result, string approvedBy, DateTimeOffset? expiresUtc = null)
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            if (string.IsNullOrWhiteSpace(approvedBy))
            {
                throw new ArgumentException("The approver must not be empty.", nameof(approvedBy));
            }

            RecipeId = result.Spec.Id;
            Version = result.Spec.Version;
            RecipeHash = result.RecipeHash;
            PlanFingerprint = result.PlanFingerprint;
            ScopeFingerprint = RecipeGrant.ComputeScopeFingerprint(result);
            ApprovedBy = approvedBy;
            ExpiresUtc = expiresUtc;
        }

        /// <summary>Gets the authorized operator id.</summary>
        public string ApprovedBy { get; }

        /// <summary>Gets the optional expiry in UTC, or null.</summary>
        public DateTimeOffset? ExpiresUtc { get; }

        /// <summary>Gets the approved plan fingerprint.</summary>
        public string PlanFingerprint { get; }

        /// <summary>Gets the recipe hash.</summary>
        public string RecipeHash { get; }

        /// <summary>Gets the recipe id.</summary>
        public string RecipeId { get; }

        /// <summary>Gets the approved scope fingerprint.</summary>
        public string ScopeFingerprint { get; }

        /// <summary>Gets the recipe version.</summary>
        public string Version { get; }

        /// <summary>
        /// Requires this approval to match a run exactly, including the expiry.
        /// </summary>
        /// <param name="result">The run result.</param>
        /// <exception cref="RecipeApprovalException">The approval is null, expired, or the recipe, recipe hash or plan fingerprint differs.</exception>
        public void EnsureMatches(RecipeResult result)
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            if (!string.Equals(RecipeId, result.Spec.Id, StringComparison.Ordinal))
            {
                throw new RecipeApprovalException("The approval is for recipe '" + RecipeId + "' but the run is '" + result.Spec.Id + "'.");
            }

            if (!string.Equals(Version, result.Spec.Version, StringComparison.Ordinal))
            {
                throw new RecipeApprovalException("The approval version '" + Version + "' does not match the run version '" + result.Spec.Version + "'.");
            }

            if (!string.Equals(RecipeHash, result.RecipeHash, StringComparison.Ordinal))
            {
                throw new RecipeApprovalException("The recipe definition changed after approval.");
            }

            if (!string.Equals(PlanFingerprint, result.PlanFingerprint, StringComparison.Ordinal))
            {
                throw new RecipeApprovalException("The inputs or parameters changed after approval; re-run the preview and approve the exact plan.");
            }

            if (!string.Equals(ScopeFingerprint, RecipeGrant.ComputeScopeFingerprint(result), StringComparison.Ordinal))
            {
                throw new RecipeApprovalException("The input or output paths changed after approval.");
            }

            if (ExpiresUtc.HasValue && ExpiresUtc.Value <= DateTimeOffset.UtcNow)
            {
                throw new RecipeApprovalException("The approval expired at " + ExpiresUtc.Value.ToString("O", CultureInfo.InvariantCulture) + ".");
            }
        }
    }

    /// <summary>
    /// A bounded standing grant for unattended runs: exact for full runs, and bound to the recipe hash plus
    /// parameters for incremental runs so fresh input data can be processed from the watermark. It has an
    /// expiry, a remaining-run count and an input-row limit. It is explicit and opt-in; it never widens the
    /// recipe or parameter set and never grants a broader destination or field scope. The caller persists and
    /// decrements the run budget outside this value object because a grant must not carry hidden mutable state.
    /// </summary>
    public sealed class RecipeGrant
    {
        /// <summary>
        /// Creates a bounded grant.
        /// </summary>
        /// <param name="result">The preview or dry-run result whose plan is granted.</param>
        /// <param name="approvedBy">The authorized operator id.</param>
        /// <param name="expiresUtc">The expiry in UTC.</param>
        /// <param name="remainingRuns">The remaining scheduled runs; at least 1.</param>
        /// <param name="maxRows">The maximum total input rows per run; at least 1.</param>
        /// <exception cref="ArgumentException">An argument is out of range or the approver is blank.</exception>
        public RecipeGrant(RecipeResult result, string approvedBy, DateTimeOffset expiresUtc, int remainingRuns, long maxRows)
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            if (string.IsNullOrWhiteSpace(approvedBy))
            {
                throw new ArgumentException("The approver must not be empty.", nameof(approvedBy));
            }

            if (expiresUtc <= DateTimeOffset.UtcNow)
            {
                throw new ArgumentException("The grant expiry must be in the future.", nameof(expiresUtc));
            }

            if (remainingRuns < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(remainingRuns), remainingRuns, "The remaining runs must be at least 1.");
            }

            if (maxRows < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxRows), maxRows, "The maximum rows must be at least 1.");
            }

            RecipeId = result.Spec.Id;
            Version = result.Spec.Version;
            RecipeHash = result.RecipeHash;
            PlanFingerprint = result.PlanFingerprint;
            ScopeFingerprint = ComputeScopeFingerprint(result);
            ApprovedBy = approvedBy;
            ExpiresUtc = expiresUtc;
            RemainingRuns = remainingRuns;
            MaxRows = maxRows;
        }

        /// <summary>Gets the authorized operator id.</summary>
        public string ApprovedBy { get; }

        /// <summary>Gets the expiry in UTC.</summary>
        public DateTimeOffset ExpiresUtc { get; }

        /// <summary>Gets the maximum total input rows per run.</summary>
        public long MaxRows { get; }

        /// <summary>Gets the granted plan fingerprint.</summary>
        public string PlanFingerprint { get; }

        /// <summary>Gets the recipe hash.</summary>
        public string RecipeHash { get; }

        /// <summary>Gets the recipe id.</summary>
        public string RecipeId { get; }

        /// <summary>Gets the remaining scheduled runs.</summary>
        public int RemainingRuns { get; }

        /// <summary>Gets the recipe hash plus parameter values, used to allow incremental input data.</summary>
        public string ScopeFingerprint { get; }

        /// <summary>Gets the recipe version.</summary>
        public string Version { get; }

        /// <summary>
        /// Requires the grant to match the run, be unexpired, have runs left and stay within the row bound.
        /// </summary>
        /// <summary>Computes the scope fingerprint for a result.</summary>
        /// <param name="result">The result.</param>
        public static string ComputeScopeFingerprint(RecipeResult result)
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            StringBuilder builder = new StringBuilder();
            builder.Append(result.RecipeHash).Append('\n');
            string[] parameterIds = RecipeSupport.SortedKeys(result.Parameters);
            for (int index = 0; index < parameterIds.Length; index++)
            {
                builder.Append(parameterIds[index]).Append('=').Append(result.Parameters[parameterIds[index]]).Append('\n');
            }

            string[] inputPathKeys = RecipeSupport.SortedKeys(result.InputPaths);
            foreach (string key in inputPathKeys)
            {
                builder.Append("I").Append(key).Append('=').Append(Path.GetFullPath(result.InputPaths[key])).Append('\n');
            }

            string[] outputPathKeys = RecipeSupport.SortedKeys(result.OutputPaths);
            foreach (string key in outputPathKeys)
            {
                builder.Append("O").Append(key).Append('=').Append(Path.GetFullPath(result.OutputPaths[key])).Append('\n');
            }

            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString())));
        }

        /// <summary>
        /// Requires the grant to match the run, be unexpired, have runs left and stay within the row bound.
        /// </summary>
        /// <param name="result">The run result.</param>
        /// <param name="inputRowCount">The total input row count.</param>
        /// <exception cref="RecipeApprovalException">The grant does not allow the run.</exception>
        public void EnsureAllows(RecipeResult result, long inputRowCount)
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            EnsureBudgetAllows(inputRowCount);
            EnsureIdentityMatches(result);
        }

        private void EnsureBudgetAllows(long inputRowCount)
        {
            if (ExpiresUtc <= DateTimeOffset.UtcNow)
            {
                throw new RecipeApprovalException("The grant expired at " + ExpiresUtc.ToString("O", CultureInfo.InvariantCulture) + ".");
            }

            if (RemainingRuns < 1)
            {
                throw new RecipeApprovalException("The grant has no runs left; issue a new bounded grant.");
            }

            if (inputRowCount > MaxRows)
            {
                throw new RecipeApprovalException("The run has " + inputRowCount + " input rows, above the grant maximum of " + MaxRows + ".");
            }
        }

        private void EnsureIdentityMatches(RecipeResult result)
        {
            if (!string.Equals(RecipeId, result.Spec.Id, StringComparison.Ordinal))
            {
                throw new RecipeApprovalException("The grant is for recipe '" + RecipeId + "' but the run is '" + result.Spec.Id + "'.");
            }

            if (!string.Equals(Version, result.Spec.Version, StringComparison.Ordinal))
            {
                throw new RecipeApprovalException("The grant version does not match the run version.");
            }

            if (!string.Equals(RecipeHash, result.RecipeHash, StringComparison.Ordinal))
            {
                throw new RecipeApprovalException("The recipe definition changed after the grant was issued.");
            }

            bool exactPlan = string.Equals(PlanFingerprint, result.PlanFingerprint, StringComparison.Ordinal);
            bool scopeMatches = string.Equals(ScopeFingerprint, ComputeScopeFingerprint(result), StringComparison.Ordinal);
            bool incrementalScope = result.IsIncremental && scopeMatches;
            if (!(exactPlan && scopeMatches) && !incrementalScope)
            {
                throw new RecipeApprovalException("The inputs or parameters changed after the grant was issued.");
            }
        }
    }

    /// <summary>
    /// A persistent incremental watermark. It is written only after a run's manifest verifies. The watermark is
    /// bound to the recipe hash plus parameters, so fresh input data is processed from the watermark, while a
    /// changed recipe or parameter set requires a full preview and apply.
    /// </summary>
    public sealed class RecipeIncrementalState
    {
        /// <summary>
        /// Creates a state value bound to the plan fingerprint as its state fingerprint.
        /// </summary>
        /// <param name="recipeId">The recipe id.</param>
        /// <param name="version">The recipe version.</param>
        /// <param name="planFingerprint">The plan fingerprint of the last run.</param>
        /// <param name="lastRunUtc">The last successful run time in UTC.</param>
        /// <param name="watermark">The watermark to use for the next incremental run.</param>
        public RecipeIncrementalState(string recipeId, string version, string planFingerprint, DateTimeOffset lastRunUtc, string watermark)
            : this(recipeId, version, planFingerprint, planFingerprint, lastRunUtc, watermark)
        {
        }

        /// <summary>
        /// Creates a state value with no processed keys.
        /// </summary>
        /// <param name="recipeId">The recipe id.</param>
        /// <param name="version">The recipe version.</param>
        /// <param name="planFingerprint">The plan fingerprint of the last run.</param>
        /// <param name="stateFingerprint">The recipe hash plus parameters fingerprint.</param>
        /// <param name="lastRunUtc">The last successful run time in UTC.</param>
        /// <param name="watermark">The watermark to use for the next incremental run.</param>
        public RecipeIncrementalState(
            string recipeId,
            string version,
            string planFingerprint,
            string stateFingerprint,
            DateTimeOffset lastRunUtc,
            string watermark)
            : this(recipeId, version, planFingerprint, stateFingerprint, lastRunUtc, watermark, new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal))
        {
        }

        /// <summary>
        /// Creates a state value bound to a recipe hash plus parameters rather than input contents.
        /// </summary>
        /// <param name="recipeId">The recipe id.</param>
        /// <param name="version">The recipe version.</param>
        /// <param name="planFingerprint">The plan fingerprint of the last run.</param>
        /// <param name="stateFingerprint">The recipe hash plus parameters fingerprint.</param>
        /// <param name="lastRunUtc">The last successful run time in UTC.</param>
        /// <param name="watermark">The watermark to use for the next incremental run.</param>
        /// <param name="processedKeys">Keys processed by earlier runs, keyed by input id.</param>
        public RecipeIncrementalState(
            string recipeId,
            string version,
            string planFingerprint,
            string stateFingerprint,
            DateTimeOffset lastRunUtc,
            string watermark,
            IReadOnlyDictionary<string, IReadOnlyList<string>> processedKeys)
        {
            if (string.IsNullOrWhiteSpace(recipeId))
            {
                throw new ArgumentException("The recipe id must not be empty.", nameof(recipeId));
            }

            if (string.IsNullOrWhiteSpace(version))
            {
                throw new ArgumentException("The recipe version must not be empty.", nameof(version));
            }

            if (string.IsNullOrWhiteSpace(planFingerprint))
            {
                throw new ArgumentException("The plan fingerprint must not be empty.", nameof(planFingerprint));
            }

            if (string.IsNullOrWhiteSpace(stateFingerprint))
            {
                throw new ArgumentException("The state fingerprint must not be empty.", nameof(stateFingerprint));
            }

            if (watermark == null)
            {
                throw new ArgumentNullException(nameof(watermark));
            }

            RecipeId = recipeId;
            Version = version;
            PlanFingerprint = planFingerprint;
            StateFingerprint = stateFingerprint;
            LastRunUtc = lastRunUtc;
            Watermark = watermark;
            ProcessedKeys = new Dictionary<string, IReadOnlyList<string>>(processedKeys, StringComparer.Ordinal);
        }

        /// <summary>Gets the last successful run time in UTC.</summary>
        public DateTimeOffset LastRunUtc { get; }

        /// <summary>Gets the plan fingerprint of the last run.</summary>
        public string PlanFingerprint { get; }

        /// <summary>
        /// Gets keys already processed by earlier runs, keyed by input id. Empty when the state predates
        /// per-input key tracking.
        /// </summary>
        public IReadOnlyDictionary<string, IReadOnlyList<string>> ProcessedKeys { get; }

        /// <summary>Gets the recipe id.</summary>
        public string RecipeId { get; }

        /// <summary>Gets the recipe hash plus parameters fingerprint that must match to reuse the watermark.</summary>
        public string StateFingerprint { get; }

        /// <summary>Gets the recipe version.</summary>
        public string Version { get; }

        /// <summary>Gets the watermark for the next run.</summary>
        public string Watermark { get; }

        /// <summary>
        /// Loads a state file, rejecting malformed JSON, missing fields or invalid dates with RecipeStateException.
        /// </summary>
        /// <param name="path">The state file path.</param>
        /// <returns>The state.</returns>
        /// <exception cref="RecipeStateException">The file cannot be read or does not contain a valid state.</exception>
        public static RecipeIncrementalState Load(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new RecipeStateException("The incremental state path must not be empty.");
            }

            if (!File.Exists(path))
            {
                throw new RecipeStateException("The incremental state file '" + path + "' does not exist.");
            }

            try
            {
                string json = File.ReadAllText(path);
                JsonNode root = JsonNode.Parse(json) ?? throw new JsonException("The state root is not an object.");
                JsonObject state = root.AsObject();
                string recipeId = GetRequiredString(state, "recipeId");
                string version = GetRequiredString(state, "version");
                string planFingerprint = GetRequiredString(state, "planFingerprint");
                string stateFingerprint = GetRequiredString(state, "stateFingerprint");
                DateTimeOffset lastRunUtc = DateTimeOffset.Parse(
                    GetRequiredString(state, "lastRunUtc"),
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind);
                string watermark = GetRequiredString(state, "watermark");
                IReadOnlyDictionary<string, IReadOnlyList<string>> processedKeys = ReadProcessedKeys(state);
                return new RecipeIncrementalState(recipeId, version, planFingerprint, stateFingerprint, lastRunUtc, watermark, processedKeys);
            }
            catch (Exception exception) when (
                exception is JsonException or FormatException or InvalidOperationException or IOException or UnauthorizedAccessException or ArgumentException)
            {
                LogMessage.Warning(
                    "ETL.Recipes.RecipeIncrementalState.Load: the incremental state is invalid.",
                    exception,
                    ("path", path),
                    ("exceptionType", exception.GetType().Name));
                throw new RecipeStateException("The incremental state '" + path + "' is invalid: " + exception.Message, exception);
            }
        }

        /// <summary>
        /// Writes the state atomically so a crash cannot leave a partial watermark.
        /// </summary>
        /// <param name="path">The state file path.</param>
        /// <exception cref="RecipeStateException">The file cannot be written.</exception>
        public void Save(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new RecipeStateException("The incremental state path must not be empty.");
            }

            string? directory = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string json = ToJson();
            string temporary = path + ".tmp";
            File.WriteAllText(temporary, json, new UTF8Encoding(false));
            File.Move(temporary, path, true);
        }

        /// <summary>
        /// Renders the state as JSON.
        /// </summary>
        /// <returns>The JSON text.</returns>
        public string ToJson()
        {
            StringBuilder builder = new StringBuilder();
            builder.Append("{\"recipeId\":").Append(JsonString(RecipeId));
            builder.Append(",\"version\":").Append(JsonString(Version));
            builder.Append(",\"planFingerprint\":").Append(JsonString(PlanFingerprint));
            builder.Append(",\"stateFingerprint\":").Append(JsonString(StateFingerprint));
            builder.Append(",\"lastRunUtc\":").Append(JsonString(LastRunUtc.ToString("O", CultureInfo.InvariantCulture)));
            builder.Append(",\"watermark\":").Append(JsonString(Watermark));
            builder.Append(",\"processedKeys\":{");
            string[] inputIds = RecipeSupport.SortedKeys(ProcessedKeys);
            for (int index = 0; index < inputIds.Length; index++)
            {
                if (index > 0)
                {
                    builder.Append(',');
                }

                builder.Append(JsonString(inputIds[index])).Append(':');
                builder.Append('[');
                IReadOnlyList<string> keys = ProcessedKeys[inputIds[index]];
                for (int keyIndex = 0; keyIndex < keys.Count; keyIndex++)
                {
                    if (keyIndex > 0)
                    {
                        builder.Append(',');
                    }

                    builder.Append(JsonString(keys[keyIndex]));
                }

                builder.Append(']');
            }

            return builder.Append("}}").ToString();
        }

        private static string GetRequiredString(JsonObject root, string propertyName)
        {
            JsonNode? node = root[propertyName];
            if (node == null)
            {
                throw new JsonException(propertyName + " is missing.");
            }

            string value = node.GetValue<string>();
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new JsonException(propertyName + " is empty.");
            }

            return value;
        }

        private static string JsonString(string value)
        {
            return JsonSerializer.Serialize(value);
        }

        private static IReadOnlyDictionary<string, IReadOnlyList<string>> ReadProcessedKeys(JsonObject root)
        {
            JsonNode? node = root["processedKeys"];
            if (node == null || node.GetValueKind() != JsonValueKind.Object)
            {
                throw new JsonException("processedKeys is missing or not an object.");
            }

            Dictionary<string, IReadOnlyList<string>> processed = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, JsonNode?> entry in node.AsObject())
            {
                if (entry.Value == null || entry.Value.GetValueKind() != JsonValueKind.Array)
                {
                    throw new JsonException("processedKeys." + entry.Key + " must be an array.");
                }

                List<string> keys = new List<string>();
                foreach (JsonNode? key in entry.Value.AsArray())
                {
                    if (key == null)
                    {
                        throw new JsonException("processedKeys." + entry.Key + " contains a null key.");
                    }

                    keys.Add(key.GetValue<string>());
                }

                processed[entry.Key] = keys;
            }

            return processed;
        }
    }
}